using System.Net;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Ui.Bilesenler;
using BitsOtoTrade.Ui.Sayfalar;
using BitsOtoTrade.Ui.Servisler;
using Bunit;
using Microsoft.Extensions.DependencyInjection;
using MudBlazor.Services;

namespace BitsOtoTrade.UnitTests.Ui;

public sealed class DemoEkraniTestleri
{
    private static readonly DateTimeOffset An = new(2026, 12, 1, 7, 20, 0, TimeSpan.Zero);

    private static BunitContext Baglam()
    {
        var b = new BunitContext();
        b.JSInterop.Mode = JSRuntimeMode.Loose;
        b.Services.AddMudServices();
        return b;
    }

    private static IslemYaniti I(long id, string s, string yon, long adet, decimal fiyat, decimal komisyon, int dk, long? uyari = null) =>
        new(id, s, yon, adet, fiyat, komisyon, An.AddMinutes(dk), yon == "al" ? "AL uyarısı" : "stop (R-10)", uyari);

    private static DemoDurumuYaniti Durum(bool calisiyor = true, bool durduruldu = false, bool gunKapandi = false) =>
        new(new DemoOturumuYaniti(3, 100_000m, An, An.AddDays(7), calisiyor ? null : An.AddDays(1), calisiyor ? null : "kullanıcı durdurdu", calisiyor ? null : 101_000m),
            calisiyor, 103_250m, 78_000m, 100_000m, 103_400m, 100_000m, 0.0325m, 103_000m, 95_000m, 87_890m, gunKapandi,
            gunKapandi ? "günlük kayıp sınırı" : null, durduruldu, 2,
            [new PozisyonYaniti("THYAO", 100, 250m, 252.5m, 245m, 211.13m, An, 41)],
            [new BekleyenEmirYaniti("GARAN", "al", 300, 120.3m, An, "AL uyarısı")], true);

    [Fact]
    public void Hisse_ozeti_ortalama_maliyetle_gerceklesen_kar_zarari_komisyon_dahil_hesaplar()
    {
        var o = IslemOzeti.Hesapla([
            I(1, "THYAO", "al", 100, 100m, 5m, 0, uyari: 7),
            I(2, "THYAO", "al", 100, 110m, 5.5m, 5),
            I(3, "THYAO", "sat", 150, 120m, 9m, 10),
            I(4, "GARAN", "al", 10, 50m, 0.25m, 1),
        ]);
        var thy = Assert.Single(o, x => x.Sembol == "THYAO");
        // Ortalama maliyet (10.000 + 5 + 11.000 + 5,5) / 200 = 105,0525; 150 × 120 − 9 − 150 × 105,0525 = 2.233,125
        Assert.Equal(2_233.13m, thy.GerceklesenKarZarar);
        Assert.Equal((200L, 150L, 50L), (thy.AlisAdet, thy.SatisAdet, thy.EldeAdet));
        Assert.Equal(105m, thy.OrtalamaAlis);
        Assert.Equal(19.5m, thy.Komisyon);
        Assert.Equal("THYAO", o[0].Sembol);                   // en son işlem gören önce
        Assert.Equal(0m, o.Single(x => x.Sembol == "GARAN").GerceklesenKarZarar);
    }

    [Fact]
    public async Task Ozet_sinirlari_koruma_ve_durumu_gosterir()
    {
        await using var b = Baglam();
        var k = b.Render<DemoOzeti>(p => p.Add(x => x.Durum, Durum()));
        Assert.Contains("103.250,00", k.Find("[data-test=demo-deger]").TextContent);
        Assert.Contains("3,25%", k.Find("[data-test=gun-kari]").TextContent);
        Assert.Contains("103.000,00", k.Find("[data-test=koruma]").TextContent);
        Assert.Contains("95.000,00", k.Find("[data-test=gunluk-sinir]").TextContent);
        Assert.Contains("87.890,00", k.Find("[data-test=toplam-sinir]").TextContent);
        Assert.NotNull(k.Find("[data-test=durum-calisiyor]"));
        Assert.NotNull(k.Find("[data-test=bitis-siniri]"));

        Assert.Contains("günlük kayıp sınırı", b.Render<DemoOzeti>(p => p.Add(x => x.Durum, Durum(gunKapandi: true))).Find("[data-test=durum-gun-kapandi]").TextContent);
        Assert.NotNull(b.Render<DemoOzeti>(p => p.Add(x => x.Durum, Durum(durduruldu: true))).Find("[data-test=durum-durduruldu]"));
        Assert.Contains("kullanıcı durdurdu", b.Render<DemoOzeti>(p => p.Add(x => x.Durum, Durum(calisiyor: false))).Find("[data-test=durum-bitti]").TextContent);
    }

