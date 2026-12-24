using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

#pragma warning disable CA1814 // Prefer jagged arrays over multidimensional

namespace backend.Migrations
{
    /// <inheritdoc />
    public partial class AddRoleAndStatusLookups : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // При сужении varchar PostgreSQL может молча отбросить пробелы в конце строки.
            migrationBuilder.Sql("""
                LOCK TABLE waste_requests, users, laboratories, waste_types IN ACCESS EXCLUSIVE MODE;
                DO $check$
                BEGIN
                    IF EXISTS (SELECT 1 FROM laboratories WHERE char_length(name) > 200)
                       OR EXISTS (SELECT 1 FROM waste_types WHERE char_length(name) > 200) THEN
                        RAISE EXCEPTION 'Название лаборатории или типа отхода длиннее 200 символов.';
                    END IF;
                    IF EXISTS (SELECT 1 FROM users
                               WHERE char_length(login) > 100 OR char_length(full_name) > 200
                                  OR char_length(role) > 32 OR char_length(password_hash) > 512) THEN
                        RAISE EXCEPTION 'Превышена длина поля users: login (100), full_name (200), role (32) или password_hash (512).';
                    END IF;
                END;
                $check$;
                """);

            migrationBuilder.DropCheckConstraint(
                name: "waste_requests_status_check",
                table: "waste_requests");

            migrationBuilder.DropCheckConstraint(
                name: "users_role_check",
                table: "users");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "waste_types",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "role",
                table: "users",
                type: "character varying(32)",
                maxLength: 32,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "password_hash",
                table: "users",
                type: "character varying(512)",
                maxLength: 512,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "text",
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "login",
                table: "users",
                type: "character varying(100)",
                maxLength: 100,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "full_name",
                table: "users",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "laboratories",
                type: "character varying(200)",
                maxLength: 200,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "text");

            migrationBuilder.CreateTable(
                name: "roles",
                columns: table => new
                {
                    code = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("roles_pkey", x => x.code);
                });

            migrationBuilder.CreateTable(
                name: "statuses",
                columns: table => new
                {
                    code = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("statuses_pkey", x => x.code);
                });

            migrationBuilder.InsertData(
                table: "roles",
                columns: new[] { "code", "name" },
                values: new object[,]
                {
                    { "EcoResponsible", "Ответственный за экологию" },
                    { "Engineer", "Инженер" },
                    { "LabHead", "Заведующий лабораторией" }
                });

            migrationBuilder.InsertData(
                table: "statuses",
                columns: new[] { "code", "name" },
                values: new object[,]
                {
                    { "Cancelled", "Отменена" },
                    { "Closed", "Закрыта" },
                    { "InProgress", "В работе" },
                    { "New", "Новая" }
                });

            migrationBuilder.CreateIndex(
                name: "users_role_idx",
                table: "users",
                column: "role");

            migrationBuilder.AddForeignKey(
                name: "users_role_fkey",
                table: "users",
                column: "role",
                principalTable: "roles",
                principalColumn: "code");

            migrationBuilder.AddForeignKey(
                name: "waste_requests_status_fkey",
                table: "waste_requests",
                column: "status",
                principalTable: "statuses",
                principalColumn: "code");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "users_role_fkey",
                table: "users");

            migrationBuilder.DropForeignKey(
                name: "waste_requests_status_fkey",
                table: "waste_requests");

            migrationBuilder.DropTable(
                name: "roles");

            migrationBuilder.DropTable(
                name: "statuses");

            migrationBuilder.DropIndex(
                name: "users_role_idx",
                table: "users");

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "waste_types",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "role",
                table: "users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(32)",
                oldMaxLength: 32);

            migrationBuilder.AlterColumn<string>(
                name: "password_hash",
                table: "users",
                type: "text",
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(512)",
                oldMaxLength: 512,
                oldNullable: true);

            migrationBuilder.AlterColumn<string>(
                name: "login",
                table: "users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(100)",
                oldMaxLength: 100);

            migrationBuilder.AlterColumn<string>(
                name: "full_name",
                table: "users",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AlterColumn<string>(
                name: "name",
                table: "laboratories",
                type: "text",
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(200)",
                oldMaxLength: 200);

            migrationBuilder.AddCheckConstraint(
                name: "waste_requests_status_check",
                table: "waste_requests",
                sql: "status IN ('New', 'InProgress', 'Closed', 'Cancelled')");

            migrationBuilder.AddCheckConstraint(
                name: "users_role_check",
                table: "users",
                sql: "role IN ('LabHead', 'Engineer', 'EcoResponsible')");
        }
    }
}
