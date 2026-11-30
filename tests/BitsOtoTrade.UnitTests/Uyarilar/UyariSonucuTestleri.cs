using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.Uyarilar;

/// <summary>G-19: bilinen fiyat dizileriyle uyarı sonucu ve rapor ölçüleri.</summary>
public sealed class UyariSonucuTestleri
{
    private static readonly DateOnly Gun = new(2026, 12, 1);
    private static readonly Sembol S = new("THYAO");
    private static DateTimeOffset T(int i, DateOnly? g = null) => IstanbulSaati.Utc(g ?? Gun, new TimeOnly(10, 0)).AddMinutes(5 * i);
    private static Mum M(int i, decimal yuksek, decimal dusuk, decimal kapanis, DateOnly? g = null, ZamanDilimi dilim = ZamanDilimi.BesDakika) =>
        new(S, dilim, dilim == ZamanDilimi.BirSaat ? IstanbulSaati.Utc(g ?? Gun, new TimeOnly(10, 0)).AddHours(i) : T(i, g),
            Math.Clamp(kapanis, dusuk, yuksek), yuksek, dusuk, kapanis, 100);

    private static UyariSonucu? Al(IReadOnlyList<Mum> m, bool gunKapandi = false, ZamanDilimi d = ZamanDilimi.BesDakika) =>
        UyariSonuclandirici.Degerlendir(Yon.Al, 100m, 98m, 104m, d == ZamanDilimi.BirSaat ? IstanbulSaati.Utc(Gun, new TimeOnly(10, 0)) : T(0), d, m, gunKapandi);

    [Fact]
    public void Al_once_hedefe_ulasirsa_hedef_2R()
    {
        var s = Al([M(0, 120m, 90m, 100m), M(1, 101.5m, 99m, 101m), M(2, 104.1m, 100.5m, 103m), M(3, 103m, 97m, 97m)])!;
        Assert.Equal(UyariSonucTuru.Hedef, s.Tur);
        Assert.Equal((0.04m, 2m), (s.Getiri, s.RKati));
        Assert.Equal(T(3), s.Zaman);                            // hedefe değen mumun kapanışı
    }

    [Fact]
    public void Al_once_stopa_ulasirsa_stop_eksi_1R_ayni_mumda_ikisi_stop_sayilir()
    {
        var stop = Al([M(1, 101m, 97.9m, 98.5m), M(2, 105m, 99m, 104m)])!;
        Assert.Equal((UyariSonucTuru.Stop, -0.02m, -1m, false), (stop.Tur, stop.Getiri, stop.RKati, stop.AyniMumdaIkisi));
        var ikisi = Al([M(1, 104.5m, 97.5m, 100m)])!;
        Assert.Equal(UyariSonucTuru.Stop, ikisi.Tur);
        Assert.True(ikisi.AyniMumdaIkisi);
    }

    [Fact]
    public void Sat_yonunde_hedef_asagida()
    {
        var s = UyariSonuclandirici.Degerlendir(Yon.Sat, 100m, 102m, 96m, T(0), ZamanDilimi.BesDakika, [M(1, 101m, 95.9m, 96.5m)], false)!;
        Assert.Equal((UyariSonucTuru.Hedef, 0.04m, 2m), (s.Tur, s.Getiri, s.RKati));
    }

    [Fact]
    public void Bes_dakika_gun_kapanmadan_acik_kalir_kapaninca_son_kapanistan_suresi_dolar_ertesi_gun_sayilmaz()
    {
        var mumlar = new[] { M(1, 101m, 99m, 100.5m), M(2, 101m, 99.5m, 101m), M(0, 110m, 90m, 110m, Gun.AddDays(1)) };
        Assert.Null(Al(mumlar.Take(2).ToList()));
        var s = Al(mumlar)!;                                     // ertesi günün mumu var: gün kapanmış demektir
        Assert.Equal(UyariSonucTuru.SureDoldu, s.Tur);
        Assert.Equal((0.01m, 0.5m), (s.Getiri, s.RKati));        // 101 kapanış: +%1, (101−100)/2 = 0,5R
        Assert.Equal(UyariSonucTuru.SureDoldu, Al(mumlar.Take(2).ToList(), gunKapandi: true)!.Tur);
    }

    [Fact]
    public void Saatlik_40_mumda_sonuclanmazsa_suresi_dolar()
    {
        var mumlar = Enumerable.Range(1, 41).Select(i => M(i, 101m, 99m, 100m + i % 2, dilim: ZamanDilimi.BirSaat)).ToList();
        Assert.Null(Al(mumlar.Take(39).ToList(), d: ZamanDilimi.BirSaat));
        var s = Al(mumlar, d: ZamanDilimi.BirSaat)!;
        Assert.Equal(UyariSonucTuru.SureDoldu, s.Tur);
        Assert.Equal(mumlar[39].Baslangic.AddHours(1), s.Zaman); // 40. mum; 41. sayılmaz
    }

    [Fact]
    public void Uyari_mumu_ve_oncesi_sayilmaz()
    {
        Assert.Null(Al([M(-1, 110m, 90m, 100m), M(0, 110m, 90m, 100m)]));
    }

    [Fact]
    public void Rapor_isabet_ortalama_getiri_beklenen_deger_ve_gruplar()
    {
        static SonuclanmisUyari U(string s, decimal puan, UyariSonucTuru tur, decimal getiri, decimal r, params string[] tetik) =>
            new(s, ZamanDilimi.BesDakika, Yon.Al, puan, tetik, new UyariSonucu(tur, T(1), getiri, r));
        var satirlar = UyariBasariRaporu.Hesapla([
            U("THYAO", 72, UyariSonucTuru.Hedef, 0.04m, 2m, "MACD", "Kırılım"),
            U("THYAO", 65, UyariSonucTuru.Stop, -0.02m, -1m, "MACD"),
            U("GARAN", 91, UyariSonucTuru.Stop, -0.01m, -1m, "Kırılım"),
            U("GARAN", 83, UyariSonucTuru.SureDoldu, 0.005m, 0.5m, "RSI"),
        ]);
        var genel = satirlar.Single(x => x.Grup == "genel");
        Assert.Equal((4, 1, 2, 1), (genel.Adet, genel.Hedef, genel.Stop, genel.SureDoldu));
        Assert.Equal(0.3333m, genel.Isabet);
        Assert.Equal(0.00375m, genel.OrtalamaGetiri);            // (0,04 − 0,02 − 0,01 + 0,005) / 4
        Assert.Equal(0.125m, genel.BeklenenDegerR);              // (2 − 1 − 1 + 0,5) / 4
        Assert.Equal(0.5m, satirlar.Single(x => x.Grup == "hisse" && x.Deger == "THYAO").Isabet);
        Assert.Equal(2, satirlar.Single(x => x.Grup == "tetik" && x.Deger == "MACD").Adet);
        Assert.Equal(2, satirlar.Single(x => x.Grup == "tetik" && x.Deger == "Kırılım").Adet);
        Assert.Null(satirlar.Single(x => x.Grup == "tetik" && x.Deger == "RSI").Isabet); // yalnız süresi dolan: isabet tanımsız
        Assert.Equal(["60–69", "70–79", "80–89", "90–100"], satirlar.Where(x => x.Grup == "puan").Select(x => x.Deger));
        Assert.Empty(UyariBasariRaporu.Hesapla([]));
    }
}