    private static async Task<(BunitContext B, SahteApi Api, HesapYaniti Hesap)> SayfaAsync(DemoDurumuYaniti? durum)
    {
        var b = Baglam();
        var hesap = new HesapYaniti(Guid.NewGuid(), "Demo", "demo", 100_000m, An);
        var yol = $"api/v1/hesaplar/{hesap.Id}/demo";
        var api = new SahteApi()
            .Yanit("GET api/v1/kullanici/ben", HttpStatusCode.OK, new KullaniciYaniti(Guid.NewGuid(), "Hamza", "ben@ornek.invalid"))
            .Yanit("GET api/v1/hesaplar", HttpStatusCode.OK, new[] { hesap })
            .Yanit($"GET {yol}/oturumlar", HttpStatusCode.OK, durum is null ? Array.Empty<DemoOturumuYaniti>() : new[] { durum.Oturum, new DemoOturumuYaniti(1, 50_000m, An.AddDays(-9), An.AddDays(-2), An.AddDays(-2), "süre doldu (7 gün)", 52_500m) })
            .Yanit($"GET {yol}/islemler", HttpStatusCode.OK, new[] { I(1, "THYAO", "al", 100, 250m, 12.5m, 0, uyari: 41), I(2, "ASELS", "al", 10, 50m, 0.25m, 5), I(3, "ASELS", "sat", 10, 49m, 0.25m, 10) })
            .Yanit($"GET {yol}/olaylar", HttpStatusCode.OK, new[]
            {
                new RiskOlayiYaniti(9, An.AddMinutes(10), "StopTetiklendi", "ASELS", "Kapanış 49,00 ≤ stop 49,10"),
                new RiskOlayiYaniti(8, An.AddMinutes(5), "AlimReddedildi", "KCHOL", "tavana %1 yakın"),
                new RiskOlayiYaniti(7, An, "KorumaKuruldu", null, "Gün içi kâr %3,2: koruma çizgisi 103.000,00."),
            })
            .Yanit($"GET {yol}/gunluk", HttpStatusCode.OK, Gunler)
            .Yanit($"GET {yol}/performans", HttpStatusCode.OK, new PerformansYaniti(100_000m, 103_250m, 0.0325m, 0.012m, 4, 0.75m, 2.5m, 900m, -400m, 31.5m, 3))
            .Yanit($"GET {yol}/disa-aktar/islemler.csv", HttpStatusCode.OK, "x")
            .Yanit($"POST {yol}", HttpStatusCode.Created)
            .Yanit($"POST {yol}/durdur", HttpStatusCode.NoContent)
            .Yanit($"POST {yol}/para", HttpStatusCode.NoContent);
        if (durum is not null) api.Yanit($"GET {yol}", HttpStatusCode.OK, durum);
        b.Services.AddSingleton(api.Istemci());
        b.Services.AddSingleton<OturumDurumu>();
        await b.Services.GetRequiredService<OturumDurumu>().YukleAsync();
        return (b, api, hesap);
    }

