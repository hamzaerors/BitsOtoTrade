using BitsOtoTrade.Analysis.Gostergeler;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Analysis.Uyarilar;

/// <summary>Seçimli modüllerin pay ölçüleri (PRJ-0004 T31). Veri yetmezse null döner; açık modül o zaman alım yaptırmaz.</summary>
public static class ModulOlculeri
{
    /// <summary>Göreceli güç için karşılaştırılan işlem günü sayısı (≈ 1 ay).</summary>
    public const int GoreceliGucGunu = 20;

    /// <summary>Olağan hacim için gereken en az geçmiş gün.</summary>
    public const int EnAzHacimGunu = 8;

    private const int HacimMumu = 3;

    /// <summary>Kapanmış mumlarda ADX 14 ve yönü (+DI &gt; −DI). Isınmamışsa null.</summary>
    public static (decimal Adx, bool Yukari)? TrendGucu(IReadOnlyList<Mum> mumlar)
    {
        var r = Adx.Hesapla(mumlar);
        var i = mumlar.Count - 1;
        return Isinma.Isindi(r.Adx, i, Isinma.Adx14) ? (r.Adx[i]!.Value, r.ArtiDi[i]!.Value > r.EksiDi[i]!.Value) : null;
    }

    /// <summary>
    /// Payın son 20 işlem günündeki getirisi eksi endeksin aynı günlerdeki getirisi (0,02 = 2 puan daha iyi). İki seride de bulunan
    /// kapanmış günler karşılaştırılır; biri eksik olan gün atlanır.
    /// </summary>
    public static decimal? GoreceliGuc(IEnumerable<Mum> payGunluk, IEnumerable<Mum> endeksGunluk)
    {
        var endeks = endeksGunluk.ToDictionary(m => IstanbulSaati.TarihVeSaat(m.Baslangic).Tarih, m => m.Kapanis);
        var ortak = payGunluk.OrderBy(m => m.Baslangic).Select(m => (Pay: m.Kapanis, Gun: IstanbulSaati.TarihVeSaat(m.Baslangic).Tarih))
            .Where(x => endeks.ContainsKey(x.Gun)).TakeLast(GoreceliGucGunu + 1).ToList();
        if (ortak.Count <= GoreceliGucGunu) return null;
        return ortak[^1].Pay / ortak[0].Pay - endeks[ortak[^1].Gun] / endeks[ortak[0].Gun];
    }

    /// <summary>
    /// Son 15 dakikanın (3 mum) hacmi ÷ önceki günlerin AYNI saatlerindeki ortalama. Gün içi hacim açılış ve kapanışta doğal olarak
    /// yüksektir; aynı saatle karşılaştırmak bunu olağandışı saymaz. O saatte seansı olmayan gün (yarım gün) ortalamaya girmez.
    /// </summary>
    /// <param name="besDakika">Payın 5 dakikalık mumları, eskiden yeniye; sonuncusu karar mumu.</param>
    public static decimal? GoreceliHacim(IReadOnlyList<Mum> besDakika)
    {
        if (besDakika.Count == 0) return null;
        var (bugun, son) = IstanbulSaati.TarihVeSaat(besDakika[^1].Baslangic);
        var acilis = new TimeOnly(10, 0);
        var ilk = son.ToTimeSpan() - acilis.ToTimeSpan() >= TimeSpan.FromMinutes(5 * (HacimMumu - 1)) ? son.AddMinutes(-5 * (HacimMumu - 1)) : acilis;
        long simdi = 0;
        var gunler = new Dictionary<DateOnly, (long Hacim, TimeOnly SonSaat)>();
        foreach (var m in besDakika)
        {
            var (gun, saat) = IstanbulSaati.TarihVeSaat(m.Baslangic);
            var pay = saat >= ilk && saat <= son ? m.Hacim : 0;
            if (gun == bugun) simdi += pay;
            else gunler[gun] = (gunler.GetValueOrDefault(gun).Hacim + pay, saat);
        }
        var gecmis = gunler.Values.Where(g => g.SonSaat >= son).Select(g => (decimal)g.Hacim).ToList();
        if (gecmis.Count < EnAzHacimGunu || gecmis.Average() is not (> 0 and var ortalama)) return null;
        return simdi / ortalama;
    }
}
