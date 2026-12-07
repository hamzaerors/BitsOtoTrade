using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using static BitsOtoTrade.UnitTests.Islem.IslemSenaryosu;

namespace BitsOtoTrade.UnitTests.Islem;

/// <summary>PRJ-0004 T27: strateji ayarları (çıkış, hedef, iz süren stop, günlük hedef, alım filtreleri, analiz ufku). Her seçenek için geçer ve reddeder.</summary>
public sealed class StratejiTestleri
{
    private static readonly RiskAyarlari Masrafsiz = RiskAyarlari.Varsayilan with { KomisyonOrani = 0, BorsaPayi = 0, KaymaAdimi = 0, Kayma = 0 };

    private static IslemSenaryosu Senaryo(StratejiAyarlari s) => new(100_000m, Masrafsiz, s);

    // ---- Ters (SAT) sinyal çıkışı ----

    [Fact]
    public void Klasik_her_sat_uyarisinda_cikar_varsayilan_motor_klasiktir()
    {
        var s = new IslemSenaryosu(100_000m, Masrafsiz);
        Assert.Equal(StratejiAyarlari.Klasik, s.Motor.Strateji);
        s.PozisyonKur(Thy, 100, 100m, stop: 97m);
        s.Mum(10, 30, 100.5m, IslemYonu.Sat, guclu: false, vwap: 99m);
        Assert.Contains(s.Emirler, e => e.Yon == IslemYonu.Sat && e.Neden == "sat uyarısı");
    }

