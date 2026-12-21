using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Despensa.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AgregarGananciaPorcentajeProducto : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "GananciaPorcentaje",
                table: "Productos",
                type: "decimal(18,2)",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "GananciaPorcentaje",
                table: "Productos");
        }
    }
}
