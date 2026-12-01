using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class GunlukSonuclar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<decimal>(
                name: "sinir",
                table: "risk_olaylari",
                type: "numeric(20,6)",
                precision: 20,
                scale: 6,
                nullable: true);

            migrationBuilder.AddColumn<decimal>(
                name: "tutar",
                table: "risk_olaylari",
                type: "numeric(20,6)",
                precision: 20,
                scale: 6,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "gunluk_sonuclar",
                columns: table => new
                {
                    hesap_id = table.Column<Guid>(type: "uuid", nullable: false),
                    gun = table.Column<DateOnly>(type: "date", nullable: false),
                    oturum_id = table.Column<long>(type: "bigint", nullable: false),
                    gun_basi = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    son = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    en_yuksek = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    en_dusuk = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false),
                    zirve = table.Column<decimal>(type: "numeric(20,6)", precision: 20, scale: 6, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_gunluk_sonuclar", x => new { x.hesap_id, x.gun });
                    table.ForeignKey(
                        name: "fk_gunluk_sonuclar_demo_oturumlari_oturum_id",
                        column: x => x.oturum_id,
                        principalTable: "demo_oturumlari",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "fk_gunluk_sonuclar_hesaplar_hesap_id",
                        column: x => x.hesap_id,
                        principalTable: "hesaplar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_gunluk_sonuclar_hesap_id_oturum_id_gun",
                table: "gunluk_sonuclar",
                columns: new[] { "hesap_id", "oturum_id", "gun" });

            migrationBuilder.CreateIndex(
                name: "ix_gunluk_sonuclar_oturum_id",
                table: "gunluk_sonuclar",
                column: "oturum_id");

            // Hesaba ait: hesap kapsamı (RLS, sahip dahil zorunlu).
            migrationBuilder.Sql("""
                ALTER TABLE gunluk_sonuclar ENABLE ROW LEVEL SECURITY;
                ALTER TABLE gunluk_sonuclar FORCE ROW LEVEL SECURITY;
                CREATE POLICY hesap_kapsami ON gunluk_sonuclar USING (hesap_id = ANY (hesap_kapsami())) WITH CHECK (hesap_id = ANY (hesap_kapsami()));
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT SELECT, INSERT, UPDATE ON gunluk_sonuclar TO bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "gunluk_sonuclar");

            migrationBuilder.DropColumn(
                name: "sinir",
                table: "risk_olaylari");

            migrationBuilder.DropColumn(
                name: "tutar",
                table: "risk_olaylari");
        }
    }
}
