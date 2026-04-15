using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace gestion_rh.Migrations
{
    /// <inheritdoc />
    public partial class AddLeaveBalanceWorkflow : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "LeaveBalanceDays",
                table: "Employees",
                type: "decimal(10,2)",
                precision: 10,
                scale: 2,
                nullable: false,
                defaultValue: 30m);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "LeaveBalanceDays",
                table: "Employees");
        }
    }
}
