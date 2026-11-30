namespace BitsOtoTrade.Analysis.Formasyonlar;

/// <summary>Dedektörlerin ortak ölçüleri ve güven puanı yardımcıları.</summary>
internal static class Olcu
{
    /// <summary>
    /// Değeri 0–1'e çevirir: <paramref name="esik"/>te 0, <paramref name="ideal"/>de 1, arası doğrusal.
    /// İdeal eşikten küçükse (daha küçük daha iyi) de çalışır.
    /// </summary>
    public static decimal Oran(decimal deger, decimal esik, decimal ideal)
    {
        if (esik == ideal) return deger >= ideal ? 1m : 0m;
        var o = (deger - esik) / (ideal - esik);
        return Math.Clamp(o, 0m, 1m);
    }

    /// <summary>
    /// Hacim teyidi: mumun hacmi önceki 20 mum ortalamasının 0,8 katında 0, 1,5 katında 1.
    /// Ortalama yoksa 0,5 (bilinmiyor; ne destekler ne çürütür).
    /// </summary>
    public static decimal HacimPuani(AnalizSerisi s, int i)
    {
        if (s.HacimOrt[i] is not { } ort || ort <= 0) return 0.5m;
        return Oran(s[i].Hacim / ort, 0.8m, 1.5m);
    }

    /// <summary>
    /// Önceki trend, formasyonun ilk mumundan bir önceki mum (p) üzerinde ölçülür. Al yönlü için düşüş:
    /// son 10 mumda kapanış en az 1,5 × ATR düşmüş ya da fiyat EMA 50 altında. Sat için tersi.
    /// Dönen değer bağlam puanıdır (0 = koşul yok); koşul yalnız EMA ile sağlanıyorsa 0,5, düşüş ne kadar güçlüyse 1'e kadar.
    /// </summary>
    public static decimal OncekiTrend(AnalizSerisi s, int p, Yon yon)
    {
        if (p < 10 || s.Atr[p] is not { } atr || atr <= 0) return 0m;
        var degisim = (s[p].Kapanis - s[p - 10].Kapanis) / atr;
        var hareket = yon == Yon.Al ? -degisim : degisim;
        var emaKosulu = s.Ema50[p] is { } ema && (yon == Yon.Al ? s[p].Kapanis < ema : s[p].Kapanis > ema);
        if (hareket >= 1.5m) return Math.Max(0.5m, Oran(hareket, 1.5m, 3m) * 0.5m + 0.5m);
        return emaKosulu ? 0.5m : 0m;
    }

    public static decimal Ort(params decimal[] degerler) => degerler.Average();
}
