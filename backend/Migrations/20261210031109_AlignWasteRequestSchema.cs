using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AlignWasteRequestSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // PostgreSQL может отбросить пробелы в конце строки при сужении varchar.
            migrationBuilder.Sql("""
                LOCK TABLE waste_requests IN ACCESS EXCLUSIVE MODE;

                DO $check$
                BEGIN
                    IF EXISTS (SELECT 1 FROM waste_requests WHERE char_length(number) > 32) THEN
                        RAISE EXCEPTION 'Есть номера заявок длиннее 32 символов. Исправьте их перед миграцией.';
                    END IF;
                END;
                $check$;
                """);

            // Пересоздаём проверку после смены типа, чтобы PostgreSQL разобрал её как в schema.sql.
            migrationBuilder.DropCheckConstraint(
                name: "waste_requests_status_check",
                table: "waste_requests");

            migrationBuilder.RenameIndex(
                name: "IX_waste_requests_waste_type_id",
                table: "waste_requests",
                newName: "waste_requests_waste_type_id_idx");

            migrationBuilder.RenameIndex(
                name: "IX_waste_requests_created_by_user_id",
                table: "waste_requests",
                newName: "waste_requests_created_by_user_id_idx");

            migrationBuilder.AlterColumn<string>(
                name: "title",
                table: "waste_requests",
                type: "character varying(80)",
                maxLength: 80,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "waste_requests",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "New",
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "number",
                table: "waste_requests",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "waste_requests",
                type: "character varying(500)",
                maxLength: 500,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AddCheckConstraint(
                name: "waste_requests_status_check",
                table: "waste_requests",
                sql: "status IN ('New', 'InProgress', 'Closed', 'Cancelled')");

            migrationBuilder.CreateIndex(
                name: "waste_requests_status_created_at_idx",
                table: "waste_requests",
                columns: new[] { "status", "created_at" },
                descending: new[] { false, true });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "waste_requests_status_check",
                table: "waste_requests");

            migrationBuilder.DropIndex(
                name: "waste_requests_status_created_at_idx",
                table: "waste_requests");

            migrationBuilder.RenameIndex(
                name: "waste_requests_waste_type_id_idx",
                table: "waste_requests",
                newName: "IX_waste_requests_waste_type_id");

            migrationBuilder.RenameIndex(
                name: "waste_requests_created_by_user_id_idx",
                table: "waste_requests",
                newName: "IX_waste_requests_created_by_user_id");

            migrationBuilder.AlterColumn<string>(
                name: "title",
                table: "waste_requests",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(80)",
                oldMaxLength: 80);

            migrationBuilder.AlterColumn<string>(
                name: "status",
                table: "waste_requests",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(16)",
                oldMaxLength: 16,
                oldDefaultValue: "New");

            migrationBuilder.AlterColumn<string>(
                name: "number",
                table: "waste_requests",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<string>(
                name: "description",
                table: "waste_requests",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(500)",
                oldMaxLength: 500);

            migrationBuilder.AddCheckConstraint(
                name: "waste_requests_status_check",
                table: "waste_requests",
                sql: "status IN ('New', 'InProgress', 'Closed', 'Cancelled')");
        }
    }
}
