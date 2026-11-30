using BitsOtoTrade.Analysis.Gostergeler;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Uyarilar;

/// <summary>
/// Üst dilimin (5 dk için 1 saat, 1 saat için günlük) SON KAPANMIŞ mumundaki durum. Henüz kapanmamış üst dilim mumu
/// kullanılmaz; kapanmış mum yoksa ya da göstergeler ısınmadıysa <see cref="Bilinmiyor"/>.
/// </summary>
public sealed record UstDilimDurumu(bool FiyatEma200Ustunde, bool Ema50Ema200Ustunde, bool MacdSinyalUstunde, bool Bilinmiyor = false)
{
    public static UstDilimDurumu Yok { get; } = new(false, false, false, Bilinmiyor: true);

    /// <summary>
    /// Trend bileşeni en az 10 (fiyat EMA 200 üstü ya da EMA 50 > EMA 200) ve MACD sinyal üstünde → al yönünde uyumlu.
    /// </summary>
    public bool Uyumlu(Formasyonlar.Yon yon) => !Bilinmiyor && (yon == Formasyonlar.Yon.Al
        ? (FiyatEma200Ustunde || Ema50Ema200Ustunde) && MacdSinyalUstunde
        : (!FiyatEma200Ustunde || !Ema50Ema200Ustunde) && !MacdSinyalUstunde);

    /// <summary>
    /// <paramref name="ust"/> serisinde, <paramref name="an"/> anına kadar KAPANMIŞ son mumun durumu.
    /// Gün içi üst dilimde mum başlangıç + süre ≤ an ise kapanmıştır; günlükte yalnız önceki günlerin mumları.
    /// </summary>
    public static UstDilimDurumu Hesapla(IReadOnlyList<Mum> ust, DateTimeOffset an)
    {
        if (ust.Count == 0) return Yok;
        var gunluk = ust[0].Dilim == ZamanDilimi.BirGun;
        var anGunu = Domain.Seans.IstanbulSaati.TarihVeSaat(an).Tarih;
        var son = -1;
        for (var j = ust.Count - 1; j >= 0; j--)
        {
            var kapandi = gunluk
                ? Domain.Seans.IstanbulSaati.TarihVeSaat(ust[j].Baslangic).Tarih < anGunu
                : ust[j].Baslangic + ust[j].Dilim.GunIciSure() <= an;
            if (kapandi) { son = j; break; }
        }
        if (son < 0) return Yok;

        var kapanislar = ust.Take(son + 1).Select(m => m.Kapanis).ToList();
        var ema50 = Ema.Hesapla(kapanislar, 50);
        var ema200 = Ema.Hesapla(kapanislar, 200);
        var macd = Macd.Hesapla(kapanislar);
        if (!Isinma.Isindi(ema200, son, 200) || !Isinma.Isindi(macd.Histogram, son, Isinma.Macd)) return Yok;
        return new UstDilimDurumu(kapanislar[son] > ema200[son]!.Value, ema50[son]!.Value > ema200[son]!.Value, macd.Histogram[son]!.Value > 0);
    }
}
