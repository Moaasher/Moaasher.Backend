using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EGX.Vision.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRefreshTokenSessionExpiry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "session_expires_at",
                table: "refresh_tokens",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.Sql(
                "UPDATE refresh_tokens SET session_expires_at = expires_at;");

            migrationBuilder.AlterColumn<DateTimeOffset>(
                name: "session_expires_at",
                table: "refresh_tokens",
                type: "timestamp with time zone",
                nullable: false,
                oldClrType: typeof(DateTimeOffset),
                oldType: "timestamp with time zone",
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "session_expires_at",
                table: "refresh_tokens");
        }
    }
}
