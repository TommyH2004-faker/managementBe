-- Khac phuc Progress cua Task Done cu va tinh lai tien do cac Task cha.
-- Chay tren PostgreSQL. Mac dinh chi xem truoc; doi v_apply thanh true de ap dung.

WITH RECURSIVE impacted ("Id", "ParentTaskId", "Depth", "Path") AS
(
    SELECT task."Id", task."ParentTaskId", 0, ARRAY[task."Id"]
    FROM "TaskItems" task
    WHERE task."Status" = 4
      AND NOT task."IsDeleted"

    UNION ALL

    SELECT parent."Id", parent."ParentTaskId", child."Depth" + 1, child."Path" || parent."Id"
    FROM "TaskItems" parent
    INNER JOIN impacted child ON parent."Id" = child."ParentTaskId"
    WHERE NOT parent."IsDeleted"
      AND NOT parent."Id" = ANY(child."Path")
),
targets AS
(
    SELECT impacted."Id", MAX(impacted."Depth") AS "Depth"
    FROM impacted
    GROUP BY impacted."Id"
),
preview AS
(
    SELECT
        COUNT(*) FILTER (
        WHERE task."Status" = 4
          AND task."Progress" <> 100
        ) AS "DoneTasksNeedingProgressUpdate",
        COUNT(*) FILTER (
            WHERE task."Status" <> 4
              AND EXISTS
              (
                  SELECT 1
                  FROM "TaskItems" child
                  WHERE child."ParentTaskId" = task."Id"
                    AND NOT child."IsDeleted"
                    AND NOT child."IsArchived"
              )
        ) AS "ParentTasksToRecalculate"
    FROM targets
    INNER JOIN "TaskItems" task ON task."Id" = targets."Id"
)
SELECT
    "DoneTasksNeedingProgressUpdate" + "ParentTasksToRecalculate" AS "RowsScriptWillUpdate",
    "DoneTasksNeedingProgressUpdate",
    "ParentTasksToRecalculate"
FROM preview;

DO $repair$
DECLARE
    v_apply boolean := false;
    v_batch_id uuid := gen_random_uuid();
    v_depth integer;
    v_done_rows integer := 0;
    v_parent_rows integer := 0;
BEGIN
    IF NOT v_apply THEN
        RAISE NOTICE 'Chi xem truoc. Doi v_apply thanh true de ap dung cap nhat.';
        RETURN;
    END IF;

    CREATE TABLE IF NOT EXISTS "TaskProgressRepairBackups"
    (
        "BatchId" uuid NOT NULL,
        "TaskId" uuid NOT NULL,
        "OldProgress" integer NOT NULL,
        "AppliedProgress" integer,
        "AppliedStatus" integer,
        "CreatedAt" timestamp with time zone NOT NULL DEFAULT now(),
        PRIMARY KEY ("BatchId", "TaskId")
    );

    CREATE TEMP TABLE task_progress_repair_targets
    ON COMMIT DROP
    AS
    WITH RECURSIVE impacted ("Id", "ParentTaskId", "Depth", "Path") AS
    (
        SELECT task."Id", task."ParentTaskId", 0, ARRAY[task."Id"]
        FROM "TaskItems" task
        WHERE task."Status" = 4
          AND NOT task."IsDeleted"

        UNION ALL

        SELECT parent."Id", parent."ParentTaskId", child."Depth" + 1, child."Path" || parent."Id"
        FROM "TaskItems" parent
        INNER JOIN impacted child ON parent."Id" = child."ParentTaskId"
        WHERE NOT parent."IsDeleted"
          AND NOT parent."Id" = ANY(child."Path")
    )
    SELECT impacted."Id", MAX(impacted."Depth") AS "Depth"
    FROM impacted
    GROUP BY impacted."Id";

    INSERT INTO "TaskProgressRepairBackups"
        ("BatchId", "TaskId", "OldProgress")
    SELECT v_batch_id, task."Id", task."Progress"
    FROM task_progress_repair_targets target
    INNER JOIN "TaskItems" task ON task."Id" = target."Id"
    ON CONFLICT ("BatchId", "TaskId") DO NOTHING;

    UPDATE "TaskItems" task
    SET "Progress" = 100
    FROM task_progress_repair_targets target
    WHERE task."Id" = target."Id"
      AND task."Status" = 4
      AND NOT task."IsDeleted"
      AND task."Progress" <> 100;
    GET DIAGNOSTICS v_done_rows = ROW_COUNT;

    FOR v_depth IN
        SELECT DISTINCT target."Depth"
        FROM task_progress_repair_targets target
        WHERE target."Depth" > 0
        ORDER BY target."Depth"
    LOOP
        UPDATE "TaskItems" parent
        SET "Progress" = COALESCE(
            (
                SELECT ROUND(
                    SUM(child."Progress"::numeric * child."StoryPoint")
                    / NULLIF(SUM(child."StoryPoint"), 0)
                )::integer
                FROM "TaskItems" child
                WHERE child."ParentTaskId" = parent."Id"
                  AND NOT child."IsDeleted"
                  AND NOT child."IsArchived"
                  AND child."StoryPoint" > 0
            ),
            (
                SELECT ROUND(AVG(child."Progress"::numeric))::integer
                FROM "TaskItems" child
                WHERE child."ParentTaskId" = parent."Id"
                  AND NOT child."IsDeleted"
                  AND NOT child."IsArchived"
            )
        )
        FROM task_progress_repair_targets target
        WHERE target."Id" = parent."Id"
          AND target."Depth" = v_depth
          AND parent."Status" <> 4
          AND NOT parent."IsDeleted"
          AND EXISTS
          (
              SELECT 1
              FROM "TaskItems" child
              WHERE child."ParentTaskId" = parent."Id"
                AND NOT child."IsDeleted"
                AND NOT child."IsArchived"
          );
        GET DIAGNOSTICS v_parent_rows = ROW_COUNT;
        v_done_rows := v_done_rows + v_parent_rows;
    END LOOP;

    UPDATE "TaskProgressRepairBackups" backup
    SET "AppliedProgress" = task."Progress",
        "AppliedStatus" = task."Status"
    FROM "TaskItems" task
    WHERE backup."BatchId" = v_batch_id
      AND backup."TaskId" = task."Id";

    RAISE NOTICE 'BatchId=%, so dong cap nhat=%', v_batch_id, v_done_rows;
END
$repair$;

-- Sau khi ap dung, lay BatchId moi nhat bang:
-- SELECT "BatchId", COUNT(*) FROM "TaskProgressRepairBackups" GROUP BY "BatchId" ORDER BY MAX("CreatedAt") DESC;
--
-- Hoan tac an toan: thay <BATCH_UUID> bang BatchId cua dot can hoan tac.
-- Chi khoi phuc cac dong chua bi doi Progress/Status sau khi script ap dung.
-- BEGIN;
-- UPDATE "TaskItems" task
-- SET "Progress" = backup."OldProgress"
-- FROM "TaskProgressRepairBackups" backup
-- WHERE backup."BatchId" = '<BATCH_UUID>'::uuid
--   AND backup."TaskId" = task."Id"
--   AND backup."AppliedProgress" = task."Progress"
--   AND backup."AppliedStatus" = task."Status";
-- COMMIT;
