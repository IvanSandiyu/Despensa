using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Despensa.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AgregarUnidadesPorCajaYCompraPorCaja : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "UnidadesPorCaja",
                table: "Productos",
                type: "int",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "EsCaja",
                table: "CompraLineas",
                type: "bit",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<int>(
                name: "UnidadesPorCaja",
                table: "CompraLineas",
                type: "int",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "UnidadesPorCaja",
                table: "Productos");

            migrationBuilder.DropColumn(
                name: "EsCaja",
                table: "CompraLineas");

            migrationBuilder.DropColumn(
                name: "UnidadesPorCaja",
                table: "CompraLineas");
        }
    }
}