    [Fact]
    public async Task Demo_sayfasi_pozisyon_hisse_islemleri_tetikleyen_uyari_ve_olaylari_gosterir()
    {
        var (b, _, _) = await SayfaAsync(Durum());
        await using var _b = b;
        var k = b.Render<Demo>();
        k.WaitForAssertion(() => Assert.Single(k.FindAll("[data-test=pozisyon]")));
        Assert.NotNull(k.Find("[data-test=demo-etiketi]"));
        Assert.NotNull(k.Find("[data-test=yapay-etiketi]"));
        Assert.Empty(k.FindAll("[data-test=demo-baslat]"));     // çalışırken başlatma formu yok
        Assert.Equal("Strateji: Geliştirilmiş · Gün içi · BIST 100", k.Find("[data-test=demo-strateji]").TextContent.Trim());   // T27
        Assert.Single(k.FindAll("[data-test=bekleyen]"));
        Assert.Equal(2, k.FindAll("[data-test=hisse-islem]").Count);
        Assert.Contains(k.FindAll("[data-test=hisse-kz]"), x => x.TextContent.Contains("-10,50"));  // ASELS: 490 − 0,25 − 500,25
        // Retler varsayılan gizli; stop ve koruma görünür.
        Assert.Equal(2, k.FindAll("[data-test=olay]").Count);
        Assert.Single(k.FindAll("[data-test=onceki-oturum]"));
        Assert.Contains("(5%)", k.Find("[data-test=onceki-oturum]").TextContent);
    }

    private static readonly GunlukSonucYaniti[] Gunler =
    [
        new(new DateOnly(2026, 11, 27), 100_000m, 99_000m, 100_200m, 98_800m, 100_200m),
        new(new DateOnly(2026, 11, 30), 99_000m, 101_000m, 101_500m, 98_900m, 101_500m),
        new(new DateOnly(2026, 12, 1), 101_000m, 103_250m, 103_400m, 100_900m, 103_400m),
    ];

    [Fact]
    public async Task Sermaye_egrisi_gun_basindan_baslayip_her_gun_kapanisina_nokta_koyar()
    {
        await using var b = Baglam();
        var k = b.Render<SermayeEgrisi>(p => p.Add(x => x.Gunler, Gunler));
        var noktalar = k.Instance.Noktalar.Split(' ');
        Assert.Equal(4, noktalar.Length);                              // gün başı + 3 kapanış
        Assert.StartsWith("0,", noktalar[0]);
        Assert.StartsWith("1000,", noktalar[^1]);
        // Ölçek en düşük 98.800 → y=190, en yüksek 103.400 → y=10: son kapanış 103.250 → 15,9
        Assert.Equal("1000,15.9", noktalar[^1]);
        Assert.Contains("98.800,00", k.Markup);
        Assert.NotNull(k.Find("[data-test=sermaye-egrisi]"));
        Assert.NotNull(b.Render<SermayeEgrisi>(p => p.Add(x => x.Gunler, Array.Empty<GunlukSonucYaniti>())).Find("[data-test=egri-yok]"));
    }

    [Fact]
    public async Task Performans_kartlari_ve_disa_aktarma_dugmesi_calisir()
    {
        var (b, api, hesap) = await SayfaAsync(Durum());
        await using var _b = b;
        var modul = b.JSInterop.SetupModule("./_content/BitsOtoTrade.Ui/indir.js");
        modul.SetupVoid("indir", _ => true);
        var k = b.Render<Demo>();
        k.WaitForAssertion(() => Assert.Contains("3,25%", k.Find("[data-test=pf-getiri]").TextContent));
        Assert.Contains("1,2%", k.Find("[data-test=pf-dusus]").TextContent);
        Assert.Contains("4 · 75%", k.Find("[data-test=pf-islem]").TextContent);
        Assert.Contains("2,50", k.Find("[data-test=pf-faktor]").TextContent);
        Assert.NotNull(k.Find("[data-test=sermaye-egrisi]"));

        k.Find("[data-test=indir-islemler]").Click();
        k.WaitForAssertion(() => Assert.Single(modul.VerifyInvoke("indir").Arguments.Take(1), a => (string)a! == "demo-islemler.csv"));
        Assert.Contains(api.Istekler, i => i.RequestUri!.AbsolutePath == $"/api/v1/hesaplar/{hesap.Id}/demo/disa-aktar/islemler.csv");
    }

