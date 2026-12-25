using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class SyncUserToEmployeeProfileTrigger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                CREATE OR REPLACE FUNCTION fn_sync_user_to_employee_profile()
                RETURNS TRIGGER
                LANGUAGE plpgsql
                AS $$
                DECLARE
                    v_full_name TEXT;
                    v_email TEXT;
                    v_is_active BOOLEAN;
                BEGIN
                    v_email := LOWER(TRIM(COALESCE(NEW."Email", '')));
                    v_full_name := TRIM(CONCAT_WS(' ', NULLIF(TRIM(COALESCE(NEW."FirstName", '')), ''), NULLIF(TRIM(COALESCE(NEW."LastName", '')), '')));
                    v_is_active := (NEW."Status" = 'Active' AND NOT NEW."IsDeleted");

                    UPDATE "EmployeeProfiles"
                    SET
                        "Email" = CASE WHEN v_email <> '' THEN v_email ELSE "Email" END,
                        "FullName" = CASE WHEN v_full_name <> '' THEN v_full_name ELSE "FullName" END,
                        "IsActive" = v_is_active,
                        "IsDeleted" = NEW."IsDeleted",
                        "DeletedAt" = NEW."DeletedAt",
                        "UpdatedAt" = NOW()
                    WHERE "UserId" = NEW."Id"
                      AND (
                          "Email" IS DISTINCT FROM CASE WHEN v_email <> '' THEN v_email ELSE "Email" END
                          OR "FullName" IS DISTINCT FROM CASE WHEN v_full_name <> '' THEN v_full_name ELSE "FullName" END
                          OR "IsActive" IS DISTINCT FROM v_is_active
                          OR "IsDeleted" IS DISTINCT FROM NEW."IsDeleted"
                          OR "DeletedAt" IS DISTINCT FROM NEW."DeletedAt"
                      );

                    RETURN NEW;
                END;
                $$;

                DROP TRIGGER IF EXISTS trg_sync_user_to_employee_profile ON "Users";
                CREATE TRIGGER trg_sync_user_to_employee_profile
                AFTER UPDATE OF "Email", "FirstName", "LastName", "Status", "IsDeleted" ON "Users"
                FOR EACH ROW
                WHEN (pg_trigger_depth() < 1)
                EXECUTE FUNCTION fn_sync_user_to_employee_profile();

                -- Đồng bộ 1 lần dữ liệu cũ đang lệch giữa Users và EmployeeProfiles (bỏ qua nếu Email mới bị trùng hồ sơ khác)
                UPDATE "EmployeeProfiles" ep
                SET
                    "Email" = CASE
                        WHEN LOWER(TRIM(COALESCE(u."Email", ''))) <> ''
                             AND NOT EXISTS (
                                 SELECT 1
                                 FROM "EmployeeProfiles" other
                                 WHERE other."Email" = LOWER(TRIM(u."Email"))
                                   AND other."UserId" <> u."Id"
                             )
                        THEN LOWER(TRIM(u."Email"))
                        ELSE ep."Email"
                    END,
                    "FullName" = CASE
                        WHEN TRIM(CONCAT_WS(' ', NULLIF(TRIM(COALESCE(u."FirstName", '')), ''), NULLIF(TRIM(COALESCE(u."LastName", '')), ''))) <> ''
                        THEN TRIM(CONCAT_WS(' ', NULLIF(TRIM(COALESCE(u."FirstName", '')), ''), NULLIF(TRIM(COALESCE(u."LastName", '')), '')))
                        ELSE ep."FullName"
                    END,
                    "IsActive" = (u."Status" = 'Active' AND NOT u."IsDeleted"),
                    "IsDeleted" = u."IsDeleted",
                    "DeletedAt" = u."DeletedAt",
                    "UpdatedAt" = NOW()
                FROM "Users" u
                WHERE ep."UserId" = u."Id"
                  AND (
                      ep."Email" IS DISTINCT FROM LOWER(TRIM(COALESCE(u."Email", '')))
                      OR ep."FullName" IS DISTINCT FROM TRIM(CONCAT_WS(' ', NULLIF(TRIM(COALESCE(u."FirstName", '')), ''), NULLIF(TRIM(COALESCE(u."LastName", '')), '')))
                      OR ep."IsActive" IS DISTINCT FROM (u."Status" = 'Active' AND NOT u."IsDeleted")
                      OR ep."IsDeleted" IS DISTINCT FROM u."IsDeleted"
                      OR ep."DeletedAt" IS DISTINCT FROM u."DeletedAt"
                  );
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER IF EXISTS trg_sync_user_to_employee_profile ON "Users";
                DROP FUNCTION IF EXISTS fn_sync_user_to_employee_profile();
                """);
        }
    }
}
