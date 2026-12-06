using System;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Servora.Api.Infrastructure.Data.Migrations
{
    /// <inheritdoc />
    public partial class AddFinanceTaxAndProfitDistribution : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "country_code",
                table: "workspaces",
                type: "varchar(10)",
                maxLength: 10,
                nullable: false,
                defaultValue: "ID")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "settlement_pocket_id",
                table: "workspace_payment_gateways",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_tax_exempt",
                table: "ticket_inventory_usages",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AlterColumn<string>(
                name: "dispatch_notes",
                table: "service_tickets",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "WarrantyTerms",
                table: "service_tickets",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(1000)",
                oldMaxLength: 1000,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "RepairNotes",
                table: "service_tickets",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(4000)",
                oldMaxLength: 4000,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "InitialDiagnosis",
                table: "service_tickets",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(2000)",
                oldMaxLength: 2000,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "Diagnosis",
                table: "service_tickets",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "varchar(4000)",
                oldMaxLength: 4000,
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "tax_amount",
                table: "service_tickets",
                type: "decimal(18,2)",
                precision: 18,
                scale: 2,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<string>(
                name: "tax_calculation_mode",
                table: "service_tickets",
                type: "varchar(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Exclusive")
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<int>(
                name: "tax_rate_id",
                table: "service_tickets",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "tax_rate_name_snapshot",
                table: "service_tickets",
                type: "varchar(80)",
                maxLength: 80,
                nullable: true)
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AddColumn<decimal>(
                name: "tax_rate_percent",
                table: "service_tickets",
                type: "decimal(9,4)",
                precision: 9,
                scale: 4,
                nullable: false,
                defaultValue: 0m);

            migrationBuilder.AddColumn<bool>(
                name: "is_tax_exempt",
                table: "service_ticket_work_items",
                type: "tinyint(1)",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "financial_pocket_id",
                table: "payment_records",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "financial_transaction_id",
                table: "inventory_movements",
                type: "int",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "cost_categories",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    description = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    sort_order = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    is_post_profit_allocation = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    created_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_cost_categories", x => x.id);
                    table.ForeignKey(
                        name: "FK_cost_categories_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "financial_month_closures",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    year = table.Column<int>(type: "int", nullable: false),
                    month = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    opening_total_balance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    total_inflows = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    total_outflows = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    closing_total_balance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    snapshot_json = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    notes = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    closed_by_user_id = table.Column<int>(type: "int", nullable: false),
                    closed_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    reopened_by_user_id = table.Column<int>(type: "int", nullable: true),
                    reopened_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true),
                    reopen_reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_month_closures", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_month_closures_users_closed_by_user_id",
                        column: x => x.closed_by_user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_financial_month_closures_users_reopened_by_user_id",
                        column: x => x.reopened_by_user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_month_closures_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "financial_pockets",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    pocket_type = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    allow_for_sales_payments = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    opening_balance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    account_group = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    is_operational_float = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    target_float_balance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    default_settlement_pocket_id = table.Column<int>(type: "int", nullable: true),
                    default_fee_percent = table.Column<decimal>(type: "decimal(7,4)", precision: 7, scale: 4, nullable: true),
                    default_fixed_fee = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    notes = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    sort_order = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    archived_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_pockets", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_pockets_financial_pockets_default_settlement_pocke~",
                        column: x => x.default_settlement_pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_pockets_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "tax_rates",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    code = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    rate_percent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    tax_type = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    is_default = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    sort_order = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    created_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_tax_rates", x => x.id);
                    table.ForeignKey(
                        name: "FK_tax_rates_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "financial_distribution_runs",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    year = table.Column<int>(type: "int", nullable: false),
                    month = table.Column<int>(type: "int", nullable: false),
                    status = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    base_mode = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false, defaultValue: "CashBasis")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    manual_distributable_base_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    distributable_base_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    accrual_profit_reference = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    total_allocations = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    total_savings_transfers = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    total_float_replenishment = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    staff_payroll_paid = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    staff_payroll_pending = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    payroll_rounding_sweep = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    owner_pool_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    total_owner_draws = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    rounding_remainder_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    remainder_target_pocket_id = table.Column<int>(type: "int", nullable: true),
                    capital_reinvestment_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    unallocated_final_balance = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    notes = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    snapshot_json = table.Column<string>(type: "longtext", nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    executed_by_user_id = table.Column<int>(type: "int", nullable: true),
                    executed_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true),
                    voided_by_user_id = table.Column<int>(type: "int", nullable: true),
                    voided_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true),
                    void_reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_distribution_runs", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_distribution_runs_financial_pockets_remainder_targ~",
                        column: x => x.remainder_target_pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_distribution_runs_users_executed_by_user_id",
                        column: x => x.executed_by_user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_distribution_runs_users_voided_by_user_id",
                        column: x => x.voided_by_user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_distribution_runs_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "payroll_payouts",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    workspace_user_id = table.Column<int>(type: "int", nullable: false),
                    period_start = table.Column<DateOnly>(type: "date", nullable: false),
                    period_end = table.Column<DateOnly>(type: "date", nullable: false),
                    amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    pocket_id = table.Column<int>(type: "int", nullable: false),
                    paid_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    notes = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_by_user_id = table.Column<int>(type: "int", nullable: false),
                    is_voided = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    voided_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true),
                    voided_by_user_id = table.Column<int>(type: "int", nullable: true),
                    void_reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_payroll_payouts", x => x.id);
                    table.ForeignKey(
                        name: "FK_payroll_payouts_financial_pockets_pocket_id",
                        column: x => x.pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_payouts_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_payouts_users_voided_by_user_id",
                        column: x => x.voided_by_user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_payroll_payouts_workspace_users_workspace_user_id",
                        column: x => x.workspace_user_id,
                        principalTable: "workspace_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_payroll_payouts_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "profit_distribution_configs",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    base_mode = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false, defaultValue: "CashBasis")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    default_source_pocket_id = table.Column<int>(type: "int", nullable: true),
                    remainder_target_pocket_id = table.Column<int>(type: "int", nullable: true),
                    default_owner_rounding_mode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    default_owner_rounding_unit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 1000m),
                    include_pending_payroll = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    warn_cash_exceeds_accrual = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_profit_distribution_configs", x => x.id);
                    table.ForeignKey(
                        name: "FK_profit_distribution_configs_financial_pockets_default_source~",
                        column: x => x.default_source_pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_profit_distribution_configs_financial_pockets_remainder_targ~",
                        column: x => x.remainder_target_pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_profit_distribution_configs_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "profit_distribution_owners",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    display_name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    workspace_user_id = table.Column<int>(type: "int", nullable: true),
                    share_percent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    default_source_pocket_id = table.Column<int>(type: "int", nullable: true),
                    rounding_mode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    rounding_unit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 1000m),
                    sort_order = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_profit_distribution_owners", x => x.id);
                    table.ForeignKey(
                        name: "FK_profit_distribution_owners_financial_pockets_default_source_~",
                        column: x => x.default_source_pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_profit_distribution_owners_workspace_users_workspace_user_id",
                        column: x => x.workspace_user_id,
                        principalTable: "workspace_users",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_profit_distribution_owners_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "profit_distribution_rules",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    name = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    code = table.Column<string>(type: "varchar(50)", maxLength: 50, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    rule_type = table.Column<string>(type: "varchar(40)", maxLength: 40, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    action_type = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    percentage = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: true),
                    fixed_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    headcount_source = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    manual_headcount = table.Column<int>(type: "int", nullable: true),
                    default_source_pocket_id = table.Column<int>(type: "int", nullable: true),
                    target_pocket_id = table.Column<int>(type: "int", nullable: true),
                    cost_category_id = table.Column<int>(type: "int", nullable: true),
                    rounding_mode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    rounding_unit = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false, defaultValue: 1m),
                    sort_order = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    is_active = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_profit_distribution_rules", x => x.id);
                    table.ForeignKey(
                        name: "FK_profit_distribution_rules_cost_categories_cost_category_id",
                        column: x => x.cost_category_id,
                        principalTable: "cost_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_profit_distribution_rules_financial_pockets_default_source_p~",
                        column: x => x.default_source_pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_profit_distribution_rules_financial_pockets_target_pocket_id",
                        column: x => x.target_pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_profit_distribution_rules_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "financial_transactions",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    transaction_number = table.Column<string>(type: "varchar(60)", maxLength: 60, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    type = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    direction = table.Column<string>(type: "varchar(10)", maxLength: 10, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    pocket_id = table.Column<int>(type: "int", nullable: false),
                    subtotal_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    discount_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    shipping_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    tax_rate_id = table.Column<int>(type: "int", nullable: true),
                    tax_rate_name_snapshot = table.Column<string>(type: "varchar(80)", maxLength: 80, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    tax_rate_percent = table.Column<decimal>(type: "decimal(9,4)", precision: 9, scale: 4, nullable: false),
                    tax_calculation_mode = table.Column<string>(type: "varchar(20)", maxLength: 20, nullable: false, defaultValue: "Exclusive")
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    tax_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    net_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    transaction_date = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    reference_number = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    counterparty_name = table.Column<string>(type: "varchar(180)", maxLength: 180, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    notes = table.Column<string>(type: "varchar(1000)", maxLength: 1000, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    service_ticket_id = table.Column<int>(type: "int", nullable: true),
                    payment_record_id = table.Column<int>(type: "int", nullable: true),
                    customer_id = table.Column<int>(type: "int", nullable: true),
                    cost_category_id = table.Column<int>(type: "int", nullable: true),
                    asset_id = table.Column<int>(type: "int", nullable: true),
                    payroll_payout_id = table.Column<int>(type: "int", nullable: true),
                    transfer_group_key = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    created_by_user_id = table.Column<int>(type: "int", nullable: true),
                    is_voided = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    voided_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true),
                    voided_by_user_id = table.Column<int>(type: "int", nullable: true),
                    void_reason = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    is_reconciled = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    reconciled_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true),
                    reconciled_by_user_id = table.Column<int>(type: "int", nullable: true),
                    external_reference = table.Column<string>(type: "varchar(120)", maxLength: 120, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    distribution_run_id = table.Column<int>(type: "int", nullable: true),
                    distribution_owner_id = table.Column<int>(type: "int", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "datetime(6)", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_transactions", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_transactions_cost_categories_cost_category_id",
                        column: x => x.cost_category_id,
                        principalTable: "cost_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_customers_customer_id",
                        column: x => x.customer_id,
                        principalTable: "customers",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_financial_distribution_runs_distribut~",
                        column: x => x.distribution_run_id,
                        principalTable: "financial_distribution_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_financial_pockets_pocket_id",
                        column: x => x.pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_financial_transactions_payment_records_payment_record_id",
                        column: x => x.payment_record_id,
                        principalTable: "payment_records",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_payroll_payouts_payroll_payout_id",
                        column: x => x.payroll_payout_id,
                        principalTable: "payroll_payouts",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_profit_distribution_owners_distributi~",
                        column: x => x.distribution_owner_id,
                        principalTable: "profit_distribution_owners",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_service_tickets_service_ticket_id",
                        column: x => x.service_ticket_id,
                        principalTable: "service_tickets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_tax_rates_tax_rate_id",
                        column: x => x.tax_rate_id,
                        principalTable: "tax_rates",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_users_created_by_user_id",
                        column: x => x.created_by_user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_users_reconciled_by_user_id",
                        column: x => x.reconciled_by_user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_users_voided_by_user_id",
                        column: x => x.voided_by_user_id,
                        principalTable: "users",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_workspace_assets_asset_id",
                        column: x => x.asset_id,
                        principalTable: "workspace_assets",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transactions_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "financial_distribution_run_lines",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    distribution_run_id = table.Column<int>(type: "int", nullable: false),
                    line_kind = table.Column<string>(type: "varchar(30)", maxLength: 30, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    source_rule_id = table.Column<int>(type: "int", nullable: true),
                    owner_id = table.Column<int>(type: "int", nullable: true),
                    label = table.Column<string>(type: "varchar(160)", maxLength: 160, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    computed_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    rounding_adjustment = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    final_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    is_overridden = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    is_skipped = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    source_pocket_id = table.Column<int>(type: "int", nullable: true),
                    target_pocket_id = table.Column<int>(type: "int", nullable: true),
                    cost_category_id = table.Column<int>(type: "int", nullable: true),
                    generated_transaction_id = table.Column<int>(type: "int", nullable: true),
                    transfer_group_key = table.Column<string>(type: "varchar(64)", maxLength: 64, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    sort_order = table.Column<int>(type: "int", nullable: false, defaultValue: 0),
                    notes = table.Column<string>(type: "varchar(500)", maxLength: 500, nullable: true)
                        .Annotation("MySql:CharSet", "utf8mb4")
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_distribution_run_lines", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_distribution_run_lines_cost_categories_cost_catego~",
                        column: x => x.cost_category_id,
                        principalTable: "cost_categories",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_distribution_run_lines_financial_distribution_runs~",
                        column: x => x.distribution_run_id,
                        principalTable: "financial_distribution_runs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_financial_distribution_run_lines_financial_pockets_source_po~",
                        column: x => x.source_pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_distribution_run_lines_financial_pockets_target_po~",
                        column: x => x.target_pocket_id,
                        principalTable: "financial_pockets",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_distribution_run_lines_financial_transactions_gene~",
                        column: x => x.generated_transaction_id,
                        principalTable: "financial_transactions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_distribution_run_lines_profit_distribution_owners_~",
                        column: x => x.owner_id,
                        principalTable: "profit_distribution_owners",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_distribution_run_lines_profit_distribution_rules_s~",
                        column: x => x.source_rule_id,
                        principalTable: "profit_distribution_rules",
                        principalColumn: "id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_distribution_run_lines_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateTable(
                name: "financial_transaction_items",
                columns: table => new
                {
                    id = table.Column<int>(type: "int", nullable: false)
                        .Annotation("MySql:ValueGenerationStrategy", MySqlValueGenerationStrategy.IdentityColumn),
                    workspace_id = table.Column<int>(type: "int", nullable: false),
                    financial_transaction_id = table.Column<int>(type: "int", nullable: false),
                    inventory_item_id = table.Column<int>(type: "int", nullable: true),
                    inventory_movement_id = table.Column<int>(type: "int", nullable: true),
                    description = table.Column<string>(type: "varchar(250)", maxLength: 250, nullable: false)
                        .Annotation("MySql:CharSet", "utf8mb4"),
                    quantity = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    unit_price = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    line_total = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false),
                    cost_price_snapshot = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: true),
                    is_tax_exempt = table.Column<bool>(type: "tinyint(1)", nullable: false, defaultValue: false),
                    tax_amount = table.Column<decimal>(type: "decimal(18,2)", precision: 18, scale: 2, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_financial_transaction_items", x => x.id);
                    table.ForeignKey(
                        name: "FK_financial_transaction_items_financial_transactions_financial~",
                        column: x => x.financial_transaction_id,
                        principalTable: "financial_transactions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_financial_transaction_items_inventory_items_inventory_item_id",
                        column: x => x.inventory_item_id,
                        principalTable: "inventory_items",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transaction_items_inventory_movements_inventory_mo~",
                        column: x => x.inventory_movement_id,
                        principalTable: "inventory_movements",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.SetNull);
                    table.ForeignKey(
                        name: "FK_financial_transaction_items_workspaces_workspace_id",
                        column: x => x.workspace_id,
                        principalTable: "workspaces",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                })
                .Annotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.CreateIndex(
                name: "IX_workspace_payment_gateways_settlement_pocket_id",
                table: "workspace_payment_gateways",
                column: "settlement_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_service_tickets_tax_rate_id",
                table: "service_tickets",
                column: "tax_rate_id");

            migrationBuilder.CreateIndex(
                name: "IX_payment_records_financial_pocket_id",
                table: "payment_records",
                column: "financial_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_inventory_movements_financial_transaction_id",
                table: "inventory_movements",
                column: "financial_transaction_id");

            migrationBuilder.CreateIndex(
                name: "IX_cost_categories_workspace_id_code",
                table: "cost_categories",
                columns: new[] { "workspace_id", "code" });

            migrationBuilder.CreateIndex(
                name: "IX_cost_categories_workspace_id_is_active_sort_order",
                table: "cost_categories",
                columns: new[] { "workspace_id", "is_active", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "IX_cost_categories_workspace_id_name",
                table: "cost_categories",
                columns: new[] { "workspace_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_run_lines_cost_category_id",
                table: "financial_distribution_run_lines",
                column: "cost_category_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_run_lines_distribution_run_id",
                table: "financial_distribution_run_lines",
                column: "distribution_run_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_run_lines_generated_transaction_id",
                table: "financial_distribution_run_lines",
                column: "generated_transaction_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_run_lines_owner_id",
                table: "financial_distribution_run_lines",
                column: "owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_run_lines_source_pocket_id",
                table: "financial_distribution_run_lines",
                column: "source_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_run_lines_source_rule_id",
                table: "financial_distribution_run_lines",
                column: "source_rule_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_run_lines_target_pocket_id",
                table: "financial_distribution_run_lines",
                column: "target_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_run_lines_workspace_id_distribution_r~",
                table: "financial_distribution_run_lines",
                columns: new[] { "workspace_id", "distribution_run_id", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_runs_executed_by_user_id",
                table: "financial_distribution_runs",
                column: "executed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_runs_remainder_target_pocket_id",
                table: "financial_distribution_runs",
                column: "remainder_target_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_runs_voided_by_user_id",
                table: "financial_distribution_runs",
                column: "voided_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_distribution_runs_workspace_id_year_month_status",
                table: "financial_distribution_runs",
                columns: new[] { "workspace_id", "year", "month", "status" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_month_closures_closed_by_user_id",
                table: "financial_month_closures",
                column: "closed_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_month_closures_reopened_by_user_id",
                table: "financial_month_closures",
                column: "reopened_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_month_closures_workspace_id_year_month",
                table: "financial_month_closures",
                columns: new[] { "workspace_id", "year", "month" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_financial_pockets_default_settlement_pocket_id",
                table: "financial_pockets",
                column: "default_settlement_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_pockets_workspace_id_account_group",
                table: "financial_pockets",
                columns: new[] { "workspace_id", "account_group" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_pockets_workspace_id_is_active_sort_order",
                table: "financial_pockets",
                columns: new[] { "workspace_id", "is_active", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_pockets_workspace_id_name",
                table: "financial_pockets",
                columns: new[] { "workspace_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_financial_transaction_items_financial_transaction_id",
                table: "financial_transaction_items",
                column: "financial_transaction_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transaction_items_inventory_item_id",
                table: "financial_transaction_items",
                column: "inventory_item_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transaction_items_inventory_movement_id",
                table: "financial_transaction_items",
                column: "inventory_movement_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transaction_items_workspace_id_financial_transacti~",
                table: "financial_transaction_items",
                columns: new[] { "workspace_id", "financial_transaction_id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transaction_items_workspace_id_inventory_item_id",
                table: "financial_transaction_items",
                columns: new[] { "workspace_id", "inventory_item_id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_asset_id",
                table: "financial_transactions",
                column: "asset_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_cost_category_id",
                table: "financial_transactions",
                column: "cost_category_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_created_by_user_id",
                table: "financial_transactions",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_customer_id",
                table: "financial_transactions",
                column: "customer_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_distribution_owner_id",
                table: "financial_transactions",
                column: "distribution_owner_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_distribution_run_id",
                table: "financial_transactions",
                column: "distribution_run_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_payment_record_id",
                table: "financial_transactions",
                column: "payment_record_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_payroll_payout_id",
                table: "financial_transactions",
                column: "payroll_payout_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_pocket_id",
                table: "financial_transactions",
                column: "pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_reconciled_by_user_id",
                table: "financial_transactions",
                column: "reconciled_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_service_ticket_id",
                table: "financial_transactions",
                column: "service_ticket_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_tax_rate_id",
                table: "financial_transactions",
                column: "tax_rate_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_voided_by_user_id",
                table: "financial_transactions",
                column: "voided_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_workspace_id_distribution_run_id",
                table: "financial_transactions",
                columns: new[] { "workspace_id", "distribution_run_id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_workspace_id_is_reconciled_transactio~",
                table: "financial_transactions",
                columns: new[] { "workspace_id", "is_reconciled", "transaction_date" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_workspace_id_payment_record_id",
                table: "financial_transactions",
                columns: new[] { "workspace_id", "payment_record_id" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_workspace_id_pocket_id_is_voided_tran~",
                table: "financial_transactions",
                columns: new[] { "workspace_id", "pocket_id", "is_voided", "transaction_date" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_workspace_id_transaction_date_is_void~",
                table: "financial_transactions",
                columns: new[] { "workspace_id", "transaction_date", "is_voided" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_workspace_id_transaction_number",
                table: "financial_transactions",
                columns: new[] { "workspace_id", "transaction_number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_workspace_id_transfer_group_key",
                table: "financial_transactions",
                columns: new[] { "workspace_id", "transfer_group_key" });

            migrationBuilder.CreateIndex(
                name: "IX_financial_transactions_workspace_id_type_transaction_date",
                table: "financial_transactions",
                columns: new[] { "workspace_id", "type", "transaction_date" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_payouts_created_by_user_id",
                table: "payroll_payouts",
                column: "created_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_payouts_pocket_id",
                table: "payroll_payouts",
                column: "pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_payouts_voided_by_user_id",
                table: "payroll_payouts",
                column: "voided_by_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_payroll_payouts_workspace_id_paid_at_is_voided",
                table: "payroll_payouts",
                columns: new[] { "workspace_id", "paid_at", "is_voided" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_payouts_workspace_id_workspace_user_id_period_start_~",
                table: "payroll_payouts",
                columns: new[] { "workspace_id", "workspace_user_id", "period_start", "period_end", "is_voided" });

            migrationBuilder.CreateIndex(
                name: "IX_payroll_payouts_workspace_user_id",
                table: "payroll_payouts",
                column: "workspace_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_configs_default_source_pocket_id",
                table: "profit_distribution_configs",
                column: "default_source_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_configs_remainder_target_pocket_id",
                table: "profit_distribution_configs",
                column: "remainder_target_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_configs_workspace_id",
                table: "profit_distribution_configs",
                column: "workspace_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_owners_default_source_pocket_id",
                table: "profit_distribution_owners",
                column: "default_source_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_owners_workspace_id_is_active_sort_order",
                table: "profit_distribution_owners",
                columns: new[] { "workspace_id", "is_active", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_owners_workspace_user_id",
                table: "profit_distribution_owners",
                column: "workspace_user_id");

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_rules_cost_category_id",
                table: "profit_distribution_rules",
                column: "cost_category_id");

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_rules_default_source_pocket_id",
                table: "profit_distribution_rules",
                column: "default_source_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_rules_target_pocket_id",
                table: "profit_distribution_rules",
                column: "target_pocket_id");

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_rules_workspace_id_is_active_sort_order",
                table: "profit_distribution_rules",
                columns: new[] { "workspace_id", "is_active", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "IX_profit_distribution_rules_workspace_id_name",
                table: "profit_distribution_rules",
                columns: new[] { "workspace_id", "name" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_tax_rates_workspace_id_is_active_sort_order",
                table: "tax_rates",
                columns: new[] { "workspace_id", "is_active", "sort_order" });

            migrationBuilder.CreateIndex(
                name: "IX_tax_rates_workspace_id_name",
                table: "tax_rates",
                columns: new[] { "workspace_id", "name" },
                unique: true);

            migrationBuilder.AddForeignKey(
                name: "FK_inventory_movements_financial_transactions_financial_transac~",
                table: "inventory_movements",
                column: "financial_transaction_id",
                principalTable: "financial_transactions",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_payment_records_financial_pockets_financial_pocket_id",
                table: "payment_records",
                column: "financial_pocket_id",
                principalTable: "financial_pockets",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_service_tickets_tax_rates_tax_rate_id",
                table: "service_tickets",
                column: "tax_rate_id",
                principalTable: "tax_rates",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);

            migrationBuilder.AddForeignKey(
                name: "FK_workspace_payment_gateways_financial_pockets_settlement_pock~",
                table: "workspace_payment_gateways",
                column: "settlement_pocket_id",
                principalTable: "financial_pockets",
                principalColumn: "id",
                onDelete: ReferentialAction.SetNull);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_inventory_movements_financial_transactions_financial_transac~",
                table: "inventory_movements");

            migrationBuilder.DropForeignKey(
                name: "FK_payment_records_financial_pockets_financial_pocket_id",
                table: "payment_records");

            migrationBuilder.DropForeignKey(
                name: "FK_service_tickets_tax_rates_tax_rate_id",
                table: "service_tickets");

            migrationBuilder.DropForeignKey(
                name: "FK_workspace_payment_gateways_financial_pockets_settlement_pock~",
                table: "workspace_payment_gateways");

            migrationBuilder.DropTable(
                name: "financial_distribution_run_lines");

            migrationBuilder.DropTable(
                name: "financial_month_closures");

            migrationBuilder.DropTable(
                name: "financial_transaction_items");

            migrationBuilder.DropTable(
                name: "profit_distribution_configs");

            migrationBuilder.DropTable(
                name: "profit_distribution_rules");

            migrationBuilder.DropTable(
                name: "financial_transactions");

            migrationBuilder.DropTable(
                name: "cost_categories");

            migrationBuilder.DropTable(
                name: "financial_distribution_runs");

            migrationBuilder.DropTable(
                name: "payroll_payouts");

            migrationBuilder.DropTable(
                name: "profit_distribution_owners");

            migrationBuilder.DropTable(
                name: "tax_rates");

            migrationBuilder.DropTable(
                name: "financial_pockets");

            migrationBuilder.DropIndex(
                name: "IX_workspace_payment_gateways_settlement_pocket_id",
                table: "workspace_payment_gateways");

            migrationBuilder.DropIndex(
                name: "IX_service_tickets_tax_rate_id",
                table: "service_tickets");

            migrationBuilder.DropIndex(
                name: "IX_payment_records_financial_pocket_id",
                table: "payment_records");

            migrationBuilder.DropIndex(
                name: "IX_inventory_movements_financial_transaction_id",
                table: "inventory_movements");

            migrationBuilder.DropColumn(
                name: "country_code",
                table: "workspaces");

            migrationBuilder.DropColumn(
                name: "settlement_pocket_id",
                table: "workspace_payment_gateways");

            migrationBuilder.DropColumn(
                name: "is_tax_exempt",
                table: "ticket_inventory_usages");

            migrationBuilder.DropColumn(
                name: "tax_amount",
                table: "service_tickets");

            migrationBuilder.DropColumn(
                name: "tax_calculation_mode",
                table: "service_tickets");

            migrationBuilder.DropColumn(
                name: "tax_rate_id",
                table: "service_tickets");

            migrationBuilder.DropColumn(
                name: "tax_rate_name_snapshot",
                table: "service_tickets");

            migrationBuilder.DropColumn(
                name: "tax_rate_percent",
                table: "service_tickets");

            migrationBuilder.DropColumn(
                name: "is_tax_exempt",
                table: "service_ticket_work_items");

            migrationBuilder.DropColumn(
                name: "financial_pocket_id",
                table: "payment_records");

            migrationBuilder.DropColumn(
                name: "financial_transaction_id",
                table: "inventory_movements");

            migrationBuilder.AlterColumn<string>(
                name: "dispatch_notes",
                table: "service_tickets",
                type: "varchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "WarrantyTerms",
                table: "service_tickets",
                type: "varchar(1000)",
                maxLength: 1000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "RepairNotes",
                table: "service_tickets",
                type: "varchar(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "InitialDiagnosis",
                table: "service_tickets",
                type: "varchar(2000)",
                maxLength: 2000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");

            migrationBuilder.AlterColumn<string>(
                name: "Diagnosis",
                table: "service_tickets",
                type: "varchar(4000)",
                maxLength: 4000,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true)
                .Annotation("MySql:CharSet", "utf8mb4")
                .OldAnnotation("MySql:CharSet", "utf8mb4");
        }
    }
}