    [Fact]
    public async Task Durdurma_onay_ister_ve_baslatma_formu_calismayan_denemede_gorunur()
    {
        var (b, api, hesap) = await SayfaAsync(Durum());
        await using var _b = b;
        var k = b.Render<Demo>();
        k.WaitForAssertion(() => Assert.NotNull(k.Find("[data-test=durdur]")));
        k.Find("[data-test=durdur]").Click();
        Assert.DoesNotContain(api.Istekler, i => i.RequestUri!.AbsolutePath.EndsWith("/durdur"));
        k.WaitForAssertion(() => Assert.NotNull(k.Find("[data-test=durdur-koru]")));   // K-033: kullanıcı seçer; çizim yüklemeyle yarışabilir
        Assert.NotNull(k.Find("[data-test=durdur-sat]"));
        k.Find("[data-test=durdur-bitir]").Click();
        k.WaitForAssertion(() => Assert.Contains(api.Istekler, i => i.Method == HttpMethod.Post && i.RequestUri!.AbsolutePath == $"/api/v1/hesaplar/{hesap.Id}/demo/durdur"));

        var (b2, api2, _) = await SayfaAsync(null);
        await using var _b2 = b2;
        var k2 = b2.Render<Demo>();
        k2.WaitForAssertion(() => Assert.NotNull(k2.Find("[data-test=demo-baslat]")));
        k2.Find("[data-test=demo-baslat-dugme]").Click();
        k2.WaitForAssertion(() => Assert.Contains(api2.Istekler, i => i.Method == HttpMethod.Post && i.RequestUri!.AbsolutePath.EndsWith("/demo")));
        // T27: başlatma isteği seçilen ufku ve stratejiyi taşır (varsayılan gün içi, geliştirilmiş); açıklama görünür.
        var govde = Assert.Single(api2.Govdeler, g => g.Yol.EndsWith("/demo")).Govde;
        Assert.Contains("\"ufuk\":\"gunici\"", govde);
        Assert.Contains("\"strateji\":\"gelismis\"", govde);
        Assert.NotNull(k2.Find("[data-test=demo-ufuk]"));
        Assert.Contains("Risk kuralları (R-01–R-15) her seçimde aynıdır", k2.Find("[data-test=demo-strateji-aciklama]").TextContent);
    }
}

public sealed class RaporEkraniTestleri
{
    [Fact]
    public async Task Rapor_genel_satiri_ve_secili_grubu_gosterir_yapay_veri_etiketi_var()
    {
        await using var b = new BunitContext();
        b.JSInterop.Mode = JSRuntimeMode.Loose;
        b.Services.AddMudServices();
        var an = new DateTimeOffset(2026, 11, 1, 7, 0, 0, TimeSpan.Zero);
        var api = new SahteApi().Yanit("GET api/v1/rapor/uyari-basarisi", HttpStatusCode.OK, new UyariBasariRaporuYaniti(an, 4, 2,
        [
            new("genel", "tümü", 4, 1, 2, 1, 0.3333m, 0.00375m, 0.125m),
            new("hisse", "THYAO", 2, 1, 1, 0, 0.5m, 0.01m, 0.5m),
            new("hisse", "GARAN", 2, 0, 1, 1, 0m, -0.0025m, -0.25m),
            new("dilim", "5dk", 4, 1, 2, 1, 0.3333m, 0.00375m, 0.125m),
        ], true));
        api.Yanit("GET api/v1/rapor/basari-kapisi", HttpStatusCode.OK, new BasariKapisiYaniti("veri-yetersiz",
        [
            new("uyari-sayisi", "Sonuçlanmış 5 dk uyarı", "4", "≥ 200", "veri-yetersiz"),
            new("dusus", "Son 20 işlem günü en büyük düşüş", "%1,2", "< %8", "gecti"),
        ], 3, true));
        b.Services.AddSingleton(api.Istemci());
        b.Services.AddSingleton<OturumDurumu>();
        var k = b.Render<Rapor>();
        k.WaitForAssertion(() => Assert.Equal(3, k.FindAll("[data-test=rapor-satir]").Count)); // genel + 2 hisse
        Assert.Equal(2, k.FindAll("[data-test=kapi-kriter]").Count);
        Assert.Contains("Veri yetersiz", k.Find("[data-test=kapi-genel]").TextContent);
        Assert.Contains("4 sonuçlanmış, 2 açık", k.Find("[data-test=rapor-ozet]").TextContent);
        Assert.NotNull(k.Find("[data-test=yapay-etiketi]"));
        var satirlar = k.FindAll("[data-test=rapor-satir]");
        Assert.Contains("+0,13 R", satirlar[0].TextContent);
        Assert.Contains("50%", satirlar[1].TextContent);
        Assert.Contains("-0,25 R", satirlar[2].TextContent);
    }
}
