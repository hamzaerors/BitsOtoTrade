using System.Net.Http.Json;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Isletim;
using BitsOtoTrade.Infrastructure.Veri;
using BitsOtoTrade.IntegrationTests.Api;
using Microsoft.EntityFrameworkCore;

namespace BitsOtoTrade.IntegrationTests.Veri;

/// <summary>
/// PRJ-0004 T25, kırmızı çizgi 7: yapay mum içeren veritabanında Worker Yahoo (gerçek) kaynakla başlamaz; ekrandaki
/// "yapay veri" etiketi API ayarından değil Worker'ın kaydettiği kaynaktan okunur.
/// Test veritabanı ortak olduğundan kayıt yalnız "yapay" olarak bırakılır (başka testlerin beklentisi).
/// </summary>
[Collection(VeriTabaniKoleksiyonu.Ad)]
public sealed class VeriKaynagiTestleri(VeriTabaniOrtami ortam)
{
    private static async Task KaydiSilAsync()
    {
        await using var db = new VeriTabaniFabrikasi(VeriTabaniOrtami.SahipBaglantisi!).AcPiyasa();
        await db.Database.ExecuteSqlInterpolatedAsync($"DELETE FROM servis_durumu WHERE ad = {VeriKaynagiBilgisi.ServisAdi}");
    }

    [VeriTabaniFact]
    public async Task Yapay_mumlu_veritabaninda_yahoo_ile_baslanmaz()
    {
        await new MumDeposu(ortam.Fabrika).KaydetAsync([new Mum(new Sembol("TVKY"), ZamanDilimi.BesDakika,
            new DateTimeOffset(2026, 11, 30, 7, 0, 0, TimeSpan.Zero), 10m, 11m, 9m, 10.5m, 100)], default);
        await KaydiSilAsync();

        var e = await Assert.ThrowsAsync<InvalidOperationException>(() =>
            VeriKaynagiBilgisi.DogrulaVeKaydetAsync(ortam.Fabrika, "yahoo", DateTimeOffset.UtcNow, default));
        Assert.Contains("'yapay' kaynaklı", e.Message);
        Assert.Null(await VeriKaynagiBilgisi.KayitliAsync(ortam.Fabrika, default));   // hata durumunda kayıt yazılmaz

        await VeriKaynagiBilgisi.DogrulaVeKaydetAsync(ortam.Fabrika, "yapay", DateTimeOffset.UtcNow, default);
        Assert.Equal("yapay", await VeriKaynagiBilgisi.KayitliAsync(ortam.Fabrika, default));
    }

    [VeriTabaniFact]
    public async Task Api_yapay_etiketini_worker_kaydindan_okur_ayardan_degil()
    {
        await VeriKaynagiBilgisi.DogrulaVeKaydetAsync(ortam.Fabrika, "yapay", DateTimeOffset.UtcNow, default);
        // API ayarı "yahoo" dese bile veritabanındaki veri yapay: ekran yapay demeli.
        Environment.SetEnvironmentVariable("Veri__Kaynak", "yahoo");
        try
        {
            using var api = new ApiFabrikasi();
            using var istemci = await api.WebIstemcisiAsync(await api.KullaniciKurAsync());
            var o = await istemci.GetFromJsonAsync<OrtamYaniti>("/api/v1/ortam");
            Assert.Equal(("yapay", true), (o!.VeriKaynagi, o.YapayVeri));
        }
        finally { Environment.SetEnvironmentVariable("Veri__Kaynak", null); }
    }
}
