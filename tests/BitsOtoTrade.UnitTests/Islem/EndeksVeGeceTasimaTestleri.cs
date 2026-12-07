using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Islem;

/// <summary>PRJ-0004 T28: BIST 100 filtresi ve gece taşıma (seçimli; risk kuralları aynen çalışır).</summary>
public sealed class EndeksVeGeceTasimaTestleri
{
    private static readonly RiskAyarlari Masrafsiz = RiskAyarlari.Varsayilan with { KomisyonOrani = 0, BorsaPayi = 0, KaymaAdimi = 0, Kayma = 0 };
    private static readonly Sembol Thy = IslemSenaryosu.Thy;
    private static readonly Sembol Garan = new("GARAN");

    private static IslemSenaryosu Senaryo(StratejiAyarlari s) => new(ayar: Masrafsiz, strateji: s);

    [Fact]
    public void Endeks_verisi_yoksa_alim_yapilmaz()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { Endeks = EndeksFiltresi.GunDegisimi });
        s.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        Assert.Equal("BIST 100 verisi yok (endeks filtresi)", s.Ret);
        Assert.Empty(s.Emirler);
    }

    [Fact]
    public void Endeks_bugun_eksideyse_alim_yok_artidaysa_alim()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { Endeks = EndeksFiltresi.GunDegisimi });
        s.Endeks = new EndeksDurumu(Son: 9_900m, Ema20: null, OncekiKapanis: 10_000m, GunlukYukari: null);
        s.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        Assert.StartsWith("BIST 100 bugün eksi", s.Ret);
        s.Endeks = new EndeksDurumu(10_050m, null, 10_000m, null);
        s.Mum(11, 5, 100m, IslemYonu.Al, stop: 98m);
        Assert.NotNull(s.Son(RiskOlayiTuru.AlimEmri));
    }

    [Fact]
    public void Endeks_momentum_ortalamanin_altinda_alim_yok()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { Endeks = EndeksFiltresi.GunIciMomentum });
        s.Endeks = new EndeksDurumu(10_000m, Ema20: 10_010m, OncekiKapanis: 9_000m, GunlukYukari: true);
        s.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        Assert.Contains("EMA 20", s.Ret);
        Assert.Empty(s.Emirler);
    }

    [Fact]
    public void Endeks_gunluk_trend_yukari_degilse_alim_yok()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { Endeks = EndeksFiltresi.GunlukTrend });
        s.Endeks = new EndeksDurumu(10_000m, 9_000m, 9_000m, GunlukYukari: false);
        s.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        Assert.Equal("BIST 100 günlük trendi yukarı değil", s.Ret);
    }

    [Fact]
    public void Gece_tasimada_gun_sonu_pozisyon_satilmaz_ertesi_gun_suruyor()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { GeceTasima = true, Tasima = TasimaKosulu.Hepsi });
        s.PozisyonKur(Thy, 100, 100m, 98m);
        s.Mum(10, 30, 100m);
        s.Mum(17, 40, 99m);                                     // zararda da olsa (Hepsi) taşınır
        Assert.DoesNotContain(s.Emirler, e => e.Yon == IslemYonu.Sat);
        Assert.Contains("THYAO ertesi güne taşınıyor", s.Son(RiskOlayiTuru.GeceTasima)!.Aciklama);
        Assert.True(s.Durum.GunKapandi);                        // o gün yeni alım yok

        s.Gun = s.Gun.AddDays(1);
        s.Mum(10, 30, 99.5m);
        Assert.Equal(1, s.Durum.Pozisyonlar[Thy].TasinanGun);
        Assert.False(s.Durum.GunKapandi);
        Assert.Equal(99.5m * 100 + s.Durum.Nakit, s.Durum.GunBasiTutari + 50m); // gün başı önceki kapanışla (99), bugün 99,5
    }

    [Fact]
    public void Gece_tasimada_ertesi_gun_stop_calisir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { GeceTasima = true, Tasima = TasimaKosulu.Hepsi });
        s.PozisyonKur(Thy, 100, 100m, 98m);
        s.Mum(17, 40, 100.5m);
        s.Gun = s.Gun.AddDays(1);
        s.Mum(10, 30, 97.5m, acilis: 97m);                     // açılış boşluğu: stopun altında
        Assert.Contains(s.Emirler, e => e.Yon == IslemYonu.Sat && e.Neden == "stop (R-10)");
        s.Mum(10, 35, 97.4m, acilis: 97.4m);
        Assert.Equal(97.4m, s.Dolumlar.Single(d => d.Yon == IslemYonu.Sat).Fiyat); // stop fiyatı garanti değil: açılıştan dolar
    }

    [Fact]
    public void Kardakiler_kosulunda_zarardaki_pozisyon_gun_sonunda_satilir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { GeceTasima = true, Tasima = TasimaKosulu.Kardakiler });
        s.PozisyonKur(Thy, 100, 100m, 97m);
        s.PozisyonKur(Garan, 100, 50m, 49m);
        s.Mum(17, 30, 99m);                                     // THYAO zararda (karar anı mum kapanışı: 17:35)
        s.Mum(17, 30, 51m, sembol: Garan);                      // GARAN kârda
        s.Mum(17, 40, 99m);                                     // 17:45 kapanışı: gün sonu kararı
        var satis = Assert.Single(s.Emirler, e => e.Yon == IslemYonu.Sat && e.Sembol == Thy);
        Assert.Equal("gün sonu (zararda, taşınmaz)", satis.Neden);
        Assert.DoesNotContain(s.Emirler, e => e.Sembol == Garan);
        Assert.Contains("GARAN ertesi güne taşınıyor", s.Son(RiskOlayiTuru.GeceTasima)!.Aciklama);
    }

    [Fact]
    public void En_cok_tasima_gununu_dolduran_pozisyon_satilir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { GeceTasima = true, Tasima = TasimaKosulu.Hepsi, EnCokTasimaGunu = 2 });
        s.PozisyonKur(Thy, 100, 100m, 97m);
        s.Durum.Pozisyonlar[Thy].TasinanGun = 2;
        s.Mum(17, 40, 101m);
        var satis = Assert.Single(s.Emirler, e => e.Yon == IslemYonu.Sat);
        Assert.Equal("gün sonu (en çok 2 gün taşındı)", satis.Neden);
    }

    [Fact]
    public void Gece_tasima_kapaliyken_gun_sonunda_hepsi_satilir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik);
        s.PozisyonKur(Thy, 100, 100m, 97m);
        s.Mum(17, 40, 101m);
        Assert.Contains(s.Emirler, e => e.Yon == IslemYonu.Sat && e.Neden == "gün sonu");
        Assert.Null(s.Son(RiskOlayiTuru.GeceTasima));
    }

    [Fact]
    public void Gece_tasimada_gunluk_kayip_siniri_tasinan_pozisyona_da_uygulanir()
    {
        var s = Senaryo(StratejiAyarlari.Klasik with { GeceTasima = true, Tasima = TasimaKosulu.Hepsi });
        s.PozisyonKur(Thy, 900, 100m, 97m);                     // 90.000 ₺ pozisyon
        s.Mum(17, 40, 100m);
        s.Gun = s.Gun.AddDays(1);
        s.Mum(10, 5, 94m, acilis: 94m);                        // −5.400 ₺ > gün başının %5'i
        Assert.NotNull(s.Son(RiskOlayiTuru.GunlukSinir));
        Assert.Contains(s.Emirler, e => e.Yon == IslemYonu.Sat && e.Neden == "günlük kayıp sınırı (R-03)");
    }

    [Fact]
    public void Secim_bist_ve_gece_yalniz_gelismiste_uygulanir()
    {
        Assert.Equal(EndeksFiltresi.GunDegisimi, StratejiSecimi.Varsayilan.Ayarlar.Endeks);
        Assert.False(StratejiSecimi.Varsayilan.Ayarlar.GeceTasima);
        Assert.Equal(EndeksFiltresi.Kapali, (StratejiSecimi.Varsayilan with { BistFiltresi = false }).Ayarlar.Endeks);
        var gece = (StratejiSecimi.Varsayilan with { GeceTasima = true }).Ayarlar;
        Assert.Equal((true, TasimaKosulu.Hepsi, 10, 3m, 6m, (decimal?)null), (gece.GeceTasima, gece.Tasima, gece.EnCokTasimaGunu, gece.HedefR, gece.IzSurenStopAtr, gece.GunlukHedef));
        var klasik = new StratejiSecimi(AnalizUfku.Haftalik, StratejiProfili.Klasik, BistFiltresi: true, GeceTasima: true).Ayarlar;
        Assert.Equal(StratejiAyarlari.Klasik with { Ufuk = AnalizUfku.Haftalik }, klasik);
        Assert.Null(gece.Dogrula());
        Assert.NotNull((gece with { EnCokTasimaGunu = 0 }).Dogrula());
    }
}
