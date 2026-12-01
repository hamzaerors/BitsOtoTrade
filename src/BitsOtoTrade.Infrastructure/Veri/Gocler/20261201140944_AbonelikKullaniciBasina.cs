using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class AbonelikKullaniciBasina : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_tarayici_abonelikleri_adres",
                table: "tarayici_abonelikleri");

            migrationBuilder.DropIndex(
                name: "ix_tarayici_abonelikleri_kullanici_id",
                table: "tarayici_abonelikleri");

            migrationBuilder.CreateIndex(
                name: "ix_tarayici_abonelikleri_kullanici_id_adres",
                table: "tarayici_abonelikleri",
                columns: new[] { "kullanici_id", "adres" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_tarayici_abonelikleri_kullanici_id_adres",
                table: "tarayici_abonelikleri");

            migrationBuilder.CreateIndex(
                name: "ix_tarayici_abonelikleri_adres",
                table: "tarayici_abonelikleri",
                column: "adres",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_tarayici_abonelikleri_kullanici_id",
                table: "tarayici_abonelikleri",
                column: "kullanici_id");
        }
    }
}
