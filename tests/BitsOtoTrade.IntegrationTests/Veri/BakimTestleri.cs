using System.Text.Json;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Gunluk;
using Microsoft.Extensions.Logging;

namespace BitsOtoTrade.IntegrationTests.Veri;

[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class BakimTestleri(VeriTabaniOrtami ortam)
{
    [Fact]
    public void Log_dosyasi_json_satir_gunluk_doner_90_gunden_eskiyi_siler_baska_dosyaya_dokunmaz()
    {
        var klasor = Path.Combine(Path.GetTempPath(), "bitsoto-log-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(klasor);
            File.WriteAllText(Path.Combine(klasor, "bitsoto-worker-20260801.log"), "eski");   // 2026-12-01'e göre 122 gün
            File.WriteAllText(Path.Combine(klasor, "bitsoto-worker-20260903.log"), "sinirda"); // 89 gün: kalır
            File.WriteAllText(Path.Combine(klasor, "bitsoto-api-20260801.log"), "baska servis");
            File.WriteAllText(Path.Combine(klasor, "notlar.txt"), "x");
            var an = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
            using (var s = new DosyaGunlukSaglayici(klasor, "worker", 90, saat: () => an))
            {
                var log = s.CreateLogger("Test");
                log.LogInformation("Uyarı {Sembol} puan {Puan}", "THYAO", 72.4m);
                log.LogDebug("yazılmaz");
                an = an.AddDays(1);
                log.LogError(new InvalidOperationException("patladı"), "Hata");
            }
            Assert.False(File.Exists(Path.Combine(klasor, "bitsoto-worker-20260801.log")));
            Assert.True(File.Exists(Path.Combine(klasor, "bitsoto-worker-20260903.log")));
            Assert.True(File.Exists(Path.Combine(klasor, "bitsoto-api-20260801.log")));
            Assert.True(File.Exists(Path.Combine(klasor, "notlar.txt")));
            var bir = File.ReadAllLines(Path.Combine(klasor, "bitsoto-worker-20261201.log"));
            var satir = JsonDocument.Parse(Assert.Single(bir)).RootElement;
            Assert.Equal("Information", satir.GetProperty("seviye").GetString());
            Assert.StartsWith("Uyarı THYAO puan 72", satir.GetProperty("mesaj").GetString());
            var iki = JsonDocument.Parse(Assert.Single(File.ReadAllLines(Path.Combine(klasor, "bitsoto-worker-20261202.log")))).RootElement;
            Assert.Contains("patladı", iki.GetProperty("hata").GetString());
        }
        finally { Directory.Delete(klasor, true); }
    }

    [VeriTabaniFact]
    public async Task Eski_bes_dakikalik_mumlar_silinir_saatlik_gunluk_ve_yeni_mumlar_kalir()
    {
        var s = new Sembol("K" + Guid.NewGuid().ToString("N")[..4].ToUpperInvariant().Replace('0', 'A'));
        var eski = new DateTimeOffset(2024, 10, 1, 7, 0, 0, TimeSpan.Zero);
        var yeni = new DateTimeOffset(2026, 11, 2, 7, 0, 0, TimeSpan.Zero);
        var d = new MumDeposu(ortam.Fabrika);
        await d.KaydetAsync([
            new Mum(s, ZamanDilimi.BesDakika, eski, 10, 10, 10, 10, 1),
            new Mum(s, ZamanDilimi.BirSaat, eski, 10, 10, 10, 10, 1),
            new Mum(s, ZamanDilimi.BirGun, eski.AddHours(-10), 10, 10, 10, 10, 1),
            new Mum(s, ZamanDilimi.BesDakika, yeni, 10, 10, 10, 10, 1),
        ], default);
        Assert.True(await d.EskiBesDakikalikMumlariSilAsync(new DateTimeOffset(2024, 11, 30, 0, 0, 0, TimeSpan.Zero), default) >= 1);
        Assert.Empty(await d.OkuAsync(s, ZamanDilimi.BesDakika, eski.AddDays(-1), eski.AddDays(1), default));
        Assert.Single(await d.OkuAsync(s, ZamanDilimi.BirSaat, eski.AddDays(-1), eski.AddDays(1), default));
        Assert.Single(await d.OkuAsync(s, ZamanDilimi.BirGun, eski.AddDays(-1), eski.AddDays(1), default));
        Assert.Single(await d.OkuAsync(s, ZamanDilimi.BesDakika, yeni.AddDays(-1), yeni.AddDays(1), default));
    }
}

public sealed class GunlukYazmaHatasiTestleri
{
    [Fact]
    public void Log_dosyasi_yazilamazsa_istisna_firlatmaz_satir_sayilir()
    {
        var klasor = Path.Combine(Path.GetTempPath(), "bitsoto-log-" + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(klasor);
        var an = new DateTimeOffset(2026, 12, 1, 9, 0, 0, TimeSpan.Zero);
        try
        {
            // Dosyayı başka bir süreç gibi özel kilitle tut: log yazılamaz ama uygulama kodu istisna görmemeli.
            using (new FileStream(Path.Combine(klasor, "bitsoto-worker-20261201.log"), FileMode.Create, FileAccess.ReadWrite, FileShare.None))
            using (var s = new DosyaGunlukSaglayici(klasor, "worker", saat: () => an))
            {
                var log = s.CreateLogger("Test");
                log.LogInformation("kilitliyken");
                log.LogError("yine kilitliyken");
                Assert.Equal(2, s.YazmaHatasi);
            }
            using (var s = new DosyaGunlukSaglayici(klasor, "worker", saat: () => an))
            {
                s.CreateLogger("Test").LogInformation("kilit kalkınca");
                Assert.Equal(0, s.YazmaHatasi);
            }
            Assert.Contains("kilit kalkınca", File.ReadAllText(Path.Combine(klasor, "bitsoto-worker-20261201.log")));
        }
        finally { Directory.Delete(klasor, true); }
    }
}
