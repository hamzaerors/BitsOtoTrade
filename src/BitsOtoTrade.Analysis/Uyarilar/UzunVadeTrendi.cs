using BitsOtoTrade.Analysis.Gostergeler;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Analysis.Uyarilar;

public enum UzunVade
{
    Hafta,
    Ay,
}

/// <summary>
/// Haftalık ve aylık trend (PRJ-0004 T27, analiz ufku). Günlük mumlardan KAPANMIŞ haftalık (pazartesi başlangıçlı) ya da aylık mumlar
/// üretilir; içinde bulunulan hafta/ay kullanılmaz (bitmemiş mum). Yukarı trend: son kapanış kısa EMA'nın üstünde, kısa EMA uzun
/// EMA'nın üstünde ve kısa EMA yükseliyor. Haftalık 10/30 hafta, aylık 6/12 ay. Veri yetmezse null (bilinmiyor; alım yapılmaz).
/// </summary>
public static class UzunVadeTrendi
{
    public static (int Kisa, int Uzun) Periyotlar(UzunVade v) => v == UzunVade.Hafta ? (10, 30) : (6, 12);

    /// <summary><paramref name="an"/> anında kapanmış haftalık/aylık mumların kapanışları (eskiden yeniye).</summary>
    public static IReadOnlyList<decimal> Kapanislar(IEnumerable<Mum> gunluk, DateTimeOffset an, UzunVade v)
    {
        var bugun = IstanbulSaati.TarihVeSaat(an).Tarih;
        var buDonem = Donem(bugun, v);
        return [.. gunluk.Where(m => m.Dilim == ZamanDilimi.BirGun)
            .Select(m => (Tarih: IstanbulSaati.TarihVeSaat(m.Baslangic).Tarih, m.Baslangic, m.Kapanis))
            .Where(x => Donem(x.Tarih, v) < buDonem)
            .GroupBy(x => Donem(x.Tarih, v))
            .OrderBy(g => g.Key)
            .Select(g => g.OrderBy(x => x.Baslangic).Last().Kapanis)];
    }

    public static bool? Yukari(IEnumerable<Mum> gunluk, DateTimeOffset an, UzunVade v)
    {
        var k = Kapanislar(gunluk, an, v);
        var (kisa, uzun) = Periyotlar(v);
        if (k.Count < uzun + 1) return null;
        var (ek, eu) = (Ema.Hesapla(k, kisa), Ema.Hesapla(k, uzun));
        var n = k.Count - 1;
        return k[n] > ek[n]!.Value && ek[n]!.Value > eu[n]!.Value && ek[n]!.Value >= ek[n - 1]!.Value;
    }

    /// <summary>Haftanın pazartesisi ya da ayın ilk günü.</summary>
    public static DateOnly Donem(DateOnly t, UzunVade v) =>
        v == UzunVade.Hafta ? t.AddDays(-(((int)t.DayOfWeek + 6) % 7)) : new DateOnly(t.Year, t.Month, 1);
}
