using System.Net;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Ui.Sayfalar;
using BitsOtoTrade.Ui.Servisler;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace BitsOtoTrade.UnitTests.Ui;

/// <summary>PRJ-0004 T26: geriye dönük test ekranı (liste, işlem hareketleri, grafik işaretleri, etiketler).</summary>
public sealed class GeriTestEkraniTestleri
{
    private static readonly DateTimeOffset An = new(2026, 12, 2, 7, 25, 0, TimeSpan.Zero);   // 10:25 İstanbul

    private static IslemYaniti G(long id, string s, string yon, long adet, decimal fiyat, int dk, string neden) =>
        new(id, s, yon, adet, fiyat, 10m, An.AddMinutes(dk), neden, null);

    private static readonly GidisDonusYaniti[] Islemler =
    [
        new("GARAN", An, 141.2m, An.AddMinutes(140), 139.9m, 141, -183.3m, 19.81m, -203.11m, "sat uyarısı", 1, 5),
        new("THYAO", An.AddMinutes(10), 300m, An.AddMinutes(200), 304m, 100, 400m, 18m, 382m, "gün sonu", 2, 6),
    ];

    private static readonly IslemYaniti[] Gerceklesmeler =
    [
        G(1, "GARAN", "al", 141, 141.2m, 0, "AL uyarısı"),
        G(2, "THYAO", "al", 100, 300m, 10, "AL uyarısı"),
        G(3, "THYAO", "sat", 50, 306m, 100, "kısmi kâr alma (R-06)"),
        G(4, "GARAN", "sat", 141, 139.9m, 140, "sat uyarısı"),
        G(5, "THYAO", "sat", 50, 302m, 200, "gün sonu"),
        G(6, "GARAN", "al", 10, 140m, 300, "AL uyarısı"),       // test sonunda açık
    ];

    [Fact]
    public void Isaretler_tablo_numarasini_tasir_kismi_ve_acik_pozisyonu_belirtir()
    {
        var garan = IslemIsaretleri.Olustur(Islemler, Gerceklesmeler, "GARAN");
        Assert.Equal(["AL #1 141,20", "SAT #1 139,90", "AL 140,00 (açık)"], garan.Select(i => i.Metin));
        Assert.Equal(("belowBar", "arrowUp"), (garan[0].Konum, garan[0].Sekil));
        Assert.Equal(("aboveBar", "arrowDown"), (garan[1].Konum, garan[1].Sekil));
        var thy = IslemIsaretleri.Olustur(Islemler, Gerceklesmeler, "THYAO");
        Assert.Equal(["AL #2 300,00", "SAT #2 306,00 (kısmi)", "SAT #2 302,00"], thy.Select(i => i.Metin));
        Assert.Equal("Ters (SAT) uyarısı", IslemIsaretleri.CikisNedeni("sat uyarısı"));
        Assert.Equal("2 sa 20 dk", IslemIsaretleri.Sure(An, An.AddMinutes(140)));
    }

