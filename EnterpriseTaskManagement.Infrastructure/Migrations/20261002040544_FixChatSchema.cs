using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixChatSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                ALTER TABLE "ConversationMembers"
                    DROP CONSTRAINT IF EXISTS "FK_ConversationMembers_EmployeeProfiles_EmployeeId";

                DROP INDEX IF EXISTS "IX_ConversationMembers_ConversationId_EmployeeId";
                DROP INDEX IF EXISTS "IX_ConversationMembers_EmployeeId";

                ALTER TABLE "ConversationMembers"
                    ADD COLUMN IF NOT EXISTS "UserId" uuid;

                UPDATE "ConversationMembers" AS cm
                SET "UserId" = ep."UserId"
                FROM "EmployeeProfiles" AS ep
                WHERE ep."Id" = cm."EmployeeId";

                DO $$
                BEGIN
                    IF EXISTS (
                        SELECT 1
                        FROM "ConversationMembers"
                        WHERE "UserId" IS NULL
                    ) THEN
                        RAISE EXCEPTION 'Cannot migrate ConversationMembers: UserId could not be resolved from EmployeeId.';
                    END IF;
                END $$;

                ALTER TABLE "ConversationMembers"
                    ALTER COLUMN "UserId" SET NOT NULL;

                ALTER TABLE "ConversationMembers"
                    DROP COLUMN IF EXISTS "EmployeeId";

                ALTER TABLE "ConversationMembers"
                    ALTER COLUMN "Role" TYPE integer
                    USING CASE lower(trim("Role"))
                        WHEN 'owner' THEN 1
                        WHEN 'administrator' THEN 2
                        WHEN 'member' THEN 3
                        ELSE 3
                    END;

                CREATE UNIQUE INDEX IF NOT EXISTS "IX_ConversationMembers_ConversationId_UserId"
                    ON "ConversationMembers" ("ConversationId", "UserId");

                CREATE INDEX IF NOT EXISTS "IX_ConversationMembers_UserId_IsActive"
                    ON "ConversationMembers" ("UserId", "IsActive");
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "Conversations"
                    ADD COLUMN IF NOT EXISTS "DirectKey" character varying(80),
                    ADD COLUMN IF NOT EXISTS "LastMessageId" uuid;

                ALTER TABLE "Conversations"
                    ALTER COLUMN "ConversationType" TYPE integer
                    USING CASE lower(trim("ConversationType"))
                        WHEN 'direct' THEN 1
                        WHEN 'group' THEN 2
                        WHEN 'project' THEN 3
                        WHEN 'department' THEN 4
                        ELSE 2
                    END;

                ALTER TABLE "Conversations"
                    ALTER COLUMN "Description" TYPE character varying(1000);

                CREATE UNIQUE INDEX IF NOT EXISTS "IX_Conversations_DirectKey"
                    ON "Conversations" ("DirectKey");
                """);

            migrationBuilder.Sql("""
                ALTER TABLE "Messages"
                    DROP CONSTRAINT IF EXISTS "FK_Messages_Conversations_ConversationId",
                    DROP CONSTRAINT IF EXISTS "FK_Messages_Conversations_ConversationsId",
                    DROP CONSTRAINT IF EXISTS "FK_Messages_Messages_ForwardFromMessageId",
                    DROP CONSTRAINT IF EXISTS "FK_Messages_Messages_ReplyToMessageId";

                DROP INDEX IF EXISTS "IX_Messages_ConversationId";
                DROP INDEX IF EXISTS "IX_Messages_ConversationsId";
                DROP INDEX IF EXISTS "IX_Messages_ForwardFromMessageId";
                DROP INDEX IF EXISTS "IX_Messages_IsDeleted";
                DROP INDEX IF EXISTS "IX_Messages_IsPinned";
                DROP INDEX IF EXISTS "IX_Messages_MessageType";
                DROP INDEX IF EXISTS "IX_Messages_SenderId";
                DROP INDEX IF EXISTS "IX_Messages_SentAt";

                ALTER TABLE "Messages"
                    ADD COLUMN IF NOT EXISTS "ClientMessageId" uuid,
                    ADD COLUMN IF NOT EXISTS "DeletedAt" timestamp with time zone,
                    ADD COLUMN IF NOT EXISTS "DeletedBy" uuid;

                ALTER TABLE "Messages"
                    ALTER COLUMN "MessageType" TYPE integer
                    USING CASE lower(trim("MessageType"))
                        WHEN 'text' THEN 1
                        WHEN 'image' THEN 2
                        WHEN 'file' THEN 3
                        WHEN 'video' THEN 4
                        WHEN 'audio' THEN 5
                        WHEN 'system' THEN 6
                        ELSE 1
                    END;

                ALTER TABLE "Messages"
                    ALTER COLUMN "Content" TYPE character varying(4000);

                ALTER TABLE "Messages"
                    DROP COLUMN IF EXISTS "ConversationsId",
                    DROP COLUMN IF EXISTS "ForwardFromMessageId",
                    DROP COLUMN IF EXISTS "ForwardFromConversationId",
                    DROP COLUMN IF EXISTS "ReactionCount",
                    DROP COLUMN IF EXISTS "IsPinned",
                    DROP COLUMN IF EXISTS "IsEdited",
                    DROP COLUMN IF EXISTS "IsDeleted";

                ALTER TABLE "Messages"
                    ADD CONSTRAINT "FK_Messages_Conversations_ConversationId"
                        FOREIGN KEY ("ConversationId") REFERENCES "Conversations" ("Id") ON DELETE RESTRICT,
                    ADD CONSTRAINT "FK_Messages_Messages_ReplyToMessageId"
                        FOREIGN KEY ("ReplyToMessageId") REFERENCES "Messages" ("Id") ON DELETE SET NULL;

                CREATE INDEX IF NOT EXISTS "IX_Messages_ConversationId_SentAt"
                    ON "Messages" ("ConversationId", "SentAt");

                CREATE UNIQUE INDEX IF NOT EXISTS "IX_Messages_ConversationId_SenderId_ClientMessageId"
                    ON "Messages" ("ConversationId", "SenderId", "ClientMessageId");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
