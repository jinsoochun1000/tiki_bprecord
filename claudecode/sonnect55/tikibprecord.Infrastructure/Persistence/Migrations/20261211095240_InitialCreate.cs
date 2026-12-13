using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace tikibprecord.Infrastructure.Persistence.Migrations;

/// <inheritdoc />
public partial class _20261211095240_InitialCreate : Migration
{
    /// <inheritdoc />
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.CreateTable(
            name: "TB_APP_SETTING",
            columns: table => new
            {
                SETTING_KEY = table.Column<string>(type: "TEXT", nullable: false),
                SETTING_VALUE = table.Column<string>(type: "TEXT", nullable: true)
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TB_APP_SETTING", x => x.SETTING_KEY);
            });

        migrationBuilder.CreateTable(
            name: "TB_BP_RECORD",
            columns: table => new
            {
                ID = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                MEASURED_AT = table.Column<string>(type: "TEXT", nullable: false),
                SYSTOLIC = table.Column<int>(type: "INTEGER", nullable: false),
                DIASTOLIC = table.Column<int>(type: "INTEGER", nullable: false),
                PULSE = table.Column<int>(type: "INTEGER", nullable: true),
                ARM = table.Column<string>(type: "TEXT", nullable: true),
                TIME_TAG = table.Column<string>(type: "TEXT", nullable: true),
                MEMO = table.Column<string>(type: "TEXT", nullable: true),
                CREATED_AT = table.Column<string>(type: "TEXT", nullable: false, defaultValueSql: "strftime('%Y-%m-%d %H:%M:%S','now','localtime')"),
                UPDATED_AT = table.Column<string>(type: "TEXT", nullable: false, defaultValueSql: "strftime('%Y-%m-%d %H:%M:%S','now','localtime')")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TB_BP_RECORD", x => x.ID);
                table.CheckConstraint("CK_TB_BP_RECORD_ARM", "ARM IN ('L','R')");
                table.CheckConstraint("CK_TB_BP_RECORD_DIASTOLIC", "DIASTOLIC BETWEEN 30 AND 160");
                table.CheckConstraint("CK_TB_BP_RECORD_MEASURED_AT", "length(MEASURED_AT) = 19 AND datetime(MEASURED_AT) = MEASURED_AT");
                table.CheckConstraint("CK_TB_BP_RECORD_PULSE", "PULSE BETWEEN 30 AND 220");
                table.CheckConstraint("CK_TB_BP_RECORD_SYS_GT_DIA", "SYSTOLIC > DIASTOLIC");
                table.CheckConstraint("CK_TB_BP_RECORD_SYSTOLIC", "SYSTOLIC BETWEEN 50 AND 260");
            });

        migrationBuilder.CreateTable(
            name: "TB_GLUCOSE_RECORD",
            columns: table => new
            {
                ID = table.Column<long>(type: "INTEGER", nullable: false)
                    .Annotation("Sqlite:Autoincrement", true),
                MEASURED_AT = table.Column<string>(type: "TEXT", nullable: false),
                GLUCOSE = table.Column<int>(type: "INTEGER", nullable: false),
                TIMING = table.Column<string>(type: "TEXT", nullable: false),
                MEMO = table.Column<string>(type: "TEXT", nullable: true),
                CREATED_AT = table.Column<string>(type: "TEXT", nullable: false, defaultValueSql: "strftime('%Y-%m-%d %H:%M:%S','now','localtime')"),
                UPDATED_AT = table.Column<string>(type: "TEXT", nullable: false, defaultValueSql: "strftime('%Y-%m-%d %H:%M:%S','now','localtime')")
            },
            constraints: table =>
            {
                table.PrimaryKey("PK_TB_GLUCOSE_RECORD", x => x.ID);
                table.CheckConstraint("CK_TB_GLUCOSE_RECORD_GLUCOSE", "GLUCOSE BETWEEN 20 AND 600");
                table.CheckConstraint("CK_TB_GLUCOSE_RECORD_MEASURED_AT", "length(MEASURED_AT) = 19 AND datetime(MEASURED_AT) = MEASURED_AT");
                table.CheckConstraint("CK_TB_GLUCOSE_RECORD_TIMING", "TIMING IN ('FASTING','BEFORE_MEAL','AFTER_MEAL_2H','BEDTIME','RANDOM')");
            });

        migrationBuilder.InsertData(
            table: "TB_APP_SETTING",
            columns: new[] { "SETTING_KEY", "SETTING_VALUE" },
            values: new object[,]
            {
                { "ALERT_TIMES", null },
                { "BACKUP_REMIND_COUNT", "50" },
                { "BACKUP_REMIND_DAYS", "14" },
                { "DEFAULT_ARM", null },
                { "FONT_SCALE", "NORMAL" },
                { "SCREEN_SECURE", "N" }
            });

        migrationBuilder.CreateIndex(
            name: "IX_TB_BP_RECORD_MEASURED_AT",
            table: "TB_BP_RECORD",
            column: "MEASURED_AT",
            descending: new bool[0]);

        migrationBuilder.CreateIndex(
            name: "IX_TB_GLUCOSE_RECORD_MEASURED_AT",
            table: "TB_GLUCOSE_RECORD",
            column: "MEASURED_AT",
            descending: new bool[0]);
    }

    /// <inheritdoc />
    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.DropTable(
            name: "TB_APP_SETTING");

        migrationBuilder.DropTable(
            name: "TB_BP_RECORD");

        migrationBuilder.DropTable(
            name: "TB_GLUCOSE_RECORD");
    }
}
