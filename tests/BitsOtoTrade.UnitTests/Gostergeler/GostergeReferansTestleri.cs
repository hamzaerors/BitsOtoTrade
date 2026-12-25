using BitsOtoTrade.Analysis.Gostergeler;

namespace BitsOtoTrade.UnitTests.Gostergeler;

/// <summary>
/// Göstergeler bağımsız bir uygulamayla (TA-Lib) karşılaştırılır. Tolerans 1e-6: TA-Lib double, biz decimal
/// kullanıyoruz; fark yuvarlamadan gelir. Değerin başladığı indeks de aynı olmalı (erken değer üretilmez).
/// </summary>
public sealed class GostergeReferansTestleri
{
    private const decimal Tolerans = 0.000001m;
    private static readonly ReferansVeri Veri = ReferansVeri.Yukle();

    [Theory]
    [InlineData(50, "ema50")]
    [InlineData(100, "ema100")]
    [InlineData(200, "ema200")]
    public void Ema_referansla_eslesir(int periyot, string kolon) =>
        Karsilastir(Ema.Hesapla(Veri.Kapanislar, periyot), Veri.Kolonlar[kolon], kolon);

    [Fact]
    public void Rsi14_referansla_eslesir() =>
        Karsilastir(Rsi.Hesapla(Veri.Kapanislar), Veri.Kolonlar["rsi14"], "rsi14");

    [Fact]
    public void Atr14_referansla_eslesir() =>
        Karsilastir(Atr.Hesapla(Veri.Mumlar), Veri.Kolonlar["atr14"], "atr14");

    [Fact]
    public void Adx14_ve_yon_cizgileri_referansla_eslesir()
    {
        var sonuc = Adx.Hesapla(Veri.Mumlar);
        Karsilastir(sonuc.Adx, Veri.Kolonlar["adx14"], "adx14");
        Karsilastir(sonuc.ArtiDi, Veri.Kolonlar["arti_di14"], "arti_di14");
        Karsilastir(sonuc.EksiDi, Veri.Kolonlar["eksi_di14"], "eksi_di14");
    }

    [Fact]
    public void Macd_12_26_9_referansla_eslesir()
    {
        var sonuc = Macd.Hesapla(Veri.Kapanislar);
        Karsilastir(sonuc.Macd, Veri.Kolonlar["macd"], "macd");
        Karsilastir(sonuc.Sinyal, Veri.Kolonlar["sinyal"], "sinyal");
        Karsilastir(sonuc.Histogram, Veri.Kolonlar["histogram"], "histogram");
    }

    [Fact]
    public void Hacim_ortalamasi_referansla_eslesir() =>
        Karsilastir(HacimOrtalamasi.Hesapla(Veri.Hacimler), Veri.Kolonlar["hacim_ort20"], "hacim_ort20");

    private static void Karsilastir(decimal?[] bizim, decimal?[] referans, string ad)
    {
        Assert.Equal(referans.Length, bizim.Length);
        var dolu = 0;
        for (var i = 0; i < referans.Length; i++)
        {
            Assert.True(referans[i].HasValue == bizim[i].HasValue,
                $"{ad}[{i}]: değerin başladığı indeks farklı (referans {referans[i]}, bizim {bizim[i]})");
            if (referans[i] is not { } r) continue;
            dolu++;
            var fark = Math.Abs(r - bizim[i]!.Value);
            Assert.True(fark <= Tolerans, $"{ad}[{i}]: referans {r}, bizim {bizim[i]}, fark {fark}");
        }
        Assert.True(dolu > 50, $"{ad}: karşılaştırılan değer çok az ({dolu})");
    }
}
