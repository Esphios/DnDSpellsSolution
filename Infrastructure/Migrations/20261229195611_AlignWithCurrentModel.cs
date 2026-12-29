using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AlignWithCurrentModel : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "SpellId",
                table: "Damages",
                type: "nvarchar(50)",
                nullable: true);

            // Keep existing links while the foreign key moves from Spells to Damages.
            migrationBuilder.Sql("UPDATE d SET d.SpellId = s.Id FROM Damages d INNER JOIN Spells s ON s.DamageId = d.Id");

            migrationBuilder.DropForeignKey(
                name: "FK_Spells_Damages_DamageId",
                table: "Spells");

            migrationBuilder.DropIndex(
                name: "IX_Spells_DamageId",
                table: "Spells");

            migrationBuilder.DropColumn(
                name: "DamageId",
                table: "Spells");

            migrationBuilder.CreateIndex(
                name: "IX_Damages_SpellId",
                table: "Damages",
                column: "SpellId");

            migrationBuilder.AddForeignKey(
                name: "FK_Damages_Spells_SpellId",
                table: "Damages",
                column: "SpellId",
                principalTable: "Spells",
                principalColumn: "Id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DamageId",
                table: "Spells",
                type: "nvarchar(50)",
                nullable: true);

            // A spell holds a single damage entry in the previous schema.
            migrationBuilder.Sql("UPDATE s SET s.DamageId = (SELECT MIN(d.Id) FROM Damages d WHERE d.SpellId = s.Id) FROM Spells s");

            migrationBuilder.DropForeignKey(
                name: "FK_Damages_Spells_SpellId",
                table: "Damages");

            migrationBuilder.DropIndex(
                name: "IX_Damages_SpellId",
                table: "Damages");

            migrationBuilder.DropColumn(
                name: "SpellId",
                table: "Damages");

            migrationBuilder.CreateIndex(
                name: "IX_Spells_DamageId",
                table: "Spells",
                column: "DamageId");

            migrationBuilder.AddForeignKey(
                name: "FK_Spells_Damages_DamageId",
                table: "Spells",
                column: "DamageId",
                principalTable: "Damages",
                principalColumn: "Id");
        }
    }
}
