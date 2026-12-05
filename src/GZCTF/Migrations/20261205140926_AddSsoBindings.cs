using System;
using System.Net;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace GZCTF.Migrations;

/// <inheritdoc />
public partial class AddSsoBindings : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "SsoEntryTickets",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                Nonce = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                PlatformCode = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                DeviceId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                CreatedFrom = table.Column<IPAddress>(type: "inet", nullable: false),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ExpiresAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                ConsumedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_SsoEntryTickets", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "UserSsoBindings",
            columns: table => new
            {
                Id = table.Column<int>(type: "integer", nullable: false)
                    .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityByDefaultColumn),
                SsoSubject = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                ContestId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                DeviceId = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                DisplayName = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                SeatNo = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                CreatedAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                LastLoginAtUtc = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                UserId = table.Column<Guid>(type: "uuid", nullable: false)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_UserSsoBindings", x => x.Id);
                table.ForeignKey(
                    name: "FK_UserSsoBindings_AspNetUsers_UserId",
                    column: x => x.UserId,
                    principalTable: "AspNetUsers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_SsoEntryTickets_ExpiresAtUtc",
            table: "SsoEntryTickets",
            column: "ExpiresAtUtc");

        migrationBuilder.CreateIndex(
            name: "IX_SsoEntryTickets_Nonce",
            table: "SsoEntryTickets",
            column: "Nonce",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserSsoBindings_SsoSubject",
            table: "UserSsoBindings",
            column: "SsoSubject",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_UserSsoBindings_UserId",
            table: "UserSsoBindings",
            column: "UserId");
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "SsoEntryTickets");

        migrationBuilder.DropTable(
            name: "UserSsoBindings");
    }
}
