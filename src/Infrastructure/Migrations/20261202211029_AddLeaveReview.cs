using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddLeaveReview : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ReviewedAt",
                table: "LeaveRequests",
                type: "TEXT",
                nullable: true);

            // SQLite can add an optional foreign key with its column without rebuilding the table.
            migrationBuilder.Sql("""
                ALTER TABLE "LeaveRequests" ADD COLUMN "ReviewerId" TEXT
                    CONSTRAINT "FK_LeaveRequests_AspNetUsers_ReviewerId"
                    REFERENCES "AspNetUsers" ("Id") ON DELETE RESTRICT;
                """);

            migrationBuilder.CreateIndex(
                name: "IX_LeaveRequests_ReviewerId",
                table: "LeaveRequests",
                column: "ReviewerId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_LeaveRequests_ReviewerId",
                table: "LeaveRequests");

            migrationBuilder.Sql("""
                ALTER TABLE "LeaveRequests" DROP COLUMN "ReviewerId";
                ALTER TABLE "LeaveRequests" DROP COLUMN "ReviewedAt";
                """);
        }
    }
}
