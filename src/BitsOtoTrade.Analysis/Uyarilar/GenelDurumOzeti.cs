using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Gostergeler;

namespace BitsOtoTrade.Analysis.Uyarilar;

public enum TrendYonu
{
    Belirsiz,
    Yukselis,
    Dusus,
    Yatay,
}

/// <summary>
/// Hissenin genel teknik durumu (G-05): trend, EMA konumu, RSI ve MACD durumu, hacim, son formasyonlar.
/// Değer ısınmadıysa null; ekranda "veri yetersiz" gösterilir.
/// </summary>
public sealed record GenelDurumOzeti(
    TrendYonu Trend,
    decimal Fiyat,
    decimal? Ema50,
    decimal? Ema100,
    decimal? Ema200,
    decimal? Rsi,
    bool? MacdSinyalUstunde,
    decimal? HacimKati,
    IReadOnlyList<FormasyonTespiti> SonFormasyonlar)
{
    public string RsiBolgesi => Rsi switch
    {
        null => "veri yetersiz",
        > 70 => "aşırı alım",
        < 30 => "aşırı satım",
        _ => "nötr",
    };

    /// <summary>Son mumdaki durum; son formasyonlar son 3 tespit (en yenisi sonda).</summary>
    public static GenelDurumOzeti Hesapla(AnalizSerisi s, FormasyonTarayici? tarayici = null)
    {
        if (s.Sayi == 0) throw new ArgumentException("Boş seri.", nameof(s));
        var i = s.Sayi - 1;
        var kapanislar = s.Mumlar.Select(m => m.Kapanis).ToList();
        var e50 = Deger(s.Ema50, i, 50);
        var e100 = Deger(Ema.Hesapla(kapanislar, 100), i, 100);
        var e200 = Deger(Ema.Hesapla(kapanislar, 200), i, 200);
        var rsi = Deger(Gostergeler.Rsi.Hesapla(kapanislar), i, Isinma.Rsi14);
        var hist = Deger(Macd.Hesapla(kapanislar).Histogram, i, Isinma.Macd);
        var hacim = Deger(s.HacimOrt, i, Isinma.HacimOrtalamasi20) is { } ort && ort > 0 ? s[i].Hacim / ort : (decimal?)null;
        var fiyat = s[i].Kapanis;
        var trend = (e50, e200) switch
        {
            ({ } a, { } b) when fiyat > b && a > b => TrendYonu.Yukselis,
            ({ } a, { } b) when fiyat < b && a < b => TrendYonu.Dusus,
            ({ }, { }) => TrendYonu.Yatay,
            _ => TrendYonu.Belirsiz,
        };
        var son = (tarayici ?? FormasyonTarayici.Tumu()).TumSeri(s).TakeLast(3).ToList();
        return new GenelDurumOzeti(trend, fiyat, e50, e100, e200, rsi, hist is { } h ? h > 0 : null, hacim, son);
    }

    private static decimal? Deger(decimal?[] seri, int i, int isinma) => Isinma.Isindi(seri, i, isinma) ? seri[i] : null;
}
