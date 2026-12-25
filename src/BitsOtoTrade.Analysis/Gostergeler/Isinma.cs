namespace BitsOtoTrade.Analysis.Gostergeler;

/// <summary>
/// Bir göstergenin uyarı puanına girebilmesi için gereken en az mum sayısı (analiz dokümanı, "Uyarı kuralının
/// ayrıntıları"). Değer matematiksel olarak daha erken hesaplanabilir; ama başlangıç değerinin etkisi
/// sönmeden puan verilmez. Bu süre dolmadıysa bileşen "veri yetersiz" sayılır.
/// </summary>
public static class Isinma
{
    public static int Ema(int periyot) => periyot;

    public const int Rsi14 = 50;
    public const int Macd = 60;
    public const int Atr14 = 15;

    /// <summary>ADX 28. mumda hesaplanır; başlangıç etkisi sönsün diye 50 mum beklenir.</summary>
    public const int Adx14 = 50;

    /// <summary>Tetik mumundan önceki 20 mum + tetik mumunun kendisi.</summary>
    public const int HacimOrtalamasi20 = 21;

    /// <summary>Seride <paramref name="indeks"/> konumundaki değer ısınmış mı (en az <paramref name="gereken"/> mum var ve değer hesaplanmış).</summary>
    public static bool Isindi(decimal?[] seri, int indeks, int gereken) =>
        indeks >= 0 && indeks < seri.Length && indeks + 1 >= gereken && seri[indeks].HasValue;
}
