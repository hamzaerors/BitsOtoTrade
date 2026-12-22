using System.Net;
using System.Text;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Adapters.Yahoo;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.Yahoo;

/// <summary>PRJ-0004 T25: Yahoo Finance gecikmeli veri adaptörü. Ağ kullanılmaz; yanıtlar Yahoo'nun gerçek biçimindedir.</summary>
public sealed class YahooTestleri
{
    private static readonly SeansTakvimi Takvim = new([], []);
    private static readonly Sembol Thy = new("THYAO");
    private static readonly DateOnly Gun = new(2026, 12, 4);   // Cuma

    private static long Ts(DateOnly g, int sa, int dk) => IstanbulSaati.Utc(g, new TimeOnly(sa, dk)).ToUnixTimeSeconds();

    /// <summary>Yahoo v8 chart yanıtı. Çubuk: (zaman, açılış, yüksek, düşük, kapanış, hacim); null'lar işlem görmeyen dilim.</summary>
    private static string Yanit(long veriSaati, IEnumerable<(long T, decimal? O, decimal? H, decimal? L, decimal? C, long? V)> cubuklar, decimal[]? duzeltilmis = null)
    {
        var c = cubuklar.ToList();
        string Dizi<T>(Func<(long T, decimal? O, decimal? H, decimal? L, decimal? C, long? V), T?> f) where T : struct =>
            "[" + string.Join(",", c.Select(x => f(x) is { } v ? Convert.ToString(v, System.Globalization.CultureInfo.InvariantCulture) : "null")) + "]";
        var adj = duzeltilmis is null ? "" : $",\"adjclose\":[{{\"adjclose\":[{string.Join(",", duzeltilmis.Select(d => d.ToString(System.Globalization.CultureInfo.InvariantCulture)))}]}}]";
        return $$$"""
            {"chart":{"result":[{"meta":{"currency":"TRY","symbol":"THYAO.IS","regularMarketTime":{{{veriSaati}}},"priceHint":2},
            "timestamp":[{{{string.Join(",", c.Select(x => x.T))}}}],
            "indicators":{"quote":[{"open":{{{Dizi(x => x.O)}}},"high":{{{Dizi(x => x.H)}}},"low":{{{Dizi(x => x.L)}}},"close":{{{Dizi(x => x.C)}}},"volume":{{{Dizi(x => x.V)}}}}]{{{adj}}}}}],"error":null}}
            """;
    }

    [Fact]
    public void Bes_dakikalik_yalniz_surekli_islem_ve_kapanmis_cubuklar_alinir()
    {
        var json = Yanit(Ts(Gun, 10, 12), [
            (Ts(Gun, 9, 50), null, null, null, null, null),                     // seans öncesi boş
            (Ts(Gun, 9, 55), 319.75m, 319.75m, 319.75m, 319.75m, 0),            // açılış fiyatı çubuğu
            (Ts(Gun, 10, 0), 319.5m, 319.75m, 317m, 319m, 821549),
            (Ts(Gun, 10, 5), 319.25m, 319.5m, 319m, 319.250001m, 229556),
            (Ts(Gun, 10, 10), 319.25m, 319.5m, 318.25m, 318.75m, 280888),       // veri saati 10:12: henüz kapanmadı
        ]);
        var g = YahooCozumleyici.Coz(json, Thy, ZamanDilimi.BesDakika, Takvim);
        Assert.Equal([IstanbulSaati.Utc(Gun, new TimeOnly(10, 0)), IstanbulSaati.Utc(Gun, new TimeOnly(10, 5))], g.Mumlar.Select(m => m.Baslangic));
        Assert.Equal(319.25m, g.Mumlar[1].Kapanis);                              // priceHint 2 basamağa yuvarlandı
        Assert.Equal(821549, g.Mumlar[0].Hacim);
        Assert.Equal(DateTimeOffset.FromUnixTimeSeconds(Ts(Gun, 10, 12)), g.VeriSaati);
    }

