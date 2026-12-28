using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace TeamTasks.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddCompletedAtIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateIndex(
                name: "IX_Tasks_CompletedAt",
                table: "Tasks",
                column: "CompletedAt");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_Tasks_CompletedAt",
                table: "Tasks");
        }
    }
}
