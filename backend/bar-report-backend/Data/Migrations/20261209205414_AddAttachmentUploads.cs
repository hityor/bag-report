using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace bar_report_backend.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddAttachmentUploads : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "AttachmentUploads",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    UploaderId = table.Column<Guid>(type: "uuid", nullable: false),
                    SoftwareId = table.Column<Guid>(type: "uuid", nullable: false),
                    TicketId = table.Column<Guid>(type: "uuid", nullable: true),
                    DiscussionOnly = table.Column<bool>(type: "boolean", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    FileName = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    MediaType = table.Column<string>(type: "character varying(127)", maxLength: 127, nullable: false),
                    SizeBytes = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_AttachmentUploads", x => x.Id);
                    table.ForeignKey(
                        name: "FK_AttachmentUploads_BugTickets_TicketId",
                        column: x => x.TicketId,
                        principalTable: "BugTickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttachmentUploads_Employees_UploaderId",
                        column: x => x.UploaderId,
                        principalTable: "Employees",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_AttachmentUploads_Software_SoftwareId",
                        column: x => x.SoftwareId,
                        principalTable: "Software",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentUploads_ExpiresAt",
                table: "AttachmentUploads",
                column: "ExpiresAt",
                filter: "\"TicketId\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentUploads_SoftwareId",
                table: "AttachmentUploads",
                column: "SoftwareId");

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentUploads_TicketId",
                table: "AttachmentUploads",
                column: "TicketId");

            migrationBuilder.CreateIndex(
                name: "IX_AttachmentUploads_UploaderId",
                table: "AttachmentUploads",
                column: "UploaderId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "AttachmentUploads");
        }
    }
}
