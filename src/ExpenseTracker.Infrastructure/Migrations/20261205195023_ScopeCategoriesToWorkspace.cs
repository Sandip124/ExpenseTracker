using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace ExpenseTracker.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class ScopeCategoriesToWorkspace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Categories used to be one global list shared by every user. Give every existing
            // workspace its own copy of that list, re-point each transaction to the copy in its
            // own workspace, then drop the global rows. No transaction loses its category.
            migrationBuilder.AddColumn<int>(
                name: "WorkspaceId",
                table: "transaction_category",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "LegacyCategoryId",
                table: "transaction_category",
                type: "integer",
                nullable: true);

            migrationBuilder.Sql("""
                INSERT INTO transaction_category ("CategoryName", "Color", "Icon", "Type", "WorkspaceId", "LegacyCategoryId")
                SELECT c."CategoryName", c."Color", c."Icon", c."Type", w."Id", c."Id"
                FROM transaction_category c
                CROSS JOIN workspace w
                WHERE c."WorkspaceId" IS NULL;
                """);

            migrationBuilder.Sql("""
                UPDATE "transaction" t
                SET "TransactionCategoryId" = n."Id"
                FROM transaction_category n
                WHERE n."LegacyCategoryId" = t."TransactionCategoryId"
                  AND n."WorkspaceId" = t."WorkspaceId";
                """);

            migrationBuilder.Sql("""
                DELETE FROM transaction_category WHERE "WorkspaceId" IS NULL;
                """);

            migrationBuilder.DropColumn(
                name: "LegacyCategoryId",
                table: "transaction_category");

            migrationBuilder.AlterColumn<int>(
                name: "WorkspaceId",
                table: "transaction_category",
                type: "integer",
                nullable: false,
                oldClrType: typeof(int),
                oldType: "integer",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_transaction_category_WorkspaceId",
                table: "transaction_category",
                column: "WorkspaceId");

            migrationBuilder.AddForeignKey(
                name: "FK_transaction_category_workspace_WorkspaceId",
                table: "transaction_category",
                column: "WorkspaceId",
                principalTable: "workspace",
                principalColumn: "Id",
                onDelete: ReferentialAction.Cascade);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_transaction_category_workspace_WorkspaceId",
                table: "transaction_category");

            migrationBuilder.DropIndex(
                name: "IX_transaction_category_WorkspaceId",
                table: "transaction_category");

            migrationBuilder.DropColumn(
                name: "WorkspaceId",
                table: "transaction_category");
        }
    }
}