    [Fact]
    public void Ters_sinyal_kapali_ise_sat_uyarisi_pozisyonu_kapatmaz_stop_kapatir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { TersSinyal = TersSinyalCikisi.Kapali });
        s.PozisyonKur(Thy, 100, 100m, stop: 97m);
        s.Mum(10, 30, 99m, IslemYonu.Sat);
        Assert.Empty(s.Emirler);
        s.Mum(10, 35, 96.9m, IslemYonu.Sat);
        Assert.Equal("stop (R-10)", Assert.Single(s.Emirler).Neden);
    }

    [Theory]
    [InlineData(true, 101, true)]    // güçlü SAT: çıkış
    [InlineData(false, 99, true)]    // zayıf SAT, kapanış VWAP altında: çıkış
    [InlineData(false, 101, false)]  // zayıf SAT, VWAP üstünde: tutulur
    public void Guclu_ya_da_vwap_alti_cikisi(bool guclu, int vwapUstu, bool cikar)
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { TersSinyal = TersSinyalCikisi.GucluYaDaVwapAlti });
        s.PozisyonKur(Thy, 100, 100m, stop: 97m);
        var kapanis = 100m;
        s.Mum(10, 30, kapanis, IslemYonu.Sat, guclu: guclu, vwap: vwapUstu > 100 ? 99.5m : 100.5m);
        Assert.Equal(cikar, s.Emirler.Any(e => e.Yon == IslemYonu.Sat));
    }

    // ---- Hedefte yarım satış ----

    [Fact]
    public void Hedef_2R_de_yarisi_bir_kez_satilir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { HedefR = 2m });
        s.PozisyonKur(Thy, 101, 100m, stop: 98m);   // R = 2
        s.Mum(10, 30, 103.9m);
        Assert.DoesNotContain(s.Emirler, e => e.Yon == IslemYonu.Sat);
        s.Mum(10, 35, 104m);
        var e = Assert.Single(s.Emirler);
        Assert.Equal((50L, "hedef 2R"), (e.Adet, e.Neden));
        Assert.NotNull(s.Son(RiskOlayiTuru.HedefSatisi));
        s.Mum(10, 40, 104.5m, acilis: 104.5m);       // satış dolar
        s.Mum(10, 45, 106m);
        Assert.Single(s.Emirler);                    // ikinci kez satılmaz
        Assert.Equal(51, s.Durum.Pozisyonlar[Thy].Adet);
    }

    [Fact]
    public void Hedef_kapaliysa_yarim_satis_yok()
    {
        var s = Senaryo(StratejiAyarlari.Klasik);
        s.PozisyonKur(Thy, 100, 100m, stop: 98m);
        s.Mum(10, 30, 110m);
        Assert.DoesNotContain(s.Emirler, e => e.Neden.StartsWith("hedef"));
    }

    // ---- İz süren stop ----

    [Fact]
    public void Iz_suren_stop_1R_sonra_yukari_cekilir_asagi_inmez()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { IzSurenStopAtr = 2m });
        s.PozisyonKur(Thy, 100, 100m, stop: 98m);   // R = 2
        s.Mum(10, 30, 101.5m, atr: 0.5m);
        Assert.Equal(98m, s.Durum.Pozisyonlar[Thy].Stop);   // 1R'ye ulaşmadı
        s.Mum(10, 35, 103m, atr: 0.5m);                     // başaşa (100), sonra iz: 103 − 1 = 102
        Assert.Equal(102m, s.Durum.Pozisyonlar[Thy].Stop);
        Assert.NotNull(s.Son(RiskOlayiTuru.StopYukseldi));
        s.Mum(10, 40, 102.5m, atr: 0.2m);                   // en yüksek 103: 103 − 0,4 = 102,6 > kapanış: çekilmez
        Assert.Equal(102m, s.Durum.Pozisyonlar[Thy].Stop);
        s.Mum(10, 45, 102.8m, atr: 1m);                     // 103 − 2 = 101 < 102: aşağı inmez
        Assert.Equal(102m, s.Durum.Pozisyonlar[Thy].Stop);
        s.Mum(10, 50, 101.9m, atr: 1m);
        Assert.Contains(s.Emirler, e => e.Neden == "stop (R-10)");
    }

    [Fact]
    public void Iz_suren_stop_kapaliysa_yalniz_basabas()
    {
        var s = Senaryo(StratejiAyarlari.Klasik);
        s.PozisyonKur(Thy, 100, 100m, stop: 98m);
        s.Mum(10, 35, 105m, atr: 0.5m);
        Assert.Equal(100m, s.Durum.Pozisyonlar[Thy].Stop);
    }

    // ---- Günlük hedef ----

    [Fact]
    public void Gunluk_hedefe_ulasinca_alim_yok_kar_yarisina_dusunce_gun_kapanir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { GunlukHedef = 0.01m });
        s.PozisyonKur(Thy, 1000, 100m, stop: 97m);
        s.Mum(10, 15, 100m);
        s.Mum(10, 20, 101.1m);                                   // %1,1: hedef aşıldı
        Assert.True(s.Durum.GunHedefineUlasti);
        s.Mum(10, 25, 50m, IslemYonu.Al, stop: 49m, sembol: new Sembol("GARAN"));
        Assert.Equal("günlük hedefe ulaşıldı: kâr korunuyor, yeni alım yok", s.Ret);
        s.Mum(10, 30, 100.6m);                                   // %0,6: henüz yarı (%0,5) değil
        Assert.False(s.Durum.GunKapandi);
        s.Mum(10, 35, 100.5m);                                   // %0,5: gün kapanır
        Assert.True(s.Durum.GunKapandi);
        Assert.Equal("günlük hedef korundu", s.Durum.GunKapanisNedeni);
        Assert.Contains(s.Emirler, e => e.Yon == IslemYonu.Sat && e.Adet == 1000 && e.Neden == "günlük hedef koruması");
    }

    [Fact]
    public void Gunluk_hedef_ertesi_gun_sifirlanir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { GunlukHedef = 0.01m });
        s.Durum.GunHedefineUlasti = true;
        s.Durum.Gun = Gun1.AddDays(-1);
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 98m);
        Assert.False(s.Durum.GunHedefineUlasti);
        Assert.Single(s.Emirler);
    }

    // ---- Alım filtreleri ----

    [Fact]
    public void En_az_alim_puani_altinda_alim_reddedilir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { EnAzAlimPuani = 70m });
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 98m, puan: 65m);
        Assert.Equal("uyarı puanı 65 < en az alım puanı 70", s.Ret);
        s.Mum(10, 20, 100m, IslemYonu.Al, stop: 98m, puan: 70m);
        Assert.Single(s.Emirler);
    }

    [Theory]
    [InlineData(null, "günün ortalama fiyatı (VWAP) bilinmiyor")]
    [InlineData("100", "kapanış 100,00 günün ortalama fiyatının (VWAP 100,00) üstünde değil")]
    [InlineData("99,5", null)]
    public void Vwap_filtresi(string? vwap, string? ret)
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { VwapFiltresi = true });
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 98m, vwap: vwap is null ? null : decimal.Parse(vwap, System.Globalization.CultureInfo.GetCultureInfo("tr-TR")));
        Assert.Equal(ret, s.Ret);
        Assert.Equal(ret is null ? 1 : 0, s.Emirler.Count);
    }

    [Fact]
    public void Strateji_son_alim_saati()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { SonAlimSaati = new TimeOnly(16, 0) });
        s.Mum(15, 55, 100m, IslemYonu.Al, stop: 98m);              // karar mumun kapanışında: 16:00
        Assert.Equal("strateji son alım saati 16:00", s.Ret);
        s.Mum(15, 50, 100m, IslemYonu.Al, stop: 98m, sembol: new Sembol("GARAN"));   // 15:55'te karar
        Assert.Single(s.Emirler);
    }

    [Theory]
    [InlineData(AnalizUfku.Haftalik, null, null, "haftalık trend bilinmiyor (veri yetersiz)")]
    [InlineData(AnalizUfku.Haftalik, false, true, "haftalık trend yukarı değil")]
    [InlineData(AnalizUfku.Haftalik, true, false, null)]
    [InlineData(AnalizUfku.Aylik, true, null, "aylık trend bilinmiyor (veri yetersiz)")]
    [InlineData(AnalizUfku.Aylik, true, false, "aylık trend yukarı değil")]
    [InlineData(AnalizUfku.Aylik, false, true, null)]
    [InlineData(AnalizUfku.GunIci, false, false, null)]
    public void Analiz_ufku_trend_filtresi(AnalizUfku ufuk, bool? haftalik, bool? aylik, string? ret)
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { Ufuk = ufuk });
        s.Trend = new UstTrend(false, false, HaftalikYukari: haftalik, AylikYukari: aylik);
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 98m);
        Assert.Equal(ret, s.Ret);
    }

    [Fact]
    public void Ufuk_gun_ici_trendini_gevsetmez_saatlik_sat_yine_reddedilir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { Ufuk = AnalizUfku.Haftalik });
        s.Trend = new UstTrend(true, false, HaftalikYukari: true);
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 98m);
        Assert.Equal("üst dilim trendi SAT yönünde", s.Ret);
    }

    [Fact]
    public void Strateji_risk_kurallarini_gevsetmez_gunluk_sinir_yine_calisir()
    {
        var s = Senaryo(StratejiAyarlari.Varsayilan);
        s.PozisyonKur(Thy, 1000, 100m, stop: 90m);
        s.Mum(10, 15, 100m);
        s.Mum(10, 20, 94.9m);
        Assert.NotNull(s.Son(RiskOlayiTuru.GunlukSinir));
        Assert.True(s.Durum.GunKapandi);
    }

    // ---- Ayarlar ve seçim ----

    [Fact]
    public void Varsayilan_ve_klasik_gecerli_sinirlar_dogrulanir()
    {
        Assert.Null(StratejiAyarlari.Varsayilan.Dogrula());
        Assert.Null(StratejiAyarlari.Klasik.Dogrula());
        Assert.NotNull((StratejiAyarlari.Klasik with { EnAzAlimPuani = 50m }).Dogrula());
        Assert.NotNull((StratejiAyarlari.Klasik with { HedefR = 0.5m }).Dogrula());
        Assert.NotNull((StratejiAyarlari.Klasik with { IzSurenStopAtr = 0.1m }).Dogrula());
        Assert.NotNull((StratejiAyarlari.Klasik with { GunlukHedef = 0.2m }).Dogrula());
    }

    [Theory]
    [InlineData(null, null, AnalizUfku.GunIci, StratejiProfili.Gelismis)]
    [InlineData("haftalik", "klasik", AnalizUfku.Haftalik, StratejiProfili.Klasik)]
    [InlineData("aylik", "gelismis", AnalizUfku.Aylik, StratejiProfili.Gelismis)]
    public void Secim_kodlardan_cozulur(string? ufuk, string? profil, AnalizUfku u, StratejiProfili p)
    {
        var s = StratejiSecimi.Coz(ufuk, profil)!;
        Assert.Equal((u, p), (s.Ufuk, s.Profil));
        Assert.Equal(u, s.Ayarlar.Ufuk);
        Assert.Equal(p == StratejiProfili.Klasik ? TersSinyalCikisi.Her : StratejiAyarlari.Varsayilan.TersSinyal, s.Ayarlar.TersSinyal);
        Assert.Equal(ufuk ?? "gunici", StratejiSecimi.UfukKodu(s.Ufuk));
    }

    [Theory]
    [InlineData("yillik", null)]
    [InlineData(null, "agresif")]
    public void Secim_taninmayan_kodda_null(string? ufuk, string? profil) => Assert.Null(StratejiSecimi.Coz(ufuk, profil));
}

