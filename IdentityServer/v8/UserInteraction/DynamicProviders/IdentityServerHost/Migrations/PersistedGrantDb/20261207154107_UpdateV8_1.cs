using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace IdentityServerHost.Migrations.PersistedGrantDb
{
    /// <inheritdoc />
    public partial class UpdateV8_1 : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "Version",
                table: "ServerSideSessions",
                type: "INTEGER",
                nullable: false,
                defaultValue: 1);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Version",
                table: "ServerSideSessions");
        }
    }
}
