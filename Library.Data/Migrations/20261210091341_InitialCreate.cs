using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Library.Data.Migrations;

/// <inheritdoc />
public partial class _20261210091341_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "Categories",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Name = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Description = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Categories", x => x.Id);
            });

        migrationBuilder.CreateTable(
            name: "Users",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                MemberCode = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false),
                PasswordHash = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                FullName = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: false),
                Email = table.Column<string>(type: "nvarchar(100)", maxLength: 100, nullable: true),
                Phone = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                Role = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "READER"),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                LastLoginAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Users", x => x.Id);
                table.CheckConstraint("CK_Users_Role", "[Role] IN ('ADMIN', 'LIBRARIAN', 'READER')");
            });

        migrationBuilder.CreateTable(
            name: "Books",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Title = table.Column<string>(type: "nvarchar(200)", maxLength: 200, nullable: false),
                Author = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: false),
                Publisher = table.Column<string>(type: "nvarchar(150)", maxLength: 150, nullable: true),
                PublishYear = table.Column<int>(type: "int", nullable: true),
                ISBN = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                CategoryId = table.Column<int>(type: "int", nullable: false),
                TotalQuantity = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                AvailableQuantity = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                Description = table.Column<string>(type: "nvarchar(1000)", maxLength: 1000, nullable: true),
                CoverImageUrl = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true),
                ShelfLocation = table.Column<string>(type: "nvarchar(50)", maxLength: 50, nullable: true),
                IsActive = table.Column<bool>(type: "bit", nullable: false, defaultValue: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Books", x => x.Id);
                table.CheckConstraint("CK_Books_Quantity", "[TotalQuantity] >= 0 AND [AvailableQuantity] >= 0 AND [AvailableQuantity] <= [TotalQuantity]");
                table.ForeignKey(
                    name: "FK_Books_Categories_CategoryId",
                    column: x => x.CategoryId,
                    principalTable: "Categories",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
            });

        migrationBuilder.CreateTable(
            name: "Readers",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                UserId = table.Column<int>(type: "int", nullable: false),
                DateOfBirth = table.Column<DateTime>(type: "datetime2", nullable: true),
                Gender = table.Column<string>(type: "nvarchar(10)", maxLength: 10, nullable: true),
                Address = table.Column<string>(type: "nvarchar(255)", maxLength: 255, nullable: true),
                IdentityNumber = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                CardIssueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                CardExpiryDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                MaxBorrowBooks = table.Column<int>(type: "int", nullable: false, defaultValue: 3),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "ACTIVE"),
                Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_Readers", x => x.Id);
                table.CheckConstraint("CK_Readers_MaxBorrowBooks", "[MaxBorrowBooks] > 0");
                table.CheckConstraint("CK_Readers_Status", "[Status] IN ('ACTIVE', 'EXPIRED', 'LOCKED')");
                table.ForeignKey(
                    name: "FK_Readers_Users_UserId",
                    column: x => x.UserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateTable(
            name: "BorrowSlips",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                Code = table.Column<string>(type: "nvarchar(30)", maxLength: 30, nullable: false),
                ReaderId = table.Column<int>(type: "int", nullable: false),
                BorrowDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                DueDate = table.Column<DateTime>(type: "datetime2", nullable: false),
                ReturnDate = table.Column<DateTime>(type: "datetime2", nullable: true),
                Status = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: false, defaultValue: "PENDING"),
                Note = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                RejectReason = table.Column<string>(type: "nvarchar(500)", maxLength: 500, nullable: true),
                RenewCount = table.Column<int>(type: "int", nullable: false),
                ProcessedByUserId = table.Column<int>(type: "int", nullable: true),
                ProcessedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                CreatedAt = table.Column<DateTime>(type: "datetime2", nullable: false, defaultValueSql: "GETUTCDATE()"),
                UpdatedAt = table.Column<DateTime>(type: "datetime2", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BorrowSlips", x => x.Id);
                table.CheckConstraint("CK_BorrowSlips_Dates", "[DueDate] >= [BorrowDate]");
                table.CheckConstraint("CK_BorrowSlips_Status", "[Status] IN ('PENDING', 'APPROVED', 'REJECTED', 'RETURNED', 'OVERDUE')");
                table.ForeignKey(
                    name: "FK_BorrowSlips_Readers_ReaderId",
                    column: x => x.ReaderId,
                    principalTable: "Readers",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_BorrowSlips_Users_ProcessedByUserId",
                    column: x => x.ProcessedByUserId,
                    principalTable: "Users",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.SetNull);
            });

        migrationBuilder.CreateTable(
            name: "BorrowSlipDetails",
            columns: table => new
            {
                Id = table.Column<int>(type: "int", nullable: false)
                    .Annotation("SqlServer:Identity", "1, 1"),
                BorrowSlipId = table.Column<int>(type: "int", nullable: false),
                BookId = table.Column<int>(type: "int", nullable: false),
                Quantity = table.Column<int>(type: "int", nullable: false),
                IsReturned = table.Column<bool>(type: "bit", nullable: false),
                ReturnedAt = table.Column<DateTime>(type: "datetime2", nullable: true),
                Condition = table.Column<string>(type: "nvarchar(20)", maxLength: 20, nullable: true),
                Note = table.Column<string>(type: "nvarchar(300)", maxLength: 300, nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_BorrowSlipDetails", x => x.Id);
                table.CheckConstraint("CK_BorrowSlipDetails_Quantity", "[Quantity] > 0");
                table.ForeignKey(
                    name: "FK_BorrowSlipDetails_Books_BookId",
                    column: x => x.BookId,
                    principalTable: "Books",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Restrict);
                table.ForeignKey(
                    name: "FK_BorrowSlipDetails_BorrowSlips_BorrowSlipId",
                    column: x => x.BorrowSlipId,
                    principalTable: "BorrowSlips",
                    principalColumn: "Id",
                    onDelete: ReferentialAction.Cascade);
            });

        migrationBuilder.CreateIndex(
            name: "IX_Books_Author",
            table: "Books",
            column: "Author");

        migrationBuilder.CreateIndex(
            name: "IX_Books_CategoryId",
            table: "Books",
            column: "CategoryId");

        migrationBuilder.CreateIndex(
            name: "IX_Books_ISBN",
            table: "Books",
            column: "ISBN");

        migrationBuilder.CreateIndex(
            name: "IX_Books_Title",
            table: "Books",
            column: "Title");

        migrationBuilder.CreateIndex(
            name: "IX_BorrowSlipDetails_BookId",
            table: "BorrowSlipDetails",
            column: "BookId");

        migrationBuilder.CreateIndex(
            name: "IX_BorrowSlipDetails_BorrowSlipId_BookId",
            table: "BorrowSlipDetails",
            columns: new[] { "BorrowSlipId", "BookId" },
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_BorrowSlips_Code",
            table: "BorrowSlips",
            column: "Code",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_BorrowSlips_ProcessedByUserId",
            table: "BorrowSlips",
            column: "ProcessedByUserId");

        migrationBuilder.CreateIndex(
            name: "IX_BorrowSlips_ReaderId",
            table: "BorrowSlips",
            column: "ReaderId");

        migrationBuilder.CreateIndex(
            name: "IX_BorrowSlips_Status",
            table: "BorrowSlips",
            column: "Status");

        migrationBuilder.CreateIndex(
            name: "IX_Categories_Name",
            table: "Categories",
            column: "Name",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Readers_UserId",
            table: "Readers",
            column: "UserId",
            unique: true);

        migrationBuilder.CreateIndex(
            name: "IX_Users_MemberCode",
            table: "Users",
            column: "MemberCode",
            unique: true);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "BorrowSlipDetails");

        migrationBuilder.DropTable(
            name: "Books");

        migrationBuilder.DropTable(
            name: "BorrowSlips");

        migrationBuilder.DropTable(
            name: "Categories");

        migrationBuilder.DropTable(
            name: "Readers");

        migrationBuilder.DropTable(
            name: "Users");
    }
}
