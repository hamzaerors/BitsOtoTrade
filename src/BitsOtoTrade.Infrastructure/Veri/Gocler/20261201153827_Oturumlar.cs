using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace BitsOtoTrade.Infrastructure.Veri.Gocler
{
    /// <inheritdoc />
    public partial class Oturumlar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "oturumlar",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kullanici_id = table.Column<Guid>(type: "uuid", nullable: false),
                    istemci = table.Column<string>(type: "character varying(10)", maxLength: 10, nullable: false),
                    olusturma = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    son_yenileme = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    iptal = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("pk_oturumlar", x => x.id);
                    table.ForeignKey(
                        name: "fk_oturumlar_kullanicilar_kullanici_id",
                        column: x => x.kullanici_id,
                        principalTable: "kullanicilar",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_oturumlar_kullanici_id_olusturma",
                table: "oturumlar",
                columns: new[] { "kullanici_id", "olusturma" });

            // Kullanıcıya ait: kullanıcı kapsamı (RLS, sahip dahil zorunlu). Silme yalnız kullanıcının kendi eski oturumları için.
            migrationBuilder.Sql("""
                ALTER TABLE oturumlar ENABLE ROW LEVEL SECURITY;
                ALTER TABLE oturumlar FORCE ROW LEVEL SECURITY;
                CREATE POLICY kullanici_kapsami ON oturumlar USING (kullanici_id = kullanici_kapsami()) WITH CHECK (kullanici_id = kullanici_kapsami());
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM pg_roles WHERE rolname = 'bitsoto_uygulama') THEN
                        GRANT SELECT, INSERT, UPDATE, DELETE ON oturumlar TO bitsoto_uygulama;
                    END IF;
                END $$;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "oturumlar");
        }
    }
}
