using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace MaiqueBarber.Api.Data.Migrations
{
    /// <inheritdoc />
    public partial class PreservarDadosDaReserva : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Descricao",
                table: "servicos",
                type: "character varying(240)",
                maxLength: 240,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "DuracaoMinutosReservada",
                table: "agendamentos",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "PrecoReservado",
                table: "agendamentos",
                type: "numeric(10,2)",
                precision: 10,
                scale: 2,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "ServicoNomeReservado",
                table: "agendamentos",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            // Antes deste recurso o app não editava o catálogo. A duração vem da reserva.
            migrationBuilder.Sql("""
                UPDATE agendamentos AS a
                SET "ServicoNomeReservado" = s."Nome",
                    "PrecoReservado" = s."Preco",
                    "DuracaoMinutosReservada" =
                        ROUND(EXTRACT(EPOCH FROM (a."FimUtc" - a."InicioUtc")) / 60)::integer
                FROM servicos AS s
                WHERE s."Id" = a."ServicoId";

                ALTER TABLE agendamentos
                    ALTER COLUMN "ServicoNomeReservado" SET NOT NULL,
                    ALTER COLUMN "PrecoReservado" SET NOT NULL,
                    ALTER COLUMN "DuracaoMinutosReservada" SET NOT NULL;

                UPDATE servicos AS s
                SET "Descricao" = d.descricao
                FROM (VALUES
                    ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa1'::uuid, 'Corte social ou degradê com acabamento preciso na máquina e tesoura.'),
                    ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa2'::uuid, 'Degradê clean e sofisticado, raspado na navalha com técnica de excelência.'),
                    ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa3'::uuid, 'Estilo personalizado totalmente feito na tesoura para um caimento natural.'),
                    ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa4'::uuid, 'O trato completo: Cabelo + Barba alinhada com acabamento em navalha.'),
                    ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa5'::uuid, 'Iluminação dos fios para destacar o corte e trazer um visual moderno.'),
                    ('aaaaaaaa-aaaa-aaaa-aaaa-aaaaaaaaaaa6'::uuid, 'Mudança radical com descoloração segura para um platinado impecável.')
                ) AS d(id, descricao)
                WHERE s."Id" = d.id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Descricao",
                table: "servicos");

            migrationBuilder.DropColumn(
                name: "DuracaoMinutosReservada",
                table: "agendamentos");

            migrationBuilder.DropColumn(
                name: "PrecoReservado",
                table: "agendamentos");

            migrationBuilder.DropColumn(
                name: "ServicoNomeReservado",
                table: "agendamentos");
        }
    }
}
