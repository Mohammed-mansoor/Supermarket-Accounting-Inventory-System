using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Suppermaket.Migrations
{
    public partial class AddAllowPostingToChartOfAccounts : Migration
    {
        protected override void Up(MigrationBuilder migrationBuilder)
        {
          

            migrationBuilder.AddColumn<bool>(
                name: "AllowPosting",
                table: "chartOfAccounts",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<bool>(
                name: "IsActive",
                table: "chartOfAccounts",
                type: "bit",
                nullable: false,
                defaultValue: false);
            //ضبط الحسابات التي لديها ابناء
            migrationBuilder.AddColumn<bool>(
     name: "AllowPosting",
     table: "chartOfAccounts",
     type: "bit",
     nullable: false,
     defaultValue: true);

            migrationBuilder.Sql(@"
UPDATE [chartOfAccounts]
SET [AllowPosting] = 0
WHERE EXISTS
(
    SELECT 1
    FROM [chartOfAccounts] child
    WHERE child.[ParentID] = [chartOfAccounts].[AccountID]
)");


        }

        protected override void Down(MigrationBuilder migrationBuilder)
        {
           
            migrationBuilder.DropColumn(
                name: "AllowPosting",
                table: "chartOfAccounts");

            migrationBuilder.DropColumn(
                name: "IsActive",
                table: "chartOfAccounts");

            
        }
    }
}
