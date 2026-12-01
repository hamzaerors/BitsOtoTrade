using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Raporlar;

/// <summary>K-031 başarı kapısı: bilinen sayılarla.</summary>
public sealed class BasariKapisiTestleri
{
    private static readonly RiskAyarlari Risk = RiskAyarlari.Varsayilan;   // komisyon %0,05, kayma %0,1
    private static readonly DateOnly Gun = new(2026, 12, 1);

    private static SonuclanmisUyari U(decimal r, decimal riskOrani = 0.02m, ZamanDilimi dilim = ZamanDilimi.BesDakika) =>
        new("THYAO", dilim, Yon.Al, 70, [], new UyariSonucu(r > 0 ? UyariSonucTuru.Hedef : UyariSonucTuru.Stop, DateTimeOffset.UtcNow, 0, r), riskOrani);

    private static GunlukSonuc G(int i, decimal basi, decimal yuksek, decimal dusuk, decimal zirve = 0) =>
        new(Gun.AddDays(i), basi, basi, yuksek, dusuk, zirve == 0 ? yuksek : zirve);

    [Fact]
    public void Maliyet_riske_gore_R_den_dusulur()
    {
        // Gidiş-dönüş 2 × (0,0005 + 0,001) = %0,3; risk %2 → 0,15 R.
        Assert.Equal(1.85m, BasariKapisi.NetR(U(2m), Risk));
        Assert.Equal(-1.15m, BasariKapisi.NetR(U(-1m), Risk));
        Assert.Equal(-1.3m, BasariKapisi.NetR(U(-1m, 0.01m), Risk));     // dar stopta maliyet daha ağır
    }

    [Fact]
    public void Guven_araligi_ornek_standart_sapmayla()
    {
        // Ortalama 0,2; örneklem ss = √(0,2/3) = 0,2582; alt = 0,2 − 1,96 × 0,2582 / 2 = −0,0530
        var (ort, alt) = BasariKapisi.GuvenAraligi([0.5m, 0.1m, 0.3m, -0.1m], 1.96m);
        Assert.Equal(0.2m, ort);
        Assert.Equal(-0.053m, Math.Round(alt, 3));
    }

    [Fact]
    public void En_buyuk_dusus_gunler_arasi_zirveden_dibe()
    {
        var gunler = new[] { G(0, 100_000m, 103_000m, 99_000m), G(1, 101_000m, 102_000m, 95_000m), G(2, 96_000m, 104_000m, 100_000m) };
        Assert.Equal(0.0777m, BasariKapisi.EnBuyukDusus(gunler));    // (103.000 − 95.000) / 103.000
    }

    [Fact]
    public void Ihlal_yuzde_0_5_sarkma_payindan_fazlasi()
    {
        var a = BasariKapisiAyarlari.Varsayilan;
        // Günlük sınır 95.000; pay ile 94.525.
        Assert.Equal(0, BasariKapisi.Ihlaller([G(0, 100_000m, 100_000m, 94_600m)], Risk, a));
        Assert.Equal(1, BasariKapisi.Ihlaller([G(0, 100_000m, 100_000m, 94_500m)], Risk, a));
        // Toplam sınır: zirve 120.000 → 102.000; pay ile 101.490.
        Assert.Equal(1, BasariKapisi.Ihlaller([G(0, 105_000m, 105_000m, 101_400m, zirve: 120_000m)], Risk, a));
    }

    [Fact]
    public void Kapi_gecer_kalir_ya_da_veri_yetersiz()
    {
        var yeterli = Enumerable.Range(0, 200).Select(i => U(i % 2 == 0 ? 2m : -1m)).ToList();   // net ort = (1,85 − 1,15)/2 = 0,35 R
        var gunler = Enumerable.Range(0, 20).Select(i => G(i, 100_000m, 101_000m, 99_500m)).ToList();
        var gecti = BasariKapisi.Hesapla(yeterli, gunler, Risk);
        Assert.Equal(KriterDurumu.Gecti, gecti.Genel);
        Assert.All(gecti.Kriterler, k => Assert.Equal(KriterDurumu.Gecti, k.Durum));

        var az = BasariKapisi.Hesapla(yeterli.Take(150).ToList(), gunler.Take(5).ToList(), Risk);
        Assert.Equal(KriterDurumu.VeriYetersiz, az.Genel);

        var kotu = Enumerable.Range(0, 200).Select(i => U(i % 3 == 0 ? 2m : -1m)).ToList();     // net ort ≈ −0,15 R
        Assert.Equal(KriterDurumu.Kaldi, BasariKapisi.Hesapla(kotu, gunler, Risk).Kriterler.Single(k => k.Kod == "beklenen-deger").Durum);

        var dusus = gunler.Take(5).Append(G(5, 100_000m, 100_000m, 91_000m)).ToList();          // %9: az günde de kalır
        Assert.Equal(KriterDurumu.Kaldi, BasariKapisi.Hesapla(yeterli, dusus, Risk).Kriterler.Single(k => k.Kod == "dusus").Durum);

        var saatlik = Enumerable.Range(0, 300).Select(_ => U(2m, dilim: ZamanDilimi.BirSaat)).ToList();
        Assert.Equal("0", BasariKapisi.Hesapla(saatlik, gunler, Risk).Kriterler.Single(k => k.Kod == "uyari-sayisi").Deger); // yalnız 5 dk sayılır
    }
}
