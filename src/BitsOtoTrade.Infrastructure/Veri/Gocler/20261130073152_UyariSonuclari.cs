using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class UyariSonuclari : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "sonuc_getiri",
                table: "uyarilar",
                type: "numeric(12,6)",
                precision: 12,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "sonuc_r",
                table: "uyarilar",
                type: "numeric(12,4)",
                precision: 12,
                scale: 4,
                nullable: true);

            migrationBuilder.AddColumn<short>(
                name: "sonuc_tur",
                table: "uyarilar",
                type: "smallint",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "sonuc_zamani",
                table: "uyarilar",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ix_uyarilar_acik",
                table: "uyarilar",
                column: "sonuc_tur",
                filter: "sonuc_tur IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ix_uyarilar_acik",
                table: "uyarilar");

            migrationBuilder.DropColumn(
                name: "sonuc_getiri",
                table: "uyarilar");

            migrationBuilder.DropColumn(
                name: "sonuc_r",
                table: "uyarilar");

            migrationBuilder.DropColumn(
                name: "sonuc_tur",
                table: "uyarilar");

            migrationBuilder.DropColumn(
                name: "sonuc_zamani",
                table: "uyarilar");
        }
    }
}
