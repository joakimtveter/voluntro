using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Voluntro.Platform.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261202124202_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.EnsureSchema(
            name: "platform");

        migrationBuilder.CreateTable(
            name: "inbox",
            schema: "platform",
            columns: table => new
            {
                message_id = table.Column<Guid>(type: "uuid", nullable: false),
                consumer = table.Column<string>(type: "text", nullable: false),
                processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_inbox", x => new { x.message_id, x.consumer });
            });

        migrationBuilder.CreateTable(
            name: "organization",
            schema: "platform",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                short_name = table.Column<string>(type: "character varying(50)", maxLength: 50, nullable: true),
                country = table.Column<string>(type: "text", nullable: false),
                currency = table.Column<string>(type: "text", nullable: false),
                singleton = table.Column<int>(type: "integer", nullable: false, defaultValue: 1),
                address_care_of = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                address_city = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                address_postal_code = table.Column<string>(type: "character varying(4)", maxLength: 4, nullable: true),
                address_street = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: true),
                contact_email = table.Column<string>(type: "character varying(254)", maxLength: 254, nullable: true),
                contact_phone = table.Column<string>(type: "character varying(30)", maxLength: 30, nullable: true),
                localization_default_locale = table.Column<string>(type: "text", nullable: false),
                localization_enabled_locales = table.Column<string[]>(type: "text[]", nullable: false),
                localization_time_zone = table.Column<string>(type: "text", nullable: false),
                organization_number = table.Column<string>(type: "character varying(9)", maxLength: 9, nullable: true),
                website = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: true),
                xmin = table.Column<uint>(type: "xid", rowVersion: true, nullable: false),
                created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                created_by = table.Column<Guid>(type: "uuid", nullable: false),
                modified_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                modified_by = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_organization", x => x.id);
                table.CheckConstraint("ck_organization_singleton", "singleton = 1");
            });

        migrationBuilder.CreateTable(
            name: "outbox",
            schema: "platform",
            columns: table => new
            {
                id = table.Column<Guid>(type: "uuid", nullable: false),
                type = table.Column<string>(type: "text", nullable: false),
                payload = table.Column<string>(type: "jsonb", nullable: false),
                trace_parent = table.Column<string>(type: "text", nullable: true),
                occurred_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                attempts = table.Column<int>(type: "integer", nullable: false),
                next_attempt_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                processed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                failed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("pk_outbox", x => x.id);
            });

        migrationBuilder.CreateIndex(
            name: "ix_organization_singleton",
            schema: "platform",
            table: "organization",
            column: "singleton",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "ix_outbox_next_attempt_at",
            schema: "platform",
            table: "outbox",
            column: "next_attempt_at",
            filter: "processed_at IS NULL AND failed_at IS NULL");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "inbox",
            schema: "platform");

        migrationBuilder.DropTable(
            name: "organization",
            schema: "platform");

        migrationBuilder.DropTable(
            name: "outbox",
            schema: "platform");
    }
}
