using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaiqueBarber.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class AgendasDaEquipe : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "AceitaReservas",
                table: "usuarios",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "ConviteExpiraEm",
                table: "usuarios",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ConviteHash",
                table: "usuarios",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "MembroEquipe",
                table: "usuarios",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "BarbeiroId",
                table: "expedientes",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BarbeiroId",
                table: "bloqueios",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "BarbeiroId",
                table: "agendamentos",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_usuarios_ConviteHash",
                table: "usuarios",
                column: "ConviteHash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_expedientes_BarbeiroId",
                table: "expedientes",
                column: "BarbeiroId");

            migrationBuilder.CreateIndex(
                name: "IX_bloqueios_BarbeiroId",
                table: "bloqueios",
                column: "BarbeiroId");

            migrationBuilder.CreateIndex(
                name: "IX_agendamentos_BarbeiroId",
                table: "agendamentos",
                column: "BarbeiroId");

            migrationBuilder.AddForeignKey(
                name: "FK_agendamentos_usuarios_BarbeiroId",
                table: "agendamentos",
                column: "BarbeiroId",
                principalTable: "usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_bloqueios_usuarios_BarbeiroId",
                table: "bloqueios",
                column: "BarbeiroId",
                principalTable: "usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_expedientes_usuarios_BarbeiroId",
                table: "expedientes",
                column: "BarbeiroId",
                principalTable: "usuarios",
                principalColumn: "Id",
                onDelete: ReferentialAction.Restrict);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Não volte silenciosamente a expor a agenda dos profissionais ao titular.
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM usuarios WHERE "MembroEquipe") THEN
                        RAISE EXCEPTION 'A reversão exige um plano de restauração para os dados da equipe.';
                    END IF;
                END $$;
                """);
            migrationBuilder.DropForeignKey(
                name: "FK_agendamentos_usuarios_BarbeiroId",
                table: "agendamentos");

            migrationBuilder.DropForeignKey(
                name: "FK_bloqueios_usuarios_BarbeiroId",
                table: "bloqueios");

            migrationBuilder.DropForeignKey(
                name: "FK_expedientes_usuarios_BarbeiroId",
                table: "expedientes");

            migrationBuilder.DropIndex(
                name: "IX_usuarios_ConviteHash",
                table: "usuarios");

            migrationBuilder.DropIndex(
                name: "IX_expedientes_BarbeiroId",
                table: "expedientes");

            migrationBuilder.DropIndex(
                name: "IX_bloqueios_BarbeiroId",
                table: "bloqueios");

            migrationBuilder.DropIndex(
                name: "IX_agendamentos_BarbeiroId",
                table: "agendamentos");

            migrationBuilder.DropColumn(
                name: "AceitaReservas",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "ConviteExpiraEm",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "ConviteHash",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "MembroEquipe",
                table: "usuarios");

            migrationBuilder.DropColumn(
                name: "BarbeiroId",
                table: "expedientes");

            migrationBuilder.DropColumn(
                name: "BarbeiroId",
                table: "bloqueios");

            migrationBuilder.DropColumn(
                name: "BarbeiroId",
                table: "agendamentos");
        }
    }
}
