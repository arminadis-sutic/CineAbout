using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace CineAboutApp.Services.Migrations
{
    /// <inheritdoc />
    public partial class ReminderMediaType : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reminders_UserId_TmdbId",
                table: "Reminders");

            migrationBuilder.AddColumn<int>(
                name: "EpisodeNumber",
                table: "Reminders",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EpisodeTitle",
                table: "Reminders",
                type: "nvarchar(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "MediaType",
                table: "Reminders",
                type: "int",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<int>(
                name: "SeasonNumber",
                table: "Reminders",
                type: "int",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_Reminders_UserId_TmdbId_MediaType_SeasonNumber_EpisodeNumber",
                table: "Reminders",
                columns: new[] { "UserId", "TmdbId", "MediaType", "SeasonNumber", "EpisodeNumber" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Reminders_UserId_TmdbId_MediaType_SeasonNumber_EpisodeNumber",
                table: "Reminders");

            migrationBuilder.DropColumn(
                name: "EpisodeNumber",
                table: "Reminders");

            migrationBuilder.DropColumn(
                name: "EpisodeTitle",
                table: "Reminders");

            migrationBuilder.DropColumn(
                name: "MediaType",
                table: "Reminders");

            migrationBuilder.DropColumn(
                name: "SeasonNumber",
                table: "Reminders");

            migrationBuilder.CreateIndex(
                name: "IX_Reminders_UserId_TmdbId",
                table: "Reminders",
                columns: new[] { "UserId", "TmdbId" },
                unique: true);
        }
    }
}
