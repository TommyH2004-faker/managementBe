using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EnterpriseTaskManagement.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class FixConversation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TABLE IF EXISTS "MessageAttachments" CASCADE;
                DROP TABLE IF EXISTS "MessageMentions" CASCADE;
                DROP TABLE IF EXISTS "MessageReactions" CASCADE;

                CREATE TABLE "MessageAttachments" (
                    "Id" uuid NOT NULL,
                    "ConversationId" uuid NOT NULL,
                    "MessageId" uuid NULL,
                    "FileName" character varying(255) NOT NULL,
                    "OriginalFileName" character varying(255) NOT NULL,
                    "StoragePath" character varying(500) NOT NULL,
                    "ContentType" character varying(150) NOT NULL,
                    "FileSize" bigint NOT NULL,
                    "ThumbnailPath" character varying(500) NULL,
                    "Width" integer NULL,
                    "Height" integer NULL,
                    "DurationSeconds" bigint NULL,
                    "UploadedBy" uuid NOT NULL,
                    "UploadedAt" timestamp with time zone NOT NULL,
                    "IsDeleted" boolean NOT NULL,
                    CONSTRAINT "PK_MessageAttachments" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_MessageAttachments_Conversations_ConversationId" FOREIGN KEY ("ConversationId") REFERENCES "Conversations" ("Id") ON DELETE RESTRICT,
                    CONSTRAINT "FK_MessageAttachments_Messages_MessageId" FOREIGN KEY ("MessageId") REFERENCES "Messages" ("Id") ON DELETE SET NULL
                );

                CREATE TABLE IF NOT EXISTS "MessageMentions" (
                    "Id" uuid NOT NULL,
                    "MessageId" uuid NOT NULL,
                    "MentionedUserId" uuid NOT NULL,
                    "MentionedAt" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_MessageMentions" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_MessageMentions_Messages_MessageId" FOREIGN KEY ("MessageId") REFERENCES "Messages" ("Id") ON DELETE RESTRICT
                );

                CREATE TABLE IF NOT EXISTS "MessageReactions" (
                    "Id" uuid NOT NULL,
                    "MessageId" uuid NOT NULL,
                    "UserId" uuid NOT NULL,
                    "ReactionType" integer NOT NULL,
                    "ReactedAt" timestamp with time zone NOT NULL,
                    CONSTRAINT "PK_MessageReactions" PRIMARY KEY ("Id"),
                    CONSTRAINT "FK_MessageReactions_Messages_MessageId" FOREIGN KEY ("MessageId") REFERENCES "Messages" ("Id") ON DELETE RESTRICT
                );

                CREATE INDEX IF NOT EXISTS "IX_MessageAttachments_ConversationId" ON "MessageAttachments" ("ConversationId");
                CREATE INDEX IF NOT EXISTS "IX_MessageAttachments_MessageId" ON "MessageAttachments" ("MessageId");
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_MessageMentions_MessageId_MentionedUserId" ON "MessageMentions" ("MessageId", "MentionedUserId");
                CREATE UNIQUE INDEX IF NOT EXISTS "IX_MessageReactions_MessageId_UserId" ON "MessageReactions" ("MessageId", "UserId");
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "MessageAttachments");

            migrationBuilder.DropTable(
                name: "MessageMentions");

            migrationBuilder.DropTable(
                name: "MessageReactions");
        }
    }
}