    [Fact]
    public async Task Sayfa_testleri_listeler_son_tamamlanan_testin_islem_hareketlerini_ve_grafigini_gosterir()
    {
        await using var b = new BunitContext();
        b.JSInterop.Mode = JSRuntimeMode.Loose;
        b.Services.AddMudServices();
        var hesap = new HesapYaniti(Guid.NewGuid(), "Demo", "demo", 100_000m, An);
        var ozet = new GeriTestOzetiYaniti(7, "tamamlandi", ["GARAN", "THYAO"], new DateOnly(2026, 11, 26), new DateOnly(2026, 12, 7), 100_000m, 0.2m, An, An, null, "haftalik", "klasik");
        var api = new SahteApi()
            .Yanit("GET api/v1/kullanici/ben", HttpStatusCode.OK, new KullaniciYaniti(Guid.NewGuid(), "Hamza", "ben@ornek.invalid"))
            .Yanit("GET api/v1/hesaplar", HttpStatusCode.OK, new[] { hesap })
            .Yanit($"GET api/v1/hesaplar/{hesap.Id}/izleme", HttpStatusCode.OK, new[] { new IzlemeYaniti("GARAN", 0.2m, An), new IzlemeYaniti("THYAO", 0.2m, An) })
            .Yanit("GET api/v1/geri-testler", HttpStatusCode.OK, new[]
            {
                new GeriTestOzetiYaniti(8, "hata", ["XYZAB"], null, null, 100_000m, 1m, An, An, "Yahoo'dan veri alınamadı: XYZAB."),
                ozet,
            })
            .Yanit("GET api/v1/geri-testler/7", HttpStatusCode.OK, new GeriTestYaniti(ozet, "Yahoo Finance, gecikmeli", ozet.Baslangic!.Value, ozet.Bitis!.Value, 8, 55,
                new PerformansYaniti(100_000m, 100_178.89m, 0.0018m, 0.004m, 2, 0.5m, 1.88m, 382m, -203.11m, 37.81m, 8),
                Islemler, Gerceklesmeler, [new RiskOlayiYaniti(1, An, "AlimReddedildi", "GARAN", "üst dilim trendi SAT yönünde")], "ufuk haftalık · en az puan 60"))
            .Yanit("GET api/v1/geri-testler/7/mumlar/GARAN", HttpStatusCode.OK, new[] { new MumYaniti(An, 141m, 141.5m, 140.9m, 141.2m, 1000, false) });
        b.Services.AddSingleton(api.Istemci());
        b.Services.AddSingleton<OturumDurumu>();
        b.Services.AddSingleton(new TemaDurumu(b.JSInterop.JSRuntime));
        await b.Services.GetRequiredService<OturumDurumu>().YukleAsync();

        var k = b.Render<BitsOtoTrade.Ui.Sayfalar.GeriTest>();
        k.WaitForAssertion(() => Assert.Equal(2, k.FindAll("[data-test=islem-satiri]").Count));
        Assert.NotNull(k.Find("[data-test=geri-test-etiketi]"));
        Assert.NotNull(k.Find("[data-test=gecikmeli-etiketi]"));
        Assert.Equal("GARAN, THYAO", k.Find("input[data-test=gt-paylar], [data-test=gt-paylar] input").GetAttribute("value"));
        Assert.Equal(2, k.FindAll("[data-test=test-satiri]").Count);
        Assert.Contains("XYZAB", k.Find("[data-test=test-hatasi]").TextContent);
        Assert.Contains("+178,89", k.Find("[data-test=gt-net]").TextContent);
        Assert.Contains("1 kazanan · 1 kaybeden", k.Find("[data-test=sonuc-ozet]").TextContent);
        Assert.Contains("-203,11", k.FindAll("[data-test=islem-net]")[0].TextContent);
        Assert.Contains("+178,89", k.Find("[data-test=islem-toplam]").TextContent);
        Assert.Contains("Ters (SAT) uyarısı", k.FindAll("[data-test=islem-satiri]")[0].TextContent);
        Assert.Contains("2 satış", k.FindAll("[data-test=islem-satiri]")[1].TextContent);
        Assert.Single(k.FindAll("[data-test=gt-olay]"));
        // T27: testin strateji seçimi listede ve sonuçta; form varsayılanı geliştirilmiş + gün içi ve açıklaması.
        Assert.Equal("Klasik · Haftalık trend", k.FindAll("[data-test=test-strateji]")[1].TextContent.Trim());
        Assert.Contains("Klasik · Haftalık trend · ufuk haftalık · en az puan 60", k.Find("[data-test=sonuc-strateji]").TextContent);
        Assert.Contains("Geliştirilmiş: alım yalnız günün ortalama fiyatı (VWAP) üstünde", k.Find("[data-test=gt-strateji-aciklama]").TextContent);
        Assert.Contains("Gün içi: 5 dk sinyal", k.Find("[data-test=gt-strateji-aciklama]").TextContent);

        // İlk sekme ilk işlem yapılan pay; grafik işaretleri o paya ait ve çizim çağrısı yapıldı.
        Assert.Contains("secili", k.Find("[data-test=pay-GARAN]").ClassName);
        Assert.Equal(["AL #1 141,20", "SAT #1 139,90", "AL 140,00 (açık)"], k.Instance.Isaretler.Select(i => i.Metin));
        k.WaitForAssertion(() => Assert.Contains(b.JSInterop.Invocations, i => i.Identifier == "ciz"));

        // İkinci işleme (THYAO) tıklamak sekmeyi değiştirir ve o işleme odaklanır.
        api.Yanit("GET api/v1/geri-testler/7/mumlar/THYAO", HttpStatusCode.OK, new[] { new MumYaniti(An, 300m, 301m, 299m, 300m, 10, false) });
        k.FindAll("[data-test=islem-satiri]")[1].Click();
        k.WaitForAssertion(() => Assert.Contains(b.JSInterop.Invocations, i => i.Identifier == "odakla"));
        Assert.Contains("secili", k.Find("[data-test=pay-THYAO]").ClassName);
    }
}