/// <summary>Haftalık ve aylık trend (T27): yalnız kapanmış dönemler, EMA kısa/uzun ve eğim.</summary>
public sealed class UzunVadeTrendiTestleri
{
    private static readonly Sembol S = new("THYAO");

    /// <summary>Hafta içi her gün bir günlük mum; kapanış gün sırasına göre <paramref name="fiyat"/>.</summary>
    private static List<Mum> Gunluk(DateOnly bas, int gun, Func<int, decimal> fiyat)
    {
        var l = new List<Mum>();
        var t = bas;
        for (var i = 0; l.Count < gun; t = t.AddDays(1))
        {
            if (t.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday) continue;
            var f = fiyat(i++);
            l.Add(new Mum(S, ZamanDilimi.BirGun, IstanbulSaati.Utc(t, TimeOnly.MinValue), f, f, f, f, 1000));
        }
        return l;
    }

    private static readonly DateTimeOffset An = IstanbulSaati.Utc(new DateOnly(2026, 12, 7), new TimeOnly(11, 0));

    [Fact]
    public void Yukselen_seride_haftalik_ve_aylik_yukari_dusende_degil()
    {
        var yukselen = Gunluk(new DateOnly(2025, 6, 2), 380, i => 50m + i * 0.1m);
        Assert.True(UzunVadeTrendi.Yukari(yukselen, An, UzunVade.Hafta));
        Assert.True(UzunVadeTrendi.Yukari(yukselen, An, UzunVade.Ay));
        var dusen = Gunluk(new DateOnly(2025, 6, 2), 380, i => 100m - i * 0.1m);
        Assert.False(UzunVadeTrendi.Yukari(dusen, An, UzunVade.Hafta));
        Assert.False(UzunVadeTrendi.Yukari(dusen, An, UzunVade.Ay));
    }

