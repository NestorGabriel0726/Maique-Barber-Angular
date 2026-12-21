using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaiqueBarber.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class MinhaConta : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConfirmacaoEmailExpiraEm",
                table: "usuarios",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConfirmacaoEmailHash",
                table: "usuarios",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConfirmacaoEmailSolicitadaEm",
                table: "usuarios",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "EmailPendente",
                table: "usuarios",
                type: "character varying(180)",
                maxLength: 180,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RecuperacaoExpiraEm",
                table: "usuarios",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RecuperacaoHash",
                table: "usuarios",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RecuperacaoSolicitadaEm",
                table: "usuarios",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "VersaoSessao",
                table: "usuarios",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_ConfirmacaoEmailHash",
                table: "usuarios",
                column: "ConfirmacaoEmailHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_RecuperacaoHash",
                table: "usuarios",
                column: "RecuperacaoHash",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM usuarios WHERE "VersaoSessao" <> '00000000-0000-0000-0000-000000000000'::uuid) THEN
                        RAISE EXCEPTION 'A reversão exige preservar a revogação das sessões.';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropIndex(
                name: "IX_usuarios_ConfirmacaoEmailHash",
                table: "usuarios");

            migrationBuilder.DropIndex(
                name: "IX_usuarios_RecuperacaoHash",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "ConfirmacaoEmailExpiraEm",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "ConfirmacaoEmailHash",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "ConfirmacaoEmailSolicitadaEm",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "EmailPendente",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "RecuperacaoExpiraEm",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "RecuperacaoHash",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "RecuperacaoSolicitadaEm",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "VersaoSessao",
                table: "usuarios");
        }
    }
}
