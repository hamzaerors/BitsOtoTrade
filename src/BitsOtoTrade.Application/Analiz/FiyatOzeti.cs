using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Application.Analiz;

/// <summary>İzleme listesi satırı için son fiyat ve önceki işlem gününün kapanışına göre değişim (P3-1).</summary>
public static class FiyatOzeti
{
    /// <summary>
    /// <paramref name="mumlar"/> zaman sıralı 5 dakikalık mumlardır. Son fiyat son mumun kapanışı; önceki kapanış, son mumun
    /// İstanbul günü öncesindeki son mumun kapanışıdır. Önceki gün okunan aralıkta yoksa değişim boştur (tahmin edilmez).
    /// </summary>
    public static (decimal? SonFiyat, decimal? Degisim) Hesapla(IReadOnlyList<Mum> mumlar)
    {
        if (mumlar.Count == 0) return (null, null);
        var son = mumlar[^1];
        var bugun = DateOnly.FromDateTime(IstanbulSaati.YereleCevir(son.Baslangic).DateTime);
        for (var i = mumlar.Count - 2; i >= 0; i--)
            if (DateOnly.FromDateTime(IstanbulSaati.YereleCevir(mumlar[i].Baslangic).DateTime) < bugun)
                return (son.Kapanis, Math.Round(son.Kapanis / mumlar[i].Kapanis - 1, 6));
        return (son.Kapanis, null);
    }

    /// <summary>Bir seans en çok ~105 beş dakikalık mumdur; önceki günün kapanışını bulmak için bu kadar mum okunur.</summary>
    public const int OkunacakMum = 130;
}