    [Fact]
    public void Veri_yetmezse_bilinmiyor()
    {
        var kisa = Gunluk(new DateOnly(2026, 6, 1), 100, i => 50m + i);   // ~21 hafta < 31, ~5 ay < 13
        Assert.Null(UzunVadeTrendi.Yukari(kisa, An, UzunVade.Hafta));
        Assert.Null(UzunVadeTrendi.Yukari(kisa, An, UzunVade.Ay));
    }

    [Fact]
    public void Icinde_bulunulan_hafta_ve_ay_kullanilmaz()
    {
        var mumlar = Gunluk(new DateOnly(2026, 11, 2), 25, i => 10m + i);    // 2 Kasım (pzt) – 4 Aralık (cum)
        var haftalik = UzunVadeTrendi.Kapanislar(mumlar, An, UzunVade.Hafta);  // An: 7 Aralık pazartesi
        Assert.Equal([14m, 19m, 24m, 29m, 34m], haftalik);                     // 5 kapanmış hafta, son cuma kapanışları
        var buHafta = UzunVadeTrendi.Kapanislar(mumlar, An.AddDays(-3), UzunVade.Hafta);  // 4 Aralık cuma: o hafta açık
        Assert.Equal(4, buHafta.Count);
        Assert.Equal([30m], UzunVadeTrendi.Kapanislar(mumlar, An, UzunVade.Ay));          // yalnız Kasım (Aralık açık)
        Assert.Equal(new DateOnly(2026, 11, 30), UzunVadeTrendi.Donem(new DateOnly(2026, 12, 6), UzunVade.Hafta));
    }
}