    [Fact]
    public void Kapanis_seansi_ve_tutarsiz_cubuk_duzeltilir()
    {
        var json = Yanit(Ts(Gun, 18, 9), [
            (Ts(Gun, 17, 55), 317m, 316.9m, 317m, 317.75m, 363045),              // en yüksek kapanışın altında (Yahoo hatası)
            (Ts(Gun, 18, 0), 317.25m, 317.25m, 317.25m, 317.25m, 0),             // kapanış seansı: sürekli işlem değil
        ]);
        var m = Assert.Single(YahooCozumleyici.Coz(json, Thy, ZamanDilimi.BesDakika, Takvim).Mumlar);
        Assert.Equal(317.75m, m.EnYuksek);
        Assert.Equal(317m, m.EnDusuk);
    }

    [Fact]
    public void Gunluk_duzeltilmis_kapanisa_gore_olceklenir_ve_suren_gun_alinmaz()
    {
        var once = Gun.AddDays(-1);
        var json = Yanit(Ts(Gun, 15, 0), [
            (Ts(once, 9, 30), 100m, 110m, 95m, 105m, 1000),
            (Ts(Gun, 9, 30), 105m, 106m, 104m, 105.5m, 500),                    // seans sürüyor (veri saati 15:00)
        ], duzeltilmis: [52.5m, 105.5m]);
        var m = Assert.Single(YahooCozumleyici.Coz(json, Thy, ZamanDilimi.BirGun, Takvim).Mumlar);
        Assert.Equal(IstanbulSaati.Utc(once, TimeOnly.MinValue), m.Baslangic);
        Assert.Equal((50m, 55m, 47.5m, 52.5m), (m.Acilis, m.EnYuksek, m.EnDusuk, m.Kapanis));   // oran 0,5 (bölünme)
        Assert.True(m.Duzeltilmis);
    }

    [Fact]
    public void Gunluk_kapanis_seansi_bitmeden_son_islemle_alinir()
    {
        // Gerçek yanıtta seans sonrası son işlem anı 18:09:43 (seans bitişi 18:10): günün mumu yine de alınmalı.
        var veriSaati = IstanbulSaati.Utc(Gun, new TimeOnly(18, 9, 43)).ToUnixTimeSeconds();
        var json = Yanit(veriSaati, [(Ts(Gun, 9, 30), 105m, 106m, 104m, 105.5m, 500)], duzeltilmis: [105.5m]);
        Assert.Single(YahooCozumleyici.Coz(json, Thy, ZamanDilimi.BirGun, Takvim).Mumlar);
    }

    [Fact]
    public void Yahoo_hatasi_anlamli_iletilir()
    {
        var e = Assert.Throws<YahooHatasi>(() => YahooCozumleyici.Coz(
            """{"chart":{"result":null,"error":{"code":"Not Found","description":"No data found, symbol may be delisted"}}}""", Thy, ZamanDilimi.BirGun, Takvim));
        Assert.Contains("delisted", e.Message);
    }

