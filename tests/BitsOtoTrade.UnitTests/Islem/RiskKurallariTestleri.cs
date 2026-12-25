using BitsOtoTrade.Adapters.Simulation.Islem;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using static BitsOtoTrade.UnitTests.Islem.IslemSenaryosu;

namespace BitsOtoTrade.UnitTests.Islem;

/// <summary>R-01–R-15 ve otomatik işlem piyasa kuralları: her kural için geçer ve reddeder testi.</summary>
public sealed class RiskKurallariTestleri
{
    private static readonly RiskAyarlari Masrafsiz = RiskAyarlari.Varsayilan with { KomisyonOrani = 0, BorsaPayi = 0, KaymaAdimi = 0, Kayma = 0 };
    private static readonly Sembol Garan = new("GARAN");

    private static IslemSenaryosu AlimSonrasi(out BekleyenEmir emir)
    {
        var s = new IslemSenaryosu();
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 98m);
        emir = Assert.Single(s.Emirler);
        return s;
    }

    // ---- Örnek gün (analiz dokümanı, Risk ve para yönetimi) ----

    [Fact]
    public void Dokumandaki_ornek_gun_birebir()
    {
        var s = new IslemSenaryosu(100_000m, Masrafsiz);
        s.PozisyonKur(Thy, 1000, 100m, stop: 95m);
        s.Mum(10, 15, 100m);
        Assert.Equal(100_000m, s.Durum.GunBasiTutari);
        Assert.Equal(95_000m, s.Durum.GunBasiTutari * (1 - s.Ayar.GunlukKayipSiniri)); // günlük sınır

        s.Mum(10, 20, 103.2m);                                  // %3,2
        Assert.Equal(103_000m, s.Durum.KorumaCizgisi);
        s.Mum(10, 25, 104.8m);                                  // %4,8
        Assert.Equal(103_800m, s.Durum.KorumaCizgisi);
        s.Mum(10, 30, 105.0m);                                  // %5: yarısı satılır
        Assert.Equal(500, Assert.Single(s.Emirler, e => e.Neden.Contains("R-06")).Adet);
        s.Mum(10, 35, 105.0m, acilis: 105.0m);                  // kısmi satış dolar
        Assert.Equal(500, s.Durum.Pozisyonlar[Thy].Adet);
        s.Mum(10, 40, 107.2m);                                  // 52.500 + 500 × 107,2 = 106.100: %6,1
        Assert.Equal(52_500m + 500 * 107.2m, s.Durum.Deger(s.Ayar));
        Assert.Equal(0.061m, s.Durum.GunKari(s.Ayar));
        Assert.Equal(105_100m, s.Durum.KorumaCizgisi);
        s.Mum(10, 45, 105.2m);                                  // tutar 105.100'e geriler
        Assert.Equal(105_100m, s.Durum.Deger(s.Ayar));
        Assert.NotNull(s.Son(RiskOlayiTuru.KorumaTetiklendi));
        Assert.True(s.Durum.GunKapandi);
        Assert.Equal(0.051m, s.Durum.GunKari(s.Ayar));
        Assert.Contains(s.Emirler, e => e.Yon == IslemYonu.Sat && e.Adet == 500 && e.Neden.Contains("R-05"));
    }

    [Fact]
    public void Ornek_gun_zirve_120bin_ise_toplam_sinir_102bin()
    {
        var s = new IslemSenaryosu(100_000m, Masrafsiz);
        s.Durum.Zirve = 120_000m;
        s.Durum.Nakit = 2_000m; // gün başı 2.000 + 1.000 × 100,1 = 102.100: sınırın üstünde
        s.PozisyonKur(Thy, 1000, 0.01m, stop: 0.01m);
        s.Durum.Pozisyonlar[Thy].SonFiyat = 100.1m;
        s.Durum.Nakit = 2_000m;
        s.Mum(10, 15, 100.1m);
        Assert.Null(s.Son(RiskOlayiTuru.ToplamSinir));
        s.Mum(10, 20, 100.0m);                                  // 102.000
        Assert.Equal(102_000m, s.Durum.Deger(s.Ayar));
        Assert.NotNull(s.Son(RiskOlayiTuru.ToplamSinir));
    }

    // ---- R-01 / R-02 / R-11 boyutlandırma ----

    [Fact]
    public void R02_alim_orani_ile_boyutlanir_ve_limit_yuzde_0_2_ustte_asagi_yuvarlanir()
    {
        AlimSonrasi(out var e);
        Assert.Equal(100.2m, e.LimitFiyat);                     // R-14
        Assert.Equal((long)Math.Floor(25_000m / 100.2m), e.Adet); // 249: oran sınırı riskten küçük
        Assert.Equal(98m, e.Stop);
    }

    [Fact]
    public void R02_alim_orani_yoksa_alim_yok()
    {
        var s = new IslemSenaryosu { AlimOrani = null };
        s.Mum(10, 15, 100m, IslemYonu.Al);
        Assert.Empty(s.Emirler);
        Assert.Contains("alım oranı", s.Ret);
    }

    [Fact]
    public void R11_islem_basi_risk_yuzde_1_ile_sinirlanir()
    {
        var s = new IslemSenaryosu { AlimOrani = 1m };
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 98m);
        var e = Assert.Single(s.Emirler);
        Assert.Equal((long)Math.Floor(1_000m / (100.2m - 98m)), e.Adet); // 454
        Assert.True(e.Adet * (e.LimitFiyat!.Value - e.Stop) <= 1_000m);
    }

    [Fact]
    public void R01_yalniz_yatirim_tutari_kullanilir_hesaptaki_fazlasina_dokunulmaz()
    {
        var s = new IslemSenaryosu(10_000m) { AlimOrani = 1m };
        s.Durum.Nakit = 1_000_000m; // hesapta daha fazlası olsa bile
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 99.9m);
        var e = Assert.Single(s.Emirler);
        Assert.True(e.Adet * e.LimitFiyat!.Value <= 10_000m, $"{e.Adet} lot yatırım tutarını aşıyor");
    }

    [Fact]
    public void R02_gunluk_sinira_kalan_pay_alimi_kucultur()
    {
        var s = new IslemSenaryosu { AlimOrani = 1m };
        s.Mum(10, 15, 100m);
        s.Durum.Nakit -= 4_800m;                                // gün içi %4,8 zarar: sınıra 200 ₺ kaldı
        s.Mum(10, 20, 100m, IslemYonu.Al, stop: 98m);
        var e = Assert.Single(s.Emirler);
        Assert.True(e.Adet * (e.LimitFiyat!.Value - e.Stop) < 200m, $"{e.Adet} lot stop olursa günlük sınırı aşar");
    }

    // ---- R-03 günlük, R-04 toplam ----

    [Fact]
    public void R03_gunluk_yuzde_5_kayipta_her_sey_satilir_ve_gun_kapanir()
    {
        var s = new IslemSenaryosu(100_000m, Masrafsiz);
        s.PozisyonKur(Thy, 1000, 100m, stop: 50m);
        s.Mum(10, 15, 100m);
        s.Mum(10, 20, 95.1m);
        Assert.Null(s.Son(RiskOlayiTuru.GunlukSinir));
        s.Mum(10, 25, 95.0m);
        Assert.NotNull(s.Son(RiskOlayiTuru.GunlukSinir));
        Assert.Contains(s.Emirler, e => e.Yon == IslemYonu.Sat && e.Adet == 1000);
        s.Mum(10, 30, 95m, IslemYonu.Al, sembol: Garan);
        Assert.Contains("gün kapandı", s.Ret);
        Assert.False(s.Durum.Durduruldu);
    }

    [Fact]
    public void R04_toplam_sinirda_bot_durur_ertesi_gun_de_alim_yok_yeniden_baslatinca_zirve_esitlenir()
    {
        var s = new IslemSenaryosu(100_000m, Masrafsiz);
        s.PozisyonKur(Thy, 1000, 100m, stop: 50m);
        s.Durum.Zirve = 110_000m;
        s.Mum(10, 15, 100m);
        s.Mum(10, 25, 93.5m);                                   // 110.000 × 0,85 = 93.500; günlük sınır da aşıldı ama önce toplam
        Assert.NotNull(s.Son(RiskOlayiTuru.ToplamSinir));
        Assert.Null(s.Son(RiskOlayiTuru.GunlukSinir));
        Assert.True(s.Durum.Durduruldu);
        s.Mum(10, 30, 93.5m, acilis: 93.5m);                    // satış dolar

        s.Gun = Gun1.AddDays(1);
        s.Mum(10, 15, 94m, IslemYonu.Al);
        Assert.Contains("durduruldu", s.Ret);

        var olay = s.Motor.YenidenBaslat(s.Durum, IstanbulSaati.Utc(s.Gun, new TimeOnly(10, 21)));
        Assert.False(s.Durum.Durduruldu);
        Assert.Equal(s.Durum.Deger(s.Ayar), s.Durum.Zirve);
        Assert.Contains("ertesi işlem günü", olay.Aciklama);
        s.Mum(10, 25, 94m, IslemYonu.Al);                        // K-034: aynı gün alım yok
        Assert.Contains("gün kapandı", s.Ret);
        Assert.DoesNotContain(s.Emirler, e => e.Yon == IslemYonu.Al);
        s.Gun = Gun1.AddDays(2);                                  // ertesi işlem günü açılır
        s.Mum(10, 15, 94m, IslemYonu.Al);
        Assert.Single(s.Emirler, e => e.Yon == IslemYonu.Al);
    }

    [Fact]
    public void Gunluk_sonuc_en_yuksek_en_dusuk_ve_sinir_olayinda_sarkma_kaydedilir()
    {
        var s = new IslemSenaryosu(100_000m, Masrafsiz);
        s.PozisyonKur(Thy, 1000, 100m, stop: 50m);
        s.Mum(10, 15, 100m);
        s.Mum(10, 20, 102m);
        s.Mum(10, 25, 94.5m);                                     // 94.500 < 95.000: günlük sınır, 500 ₺ sarkma
        var g = s.Durum.GunlukSonuc(s.Ayar)!;
        Assert.Equal((100_000m, 102_000m, 94_500m), (g.GunBasi, g.EnYuksek, g.EnDusuk));
        var olay = s.Son(RiskOlayiTuru.GunlukSinir)!;
        Assert.Equal((94_500m, 95_000m), (olay.Tutar!.Value, olay.Sinir!.Value));
        s.Gun = Gun1.AddDays(1);
        s.Mum(10, 15, 94.5m, acilis: 94.5m);                      // yeni gün: en yüksek/düşük gün başından başlar
        Assert.Equal((s.Durum.GunBasiTutari, s.Durum.GunBasiTutari), (s.Durum.GunIciEnYuksek, s.Durum.GunIciEnDusuk));
    }

    [Fact]
    public void R04_durdurulmamis_bot_yeniden_baslatilamaz()
    {
        var s = new IslemSenaryosu();
        Assert.Throws<InvalidOperationException>(() => s.Motor.YenidenBaslat(s.Durum, DateTimeOffset.UtcNow));
    }

    // ---- R-05 / R-06 ----

    [Fact]
    public void R05_esik_altinda_koruma_yok_ve_cizgi_asagi_inmez()
    {
        var s = new IslemSenaryosu(100_000m, Masrafsiz);
        s.PozisyonKur(Thy, 1000, 100m, stop: 90m);
        s.Mum(10, 15, 100m);
        s.Mum(10, 20, 102.9m);
        Assert.Null(s.Durum.KorumaCizgisi);
        s.Mum(10, 25, 104.5m);
        Assert.Equal(103_500m, s.Durum.KorumaCizgisi);
        s.Mum(10, 30, 103.6m);
        Assert.Equal(103_500m, s.Durum.KorumaCizgisi);          // yalnız yukarı
        Assert.False(s.Durum.GunKapandi);
    }

    [Fact]
    public void R06_kismi_kar_alma_gunde_bir_kez()
    {
        var s = new IslemSenaryosu(100_000m, Masrafsiz);
        s.PozisyonKur(Thy, 1001, 100m, stop: 90m);
        s.Mum(10, 15, 100m);
        s.Mum(10, 20, 104.9m);
        Assert.Null(s.Son(RiskOlayiTuru.KismiKarAlma));
        s.Mum(10, 25, 105.5m);
        Assert.Equal(500, Assert.Single(s.Emirler).Adet);        // aşağı yuvarlanır
        s.Mum(10, 30, 106m, acilis: 106m);
        s.Mum(10, 35, 108m);
        Assert.Single(s.Olaylar, o => o.Tur == RiskOlayiTuru.KismiKarAlma);
    }

    // ---- R-07 ----

    [Fact]
    public void R07_aciga_satis_yok_sat_uyarisi_pozisyon_yoksa_emir_vermez()
    {
        var s = new IslemSenaryosu();
        s.Mum(10, 15, 100m, IslemYonu.Sat);
        Assert.Empty(s.Emirler);
        Assert.Throws<InvalidOperationException>(() => s.Motor.Gerceklesti(s.Durum,
            new Gerceklesme(Guid.NewGuid(), Thy, IslemYonu.Sat, 1, 100m, 0, DateTimeOffset.UtcNow, "x", null)));
    }

    [Fact]
    public void Sat_uyarisi_eldeki_payi_kapatir_gecikmis_uyari_kapatmaz()
    {
        var s = new IslemSenaryosu();
        s.PozisyonKur(Thy, 100, 100m, stop: 90m);
        s.Mum(10, 15, 100m, IslemYonu.Sat, gecikmis: true);
        Assert.Empty(s.Emirler);
        s.Mum(10, 20, 100m, IslemYonu.Sat);
        Assert.Equal(100, Assert.Single(s.Emirler).Adet);
    }

    // ---- R-08 / R-14 sanal aracı kurum ----

    [Fact]
    public void R08_R14_alim_sonraki_mumda_kayma_ve_komisyonla_dolar()
    {
        var s = AlimSonrasi(out var e);
        s.Mum(10, 20, 100.1m, acilis: 100m);
        var d = Assert.Single(s.Dolumlar);
        Assert.Equal(100.1m, d.Fiyat);                          // T28: açılış 100 + 1 fiyat adımı (0,1) = 100,1 (limit 100,2 altında)
        Assert.Equal(249, d.Adet);
        Assert.Equal(Math.Round(d.Adet * 100.1m * 0.001075m, 2), d.Komisyon); // binde 1 × 1,05 BSMV + yüz binde 2,5 borsa payı
        Assert.Equal(100_000m - d.Adet * 100.1m - d.Komisyon, s.Durum.Nakit);
        Assert.Equal(98m, s.Durum.Pozisyonlar[Thy].Stop);
        Assert.Empty(s.Durum.Bekleyenler);
    }

    [Fact]
    public void R14_limit_dolmazsa_2_mum_sonra_iptal()
    {
        var s = AlimSonrasi(out _);
        s.Mum(10, 20, 101m, acilis: 101m, dusuk: 100.3m);
        Assert.Single(s.Durum.Bekleyenler);
        s.Mum(10, 25, 101m, acilis: 101m, dusuk: 100.3m);
        Assert.Empty(s.Durum.Bekleyenler);
        Assert.NotNull(s.Son(RiskOlayiTuru.EmirIptal));
        Assert.Empty(s.Dolumlar);
    }

    [Fact]
    public void Siralama_surekli_islem_degilse_emir_dolmaz()
    {
        var s = AlimSonrasi(out _);
        s.Sira = SiraDurumu.DevreKesici;
        s.Mum(10, 20, 100m);
        Assert.Empty(s.Dolumlar);
    }

    [Fact]
    public void Satis_taban_altinda_dolmaz_fiyat_adimina_yuvarlanir()
    {
        var s = new IslemSenaryosu();
        s.PozisyonKur(Thy, 100, 100m, stop: 99m);
        s.Limit = new FiyatLimiti(90m, 110m);
        s.Mum(10, 15, 98.5m);                                   // stop
        s.Mum(10, 20, 90.5m, acilis: 90m);                       // tabanda açıldı, sonra taban üstünde işlem gördü
        Assert.Equal(90m, Assert.Single(s.Dolumlar).Fiyat);     // 90 × 0,999 = 89,91 → tabanda
        Assert.True(FiyatAdimi.GecerliMi(s.Dolumlar[0].Fiyat));
    }

    [Fact]
    public void Tabanda_kilitli_payda_stop_dolmaz_kilit_acilinca_dolar()
    {
        var s = new IslemSenaryosu();
        s.PozisyonKur(Thy, 100, 100m, stop: 99m);
        s.Limit = new FiyatLimiti(90m, 110m);
        s.Mum(10, 15, 98.5m);                                   // stop
        s.Mum(10, 20, 90m, acilis: 90m, dusuk: 90m);            // mum boyunca tabanda: alıcı yok
        s.Mum(10, 25, 90m, acilis: 90m, dusuk: 90m);
        Assert.Empty(s.Dolumlar);
        Assert.Equal(100, s.Durum.Pozisyonlar[Thy].Adet);       // zarar gerçekçi büyür, pozisyon kapanmış sayılmaz
        s.Mum(10, 30, 91m, acilis: 90.5m);
        Assert.True(Assert.Single(s.Dolumlar).Fiyat <= 90.5m);
    }

    [Fact]
    public void Tavanda_kilitli_payda_alim_dolmaz()
    {
        var kurum = new SanalAraciKurum(RiskAyarlari.Varsayilan);
        var an = IstanbulSaati.Utc(IslemSenaryosu.Gun1, new TimeOnly(10, 15));
        var durum = HesapDurumu.Yeni(Guid.NewGuid(), 10_000m);
        durum.Bekleyenler.Add(new BekleyenEmir { IstemciEmirKimligi = Guid.NewGuid(), Sembol = Thy, Yon = IslemYonu.Al, Adet = 10, LimitFiyat = 110m, Stop = 105m, Verilis = an, Neden = "AL uyarısı" });
        Mum M(decimal dusuk) => new(Thy, ZamanDilimi.BesDakika, an, 110m, 110m, dusuk, 110m, 1000);
        Assert.Empty(kurum.Doldur(durum, M(110m), SiraDurumu.SurekliIslem, new FiyatLimiti(90m, 110m)));
        Assert.Single(kurum.Doldur(durum, M(109.5m), SiraDurumu.SurekliIslem, new FiyatLimiti(90m, 110m)));
    }

    // ---- R-09 ----

    [Fact]
    public void R09_ayni_gun_yeniden_baslatmada_gun_basi_ve_koruma_sifirlanmaz()
    {
        var s = new IslemSenaryosu(100_000m, Masrafsiz);
        s.PozisyonKur(Thy, 1000, 100m, stop: 90m);
        s.Mum(10, 15, 100m);
        s.Mum(10, 20, 104m);
        var koruma = s.Durum.KorumaCizgisi;
        // Aynı gün içinde yeni mum (yeniden başlatmada durum kayıttan aynen kurulur): gün başı ve koruma korunur.
        s.Mum(10, 25, 104m);
        Assert.Equal(koruma, s.Durum.KorumaCizgisi);
        Assert.Equal(100_000m, s.Durum.GunBasiTutari);
        Assert.DoesNotContain(s.Olaylar.Skip(1), o => o.Tur == RiskOlayiTuru.GunBasladi);
    }

    // ---- R-10 ----

    [Fact]
    public void R10_stopta_satilir_ve_ayni_gun_yeniden_girilmez()
    {
        var s = new IslemSenaryosu();
        s.PozisyonKur(Thy, 100, 100m, stop: 98m);
        s.Mum(10, 15, 98.1m);
        Assert.Empty(s.Emirler);
        s.Mum(10, 20, 98m);
        Assert.NotNull(s.Son(RiskOlayiTuru.StopTetiklendi));
        Assert.Contains("stop (R-10)", s.Son(RiskOlayiTuru.SatisEmri)!.Aciklama);
        s.Mum(10, 25, 98m, acilis: 98m);
        Assert.Empty(s.Durum.Pozisyonlar);
        s.Mum(10, 30, 99m, IslemYonu.Al);
        Assert.Contains("stop oldu", s.Ret);
    }

    [Fact]
    public void R10_kar_1R_olunca_stop_basabasa_cekilir()
    {
        var s = new IslemSenaryosu();
        s.PozisyonKur(Thy, 100, 100m, stop: 98m);
        s.Mum(10, 15, 101.9m);
        Assert.Equal(98m, s.Durum.Pozisyonlar[Thy].Stop);
        s.Mum(10, 20, 102m);
        Assert.Equal(100m, s.Durum.Pozisyonlar[Thy].Stop);
        s.Mum(10, 25, 99.9m);
        Assert.NotNull(s.Son(RiskOlayiTuru.StopTetiklendi));
    }

    [Fact]
    public void R10_stop_limit_fiyatindan_en_fazla_yuzde_3_uzakta()
    {
        var s = new IslemSenaryosu { AlimOrani = 1m };
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 97m);          // kapanışa göre %3; limit 100,20'ye göre %3,19 olurdu
        var e = Assert.Single(s.Emirler);
        Assert.Equal(97.20m, e.Stop);                           // 100,20 × 0,97 = 97,194 → adıma yukarı 97,20
        Assert.True((e.LimitFiyat!.Value - e.Stop) / e.LimitFiyat.Value <= 0.03m);
        Assert.Equal((long)Math.Floor(1_000m / (100.2m - 97.2m)), e.Adet);

        var dar = new IslemSenaryosu { AlimOrani = 1m };
        dar.Mum(10, 15, 100m, IslemYonu.Al, stop: 98.5m);       // zaten dar stop değişmez
        Assert.Equal(98.5m, Assert.Single(dar.Emirler).Stop);
    }

    // ---- K-032 açık risk tavanı ----

    [Fact]
    public void K032_acik_risk_yuzde_3_doluysa_alim_reddedilir()
    {
        var s = new IslemSenaryosu { AlimOrani = 0.2m };
        foreach (var k in new[] { "ASELS", "BIMAS", "KCHOL" }) s.PozisyonKur(new Sembol(k), 1000, 10m, 9m); // her biri 1.000 ₺ = %1
        Assert.Equal(3_000m, IslemMotoru.AcikRisk(s.Durum));
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 98m);
        Assert.Empty(s.Emirler);
        Assert.Contains("açık risk tavanı", s.Ret);
    }

    [Fact]
    public void K032_tavana_sigmayan_alim_kuculur()
    {
        var s = new IslemSenaryosu { AlimOrani = 1m };
        s.PozisyonKur(new Sembol("ASELS"), 1000, 10m, 9m);       // %1
        s.PozisyonKur(new Sembol("BIMAS"), 1500, 10m, 9m);       // %1,5 → kalan 500 ₺
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 98m);
        var e = Assert.Single(s.Emirler);
        Assert.Equal((long)Math.Floor(500m / (100.2m - 98m)), e.Adet);   // 227 (risk sınırı 454 olurdu)
        Assert.True(IslemMotoru.AcikRisk(s.Durum) <= 3_000m);
    }

    [Fact]
    public void K032_basabasa_cekilen_pozisyon_ve_bekleyen_alim_dogru_sayilir()
    {
        var s = new IslemSenaryosu { AlimOrani = 0.2m };
        foreach (var k in new[] { "ASELS", "BIMAS", "KCHOL" }) s.PozisyonKur(new Sembol(k), 1000, 10m, 9m);
        s.Durum.Pozisyonlar[new Sembol("KCHOL")].Stop = 10m;      // başaş: riski 0
        Assert.Equal(2_000m, IslemMotoru.AcikRisk(s.Durum));
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 98m);
        var e = Assert.Single(s.Emirler);                          // yer açıldı
        Assert.Equal(2_000m + e.Adet * (e.LimitFiyat!.Value - e.Stop), IslemMotoru.AcikRisk(s.Durum)); // bekleyen alım da sayılır
    }

    // ---- K-033 durdurma seçenekleri ----

    [Fact]
    public void K033_alimi_durdur_pozisyon_korunur_stop_ve_gun_sonu_calisir_alim_acilinca_devam()
    {
        var s = new IslemSenaryosu();
        s.PozisyonKur(Thy, 100, 100m, stop: 98m);
        s.Mum(10, 10, 100m, IslemYonu.Al, sembol: Garan);         // bekleyen alım
        Assert.Single(s.Durum.Bekleyenler);
        s.Motor.AlimiDurdur(s.Durum, DateTimeOffset.UtcNow);
        Assert.Empty(s.Durum.Bekleyenler);                         // bekleyen alım iptal
        s.Mum(10, 20, 100m, IslemYonu.Al, sembol: new Sembol("ASELS"));
        Assert.Contains("kullanıcı yeni alımı durdurdu", s.Ret);
        s.Mum(10, 25, 97.9m);                                      // stop çalışır
        Assert.NotNull(s.Son(RiskOlayiTuru.StopTetiklendi));
        s.Motor.AlimiAc(s.Durum, DateTimeOffset.UtcNow);
        s.Mum(10, 30, 100m, IslemYonu.Al, sembol: new Sembol("ASELS"));
        Assert.Contains(s.Emirler, e => e.Yon == IslemYonu.Al && e.Sembol == new Sembol("ASELS"));
        Assert.Throws<InvalidOperationException>(() => s.Motor.AlimiAc(s.Durum, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void K033_hepsini_sat_ve_durdur_sonraki_mumda_satar_alim_yok_bitince_tamam()
    {
        var s = new IslemSenaryosu();
        s.PozisyonKur(Thy, 100, 100m, stop: 90m);
        s.PozisyonKur(Garan, 50, 50m, stop: 45m);
        s.Motor.HepsiniSatVeDurdur(s.Durum, DateTimeOffset.UtcNow);
        Assert.False(s.Durum.KapatmaTamam);
        s.Mum(10, 15, 101m, IslemYonu.Al);                        // THYAO mumu: satış emri, alım yok
        Assert.Contains("pozisyonlar satılıyor", s.Ret);
        Assert.Equal(2, s.Emirler.Count(e => e.Yon == IslemYonu.Sat));
        s.Mum(10, 20, 101m, acilis: 101m);                         // THYAO satışı dolar
        s.Mum(10, 20, 51m, sembol: Garan, acilis: 51m);            // GARAN satışı dolar
        Assert.True(s.Durum.KapatmaTamam);
        Assert.Equal(2, s.Emirler.Count(e => e.Yon == IslemYonu.Sat)); // satış tekrar verilmedi
    }

    // ---- R-12 / R-13 ----

    [Fact]
    public void R12_en_cok_4_pozisyon()
    {
        var s = new IslemSenaryosu { AlimOrani = 0.1m };
        foreach (var k in new[] { "ASELS", "BIMAS", "KCHOL" }) s.PozisyonKur(new Sembol(k), 10, 100m, 95m);
        s.Mum(10, 15, 100m, IslemYonu.Al);
        Assert.Single(s.Emirler);
        s.Mum(10, 20, 100m, IslemYonu.Al, sembol: Garan);
        Assert.Contains("en çok 4", s.Ret);
    }

    [Fact]
    public void R12_acik_pozisyon_toplami_yatirim_tutarini_asamaz()
    {
        var s = new IslemSenaryosu { AlimOrani = 1m };
        s.PozisyonKur(Garan, 990, 100m, 99.5m);                 // 99.000 açık; stop yakın: açık risk %0,5 (K-032'ye takılmaz)
        s.Mum(10, 15, 100m, IslemYonu.Al, stop: 99.5m);
        var e = Assert.Single(s.Emirler);
        Assert.True(99_000m + e.Adet * e.LimitFiyat!.Value <= 100_000m);
    }

    [Fact]
    public void R13_gunde_en_cok_10_alim()
    {
        var s = new IslemSenaryosu { AlimOrani = 0.01m };
        s.Durum.BugunAlim = 9;
        s.Mum(10, 15, 100m);
        s.Durum.BugunAlim = 9; // gün başı sıfırladı; 9. alımdan sonrası
        s.Mum(10, 20, 100m, IslemYonu.Al);
        Assert.Single(s.Emirler);
        s.Mum(10, 25, 100m, IslemYonu.Al, sembol: Garan);
        Assert.Contains("en çok 10", s.Ret);
    }

    [Fact]
    public void Olay_metinleri_sunucu_dilinden_bagimsiz_turkce_sayi_bicimiyle_yazilir()
    {
        var onceki = System.Globalization.CultureInfo.CurrentCulture;
        try
        {
            System.Globalization.CultureInfo.CurrentCulture = System.Globalization.CultureInfo.GetCultureInfo("en-US");
            var s = new IslemSenaryosu(100_000m, Masrafsiz);
            s.Mum(10, 15, 100m);
            Assert.Contains("100.000,00", s.Son(RiskOlayiTuru.GunBasladi)!.Aciklama);
        }
        finally { System.Globalization.CultureInfo.CurrentCulture = onceki; }
    }

    // ---- R-15 ----

    [Fact]
    public void R15_para_cekme_zirveyi_ve_gun_basini_ayni_miktarda_dusurur()
    {
        var s = new IslemSenaryosu(120_000m);
        s.Mum(10, 15, 100m);
        s.Motor.ParaHareketi(s.Durum, -20_000m, DateTimeOffset.UtcNow);
        Assert.Equal(100_000m, s.Durum.Zirve);
        Assert.Equal(100_000m, s.Durum.GunBasiTutari);
        Assert.Equal(100_000m, s.Durum.YatirimTutari);
        s.Mum(10, 20, 100m);
        Assert.Null(s.Son(RiskOlayiTuru.GunlukSinir));          // çekim zarar sayılmadı
    }

    [Fact]
    public void R15_nakitten_fazla_cekilemez()
    {
        var s = new IslemSenaryosu(1_000m);
        Assert.Throws<InvalidOperationException>(() => s.Motor.ParaHareketi(s.Durum, -1_001m, DateTimeOffset.UtcNow));
    }

    [Fact]
    public void R15_cekme_yatirim_tutarini_alt_sinirin_altina_indiremez()
    {
        var s = new IslemSenaryosu(100_000m);
        s.Durum.Nakit = 150_000m;                               // kârla nakit yatırım tutarından fazla
        var hata = Assert.Throws<InvalidOperationException>(() => s.Motor.ParaHareketi(s.Durum, -120_000m, DateTimeOffset.UtcNow));
        Assert.Contains("1.000", hata.Message);
        Assert.Equal(100_000m, s.Durum.YatirimTutari);          // durum değişmedi
        s.Motor.ParaHareketi(s.Durum, -99_000m, DateTimeOffset.UtcNow);
        Assert.Equal(1_000m, s.Durum.YatirimTutari);
    }

    // ---- Piyasa kuralları (G-16, K-024) ----

    [Theory]
    [InlineData(10, 5, false)]   // mum 10:10'da kapanır
    [InlineData(10, 10, true)]   // 10:15
    [InlineData(17, 20, true)]   // 17:25
    [InlineData(17, 25, false)]  // 17:30
    public void Alim_saati_10_15_ile_17_30_arasi_karar_mum_kapanisinda(int saat, int dakika, bool alir)
    {
        var s = new IslemSenaryosu();
        s.Mum(saat, dakika, 100m, IslemYonu.Al);
        Assert.Equal(alir, s.Emirler.Count == 1);
        if (!alir) Assert.Contains("alım saati", s.Ret);
    }

    [Fact]
    public void Gun_sonu_17_45_te_pozisyonlar_kapatilir_yarim_gunde_12_15()
    {
        var s = new IslemSenaryosu();
        s.PozisyonKur(Thy, 100, 100m, 90m);
        s.Mum(17, 35, 100m);
        Assert.Empty(s.Emirler);
        s.Mum(17, 40, 100m);                                    // kapanış 17:45
        Assert.NotNull(s.Son(RiskOlayiTuru.GunSonuKapatma));
        Assert.Single(s.Emirler);

        var y = new IslemSenaryosu { Tur = SeansGunuTuru.YarimGun };
        y.PozisyonKur(Thy, 100, 100m, 90m);
        y.Mum(12, 5, 100m);
        Assert.Empty(y.Emirler);
        y.Mum(12, 10, 100m);                                    // kapanış 12:15
        Assert.NotNull(y.Son(RiskOlayiTuru.GunSonuKapatma));
    }

    [Fact]
    public void Yarim_gunde_son_alim_12_00()
    {
        var s = new IslemSenaryosu { Tur = SeansGunuTuru.YarimGun };
        s.Mum(11, 50, 100m, IslemYonu.Al);                      // 11:55 kapanış
        Assert.Single(s.Emirler);
        s.Mum(11, 55, 100m, IslemYonu.Al, sembol: Garan);
        Assert.Contains("alım saati", s.Ret);
    }

    [Theory]
    [InlineData(SiraDurumu.DevreKesici)]
    [InlineData(SiraDurumu.Durduruldu)]
    [InlineData(SiraDurumu.Bilinmiyor)]
    [InlineData(SiraDurumu.TekFiyatSeansi)]
    public void Devre_kesici_ve_durdurmada_alim_yok(SiraDurumu sira)
    {
        var s = new IslemSenaryosu { Sira = sira };
        s.Mum(10, 15, 100m, IslemYonu.Al);
        Assert.Contains("sıra durumu", s.Ret);
        Assert.Empty(s.Emirler);
    }

    [Theory]
    [InlineData(Pazar.YildizPazar, true)]
    [InlineData(Pazar.AnaPazar, true)]
    [InlineData(Pazar.AltPazar, false)]
    [InlineData(Pazar.YakinIzlemePazari, false)]
    [InlineData(Pazar.PiyasaOncesiIslemPlatformu, false)]
    public void Otomatik_alim_yalniz_yildiz_ve_ana_pazarda(Pazar pazar, bool alir)
    {
        var s = new IslemSenaryosu { Pazar = pazar };
        s.Mum(10, 15, 100m, IslemYonu.Al);
        Assert.Equal(alir, s.Emirler.Count == 1);
    }

    [Fact]
    public void Tedbirli_paya_alim_yok()
    {
        var s = new IslemSenaryosu { Tedbir = PayTedbiri.BrutTakas };
        s.Mum(10, 15, 100m, IslemYonu.Al);
        Assert.Contains("tedbirli", s.Ret);
    }

    [Fact]
    public void Dusuk_likidite_ve_bilinmeyen_likiditede_alim_yok()
    {
        var s = new IslemSenaryosu { Likidite = 24_999_999m };
        s.Mum(10, 15, 100m, IslemYonu.Al);
        Assert.Contains("düşük likidite", s.Ret);
        var b = new IslemSenaryosu { Likidite = null };
        b.Mum(10, 15, 100m, IslemYonu.Al);
        Assert.Contains("likidite bilgisi yok", b.Ret);
        var g = new IslemSenaryosu { Likidite = 25_000_000m };
        g.Mum(10, 15, 100m, IslemYonu.Al);
        Assert.Single(g.Emirler);
    }

    [Fact]
    public void Tavana_yuzde_1den_yakinsa_alim_yok()
    {
        var s = new IslemSenaryosu { Limit = new FiyatLimiti(90m, 110m) };
        s.Mum(10, 15, 109m, IslemYonu.Al);
        Assert.Contains("tavana", s.Ret);
        var g = new IslemSenaryosu { Limit = new FiyatLimiti(90m, 110m) };
        g.Mum(10, 15, 108m, IslemYonu.Al);
        Assert.Single(g.Emirler);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public void Ust_dilim_sat_yonundeyse_alim_yok(bool saatlik, bool gunluk)
    {
        var s = new IslemSenaryosu { Trend = new UstTrend(saatlik, gunluk) };
        s.Mum(10, 15, 100m, IslemYonu.Al);
        Assert.Contains("üst dilim", s.Ret);
    }

    [Fact]
    public void Ust_dilim_trendi_bilinmiyorsa_alim_yok()
    {
        var s = new IslemSenaryosu { Trend = new UstTrend(false, false, Bilinmiyor: true) };
        s.Mum(10, 15, 100m, IslemYonu.Al);
        Assert.Contains("bilinmiyor", s.Ret);
    }

    [Fact]
    public void Gecikmis_al_uyarisi_islem_baslatmaz()
    {
        var s = new IslemSenaryosu();
        s.Mum(10, 15, 100m, IslemYonu.Al, gecikmis: true);
        Assert.Empty(s.Emirler);
    }

    [Fact]
    public void Ayni_payda_bekleyen_emir_varken_ikinci_alim_yok()
    {
        var s = AlimSonrasi(out _);
        s.Mum(10, 20, 101m, IslemYonu.Al, acilis: 101m, dusuk: 100.5m);
        Assert.Contains("bekleyen emir", s.Ret);
    }

    [Fact]
    public void Yeni_gunde_gun_basi_kilitler_ve_sayaclar_sifirlanir()
    {
        var s = new IslemSenaryosu(100_000m, Masrafsiz);
        s.PozisyonKur(Thy, 1000, 100m, 50m);
        s.Mum(10, 15, 100m);
        s.Mum(10, 20, 94m);                                     // günlük sınır
        s.Mum(10, 25, 94m, acilis: 94m);
        Assert.True(s.Durum.GunKapandi);
        s.Gun = Gun1.AddDays(1);
        s.Mum(10, 15, 94m, IslemYonu.Al, sembol: Garan);
        Assert.False(s.Durum.GunKapandi);
        Assert.Equal(94_000m, s.Durum.GunBasiTutari);
        Assert.Single(s.Emirler, e => e.Yon == IslemYonu.Al);
    }
}
