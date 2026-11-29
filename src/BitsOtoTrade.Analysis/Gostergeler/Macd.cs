namespace BitsOtoTrade.Analysis.Gostergeler;

public sealed record MacdSonucu(decimal?[] Macd, decimal?[] Sinyal, decimal?[] Histogram);

/// <summary>
/// MACD = EMA(hızlı) − EMA(yavaş); sinyal = MACD çizgisinin EMA'sı; histogram = MACD − sinyal.
/// Varsayılan 12-26-9: MACD indeks 25'ten, sinyal ve histogram indeks 33'ten itibaren.
/// </summary>
public static class Macd
{
    public static MacdSonucu Hesapla(IReadOnlyList<decimal> kapanislar, int hizli = 12, int yavas = 26, int sinyal = 9)
    {
        ArgumentNullException.ThrowIfNull(kapanislar);
        if (hizli >= yavas)
            throw new ArgumentException("Hızlı periyot yavaştan küçük olmalı.", nameof(hizli));

        var emaHizli = Ema.Hesapla(kapanislar, hizli);
        var emaYavas = Ema.Hesapla(kapanislar, yavas);
        var macd = new decimal?[kapanislar.Count];
        for (var i = 0; i < macd.Length; i++)
            if (emaHizli[i] is { } h && emaYavas[i] is { } y) macd[i] = h - y;

        var sinyalSerisi = Ema.SeyrekSeridenHesapla(macd, sinyal);
        var histogram = new decimal?[macd.Length];
        for (var i = 0; i < macd.Length; i++)
            if (macd[i] is { } m && sinyalSerisi[i] is { } s) histogram[i] = m - s;

        return new MacdSonucu(macd, sinyalSerisi, histogram);
    }
}