    // ---- HTTP katmanı ----
    private sealed class SahteYahoo(Func<HttpRequestMessage, HttpResponseMessage> yanit) : HttpMessageHandler
    {
        public List<HttpRequestMessage> Istekler { get; } = [];
        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage istek, CancellationToken iptal)
        {
            Istekler.Add(istek);
            return Task.FromResult(yanit(istek));
        }
    }

    private static HttpResponseMessage Json(string govde, HttpStatusCode kod = HttpStatusCode.OK) =>
        new(kod) { Content = new StringContent(govde, Encoding.UTF8, "application/json") };

    private static readonly SanalSaat Saat = new(IstanbulSaati.Utc(Gun, new TimeOnly(19, 0)));

    [Fact]
    public async Task Istek_bicimi_ve_429_sonrasi_ikinci_sunucu()
    {
        var sayac = 0;
        var sahte = new SahteYahoo(_ => ++sayac == 1 ? Json("Too Many Requests", HttpStatusCode.TooManyRequests)
            : Json(Yanit(Ts(Gun, 18, 9), [(Ts(Gun, 10, 0), 10m, 11m, 9m, 10.5m, 100)])));
        var v = new YahooPiyasaVerisi(new HttpClient(sahte), Takvim, Saat);
        var m = await v.GecmisMumlarAsync(Thy, ZamanDilimi.BesDakika, IstanbulSaati.Utc(Gun, TimeOnly.MinValue), IstanbulSaati.Utc(Gun.AddDays(1), TimeOnly.MinValue), default);
        Assert.Single(m);
        Assert.Equal(2, sahte.Istekler.Count);
        Assert.Equal("query1.finance.yahoo.com", sahte.Istekler[0].RequestUri!.Host);
        Assert.Equal("query2.finance.yahoo.com", sahte.Istekler[1].RequestUri!.Host);
        var u = sahte.Istekler[1].RequestUri!;
        Assert.Equal("/v8/finance/chart/THYAO.IS", u.AbsolutePath);
        Assert.Contains("interval=5m", u.Query);
        Assert.Contains($"period1={IstanbulSaati.Utc(Gun, TimeOnly.MinValue).ToUnixTimeSeconds()}", u.Query);
        Assert.Contains("BitsOtoTrade", sahte.Istekler[1].Headers.UserAgent.ToString());   // ajansız istek Yahoo'da 429 alır
    }

    [Fact]
    public async Task Bugunun_gunluk_mumu_kapanistan_sonra_verilir()
    {
        // Saat 19:00 (seans bitti), Yahoo son işlem 18:09:43: bugünün günlük mumu gelmeli.
        var sahte = new SahteYahoo(_ => Json(Yanit(IstanbulSaati.Utc(Gun, new TimeOnly(18, 9, 43)).ToUnixTimeSeconds(),
            [(Ts(Gun, 9, 30), 105m, 106m, 104m, 105.5m, 500)], duzeltilmis: [105.5m])));
        var m = await new YahooPiyasaVerisi(new HttpClient(sahte), Takvim, Saat)
            .GecmisMumlarAsync(Thy, ZamanDilimi.BirGun, Saat.SimdiUtc.AddDays(-10), Saat.SimdiUtc, default);
        Assert.Equal(IstanbulSaati.Utc(Gun, TimeOnly.MinValue), Assert.Single(m).Baslangic);
    }

    [Fact]
    public async Task Bes_dakikalik_eski_baslangicta_son_60_islem_gunu_istenir()
    {
        var sahte = new SahteYahoo(_ => Json(Yanit(Ts(Gun, 18, 9), [])));
        await new YahooPiyasaVerisi(new HttpClient(sahte), Takvim, Saat)
            .GecmisMumlarAsync(Thy, ZamanDilimi.BesDakika, Saat.SimdiUtc.AddDays(-200), Saat.SimdiUtc, default);
        var sorgu = sahte.Istekler.Single().RequestUri!.Query;
        Assert.Contains("range=60d", sorgu);
        Assert.DoesNotContain("period1", sorgu);
    }

    [Fact]
    public async Task Bes_dakikalik_yakin_baslangicta_donem_istenir()
    {
        var sahte = new SahteYahoo(_ => Json(Yanit(Ts(Gun, 18, 9), [])));
        await new YahooPiyasaVerisi(new HttpClient(sahte), Takvim, Saat)
            .GecmisMumlarAsync(Thy, ZamanDilimi.BesDakika, Saat.SimdiUtc.AddDays(-10), Saat.SimdiUtc, default);
        Assert.Contains($"period1={Saat.SimdiUtc.AddDays(-10).ToUnixTimeSeconds()}", sahte.Istekler.Single().RequestUri!.Query);
    }

    [Fact]
    public async Task Pazari_bilinmeyen_payda_durum_yok_otomatik_alim_yapilmaz()
    {
        var v = new YahooPiyasaVerisi(new HttpClient(new SahteYahoo(_ => throw new InvalidOperationException("ağa gidilmemeli"))), Takvim,
            new SanalSaat(IstanbulSaati.Utc(Gun, new TimeOnly(11, 0))), new YahooAyarlari { Pazarlar = new Dictionary<string, Pazar> { ["THYAO"] = Pazar.YildizPazar } });
        Assert.Null(await v.PayDurumuAsync(new Sembol("GARAN"), default));
        var d = await v.PayDurumuAsync(Thy, default);
        Assert.Equal(Pazar.YildizPazar, d!.Pay.Pazar);
        Assert.Equal(SiraDurumu.SurekliIslem, d.Sira);
    }

    [Fact]
    public async Task Sira_durumu_verinin_ait_oldugu_ana_gore()
    {
        // T30: 17:45 mumu ~18:05'te gelir; o an "kapalı" sayılırsa gün sonu satışı dolmaz ve pozisyon ertesi güne kalırdı.
        async Task<SiraDurumu> Sira(int saat, int dakika) => (await new YahooPiyasaVerisi(new HttpClient(), Takvim,
            new SanalSaat(IstanbulSaati.Utc(Gun, new TimeOnly(saat, dakika))), new YahooAyarlari { Pazarlar = new Dictionary<string, Pazar> { ["THYAO"] = Pazar.YildizPazar } })
            .PayDurumuAsync(Thy, default))!.Sira;
        Assert.Equal(SiraDurumu.SurekliIslem, await Sira(18, 6));
        Assert.Equal(SiraDurumu.Kapali, await Sira(18, 15));
        Assert.Equal(SiraDurumu.Kapali, await Sira(10, 10));
    }

    [Fact]
    public async Task Canli_akis_yeni_kapanan_mumlari_bir_kez_verir()
    {
        var saat = new SanalSaat(IstanbulSaati.Utc(Gun, new TimeOnly(10, 20)));
        var cubuklar = new List<(long, decimal?, decimal?, decimal?, decimal?, long?)> { (Ts(Gun, 10, 0), 10m, 11m, 9m, 10.5m, 100) };
        var veriSaati = Ts(Gun, 10, 6);
        var sahte = new SahteYahoo(_ => Json(Yanit(veriSaati, cubuklar)));
        var v = new YahooPiyasaVerisi(new HttpClient(sahte), Takvim, saat, new YahooAyarlari { YoklamaAraligi = TimeSpan.FromMilliseconds(10) });
        using var iptal = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        var gelen = new List<Mum>();
        await foreach (var m in v.CanliMumlarAsync([Thy], IstanbulSaati.Utc(Gun, new TimeOnly(9, 0)), iptal.Token))
        {
            gelen.Add(m);
            if (gelen.Count == 1) { cubuklar.Add((Ts(Gun, 10, 5), 10.5m, 10.6m, 10.4m, 10.55m, 50)); veriSaati = Ts(Gun, 10, 11); }
            if (gelen.Count == 2) break;
        }
        Assert.Equal([IstanbulSaati.Utc(Gun, new TimeOnly(10, 0)), IstanbulSaati.Utc(Gun, new TimeOnly(10, 5))], gelen.Select(m => m.Baslangic));
    }

    [Fact]
    public void Yoklama_seans_disinda_seyreklesir()
    {
        var v = new YahooPiyasaVerisi(new HttpClient(), Takvim, Saat, new YahooAyarlari { YoklamaAraligi = TimeSpan.FromSeconds(60) });
        Assert.Equal(TimeSpan.FromSeconds(60), v.SonrakiYoklama(IstanbulSaati.Utc(Gun, new TimeOnly(11, 0))));
        Assert.Equal(TimeSpan.FromSeconds(60), v.SonrakiYoklama(IstanbulSaati.Utc(Gun, new TimeOnly(18, 20))));   // gecikme payı
        Assert.Equal(TimeSpan.FromMinutes(5), v.SonrakiYoklama(IstanbulSaati.Utc(Gun, new TimeOnly(21, 0))));
        Assert.Equal(TimeSpan.FromMinutes(5), v.SonrakiYoklama(IstanbulSaati.Utc(Gun.AddDays(1), new TimeOnly(11, 0))));  // cumartesi
    }

    [Fact]
    public void Csv_disa_aktarim_ice_aktarimla_ayni_mumlari_verir()
    {
        Mum[] mumlar = [
            new(Thy, ZamanDilimi.BesDakika, IstanbulSaati.Utc(Gun, new TimeOnly(10, 5)), 1234.5m, 1240m, 1230.25m, 1239m, 1_270_764),
            new(Thy, ZamanDilimi.BirGun, IstanbulSaati.Utc(Gun, TimeOnly.MinValue), 300m, 310m, 299.5m, 305.25m, 18_000_000, duzeltilmis: false),
        ];
        var yazici = new StringWriter();
        CsvDisaAktarici.Yaz(yazici, mumlar);
        Assert.Contains("THYAO;5dk;2026-12-04 10:05;1234,5;1240;1230,25;1239;1270764;evet", yazici.ToString());
        var okunan = CsvIceAktarici.Oku(new StringReader(yazici.ToString()));
        Assert.True(okunan.Gecerli, string.Join(" | ", okunan.Hatalar.Select(h => h.Mesaj)));
        Assert.Equal(mumlar.OrderBy(m => m.Dilim), okunan.Mumlar.OrderBy(m => m.Dilim));
    }
}
