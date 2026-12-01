using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Analysis.Uyarilar;

/// <summary>Uyarıdan sonra fiyatın önce nereye ulaştığı (G-19).</summary>
public enum UyariSonucTuru : short
{
    /// <summary>Önce ilk hedefe (riskin 2 katı) ulaştı.</summary>
    Hedef = 1,

    /// <summary>Önce stopa ulaştı. Aynı mumda ikisine de değdiyse sıra bilinemez; güvenli tarafta stop sayılır.</summary>
    Stop = 2,

    /// <summary>Süre içinde ikisine de ulaşmadı; getiri sürenin son kapanışından hesaplanır.</summary>
    SureDoldu = 3,
}

/// <summary>Sonuç: tür, zaman, yüzde getiri (yön dikkate alınarak) ve risk katı (R; hedef +2, stop −1).</summary>
public sealed record UyariSonucu(UyariSonucTuru Tur, DateTimeOffset Zaman, decimal Getiri, decimal RKati, bool AyniMumdaIkisi = false);

/// <summary>
/// Uyarının sonucunu, uyarı mumundan SONRAKİ aynı dilim mumlarıyla belirler. Değerlendirme süresi: 5 dk uyarı
/// aynı işlem gününün sonuna kadar (gün içi işlem), 1 saatlik uyarı 5 işlem günü (40 mum), günlük uyarı 20 işlem günü.
/// Süre dolmadıysa ve iki seviyeye de değilmediyse sonuç yoktur (null): uyarı açık kalır.
/// </summary>
public static class UyariSonuclandirici
{
    public static int SureMum(ZamanDilimi dilim) => dilim switch
    {
        ZamanDilimi.BirSaat => 40,
        ZamanDilimi.BirGun => 20,
        _ => int.MaxValue, // 5 dk: gün sonu ile sınırlı
    };

    /// <param name="sonrakiMumlar">Uyarı mumundan sonra kapanmış mumlar, zamana göre artan.</param>
    /// <param name="gunKapandi">5 dk uyarısının günü kapandı mı (süre dolması için).</param>
    public static UyariSonucu? Degerlendir(Yon yon, decimal giris, decimal stop, decimal hedef, DateTimeOffset uyariMumu,
        ZamanDilimi dilim, IReadOnlyList<Mum> sonrakiMumlar, bool gunKapandi)
    {
        var risk = Math.Abs(giris - stop);
        if (risk == 0 || giris <= 0) return null;
        var uyariGunu = IstanbulSaati.TarihVeSaat(uyariMumu).Tarih;
        var adet = 0;
        Mum? son = null;
        foreach (var m in sonrakiMumlar)
        {
            if (m.Baslangic <= uyariMumu) continue;
            if (dilim == ZamanDilimi.BesDakika && IstanbulSaati.TarihVeSaat(m.Baslangic).Tarih != uyariGunu) break;
            if (++adet > SureMum(dilim)) break;
            son = m;
            var stopa = yon == Yon.Al ? m.EnDusuk <= stop : m.EnYuksek >= stop;
            var hedefe = yon == Yon.Al ? m.EnYuksek >= hedef : m.EnDusuk <= hedef;
            var bitis = m.Baslangic + Sure(dilim);
            if (stopa) return Sonuc(UyariSonucTuru.Stop, bitis, stop, hedefe);
            if (hedefe) return Sonuc(UyariSonucTuru.Hedef, bitis, hedef, false);
        }
        var sureDoldu = dilim == ZamanDilimi.BesDakika
            ? gunKapandi || sonrakiMumlar.Any(m => IstanbulSaati.TarihVeSaat(m.Baslangic).Tarih > uyariGunu)
            : adet >= SureMum(dilim);
        if (!sureDoldu || son is null) return null;
        return Sonuc(UyariSonucTuru.SureDoldu, son.Baslangic + Sure(dilim), son.Kapanis, false);

        UyariSonucu Sonuc(UyariSonucTuru tur, DateTimeOffset an, decimal fiyat, bool ikisi)
        {
            var isaret = yon == Yon.Al ? 1 : -1;
            var getiri = isaret * (fiyat - giris) / giris;
            var r = tur switch { UyariSonucTuru.Hedef => 2m, UyariSonucTuru.Stop => -1m, _ => isaret * (fiyat - giris) / risk };
            return new UyariSonucu(tur, an, Math.Round(getiri, 6), Math.Round(r, 4), ikisi);
        }
    }

    private static TimeSpan Sure(ZamanDilimi d) => d == ZamanDilimi.BirGun ? TimeSpan.FromDays(1) : d.GunIciSure();
}

/// <summary>Raporlanacak bir uyarı ve sonucu.</summary>
/// <param name="RiskOrani">|giriş − stop| ÷ giriş; maliyetin R'ye çevrilmesi için (0 ise bilinmiyor).</param>
public sealed record SonuclanmisUyari(string Sembol, ZamanDilimi Dilim, Yon Yon, decimal Puan, IReadOnlyList<string> Tetikler, UyariSonucu Sonuc, decimal RiskOrani = 0);

/// <summary>Bir grubun ölçüleri: isabet = hedef / (hedef + stop); beklenen değer = ortalama R; ortalama getiri yüzde.</summary>
public sealed record UyariBasariSatiri(string Grup, string Deger, int Adet, int Hedef, int Stop, int SureDoldu, decimal? Isabet, decimal OrtalamaGetiri, decimal BeklenenDegerR);

public static class UyariBasariRaporu
{
    public static string PuanAraligi(decimal puan) => puan switch
    {
        >= 90 => "90–100",
        >= 80 => "80–89",
        >= 70 => "70–79",
        _ => "60–69",
    };

    /// <summary>Genel, hisse, dilim, tetik (bir uyarı birden çok tetikte sayılabilir), puan aralığı ve yön gruplarında ölçüler.</summary>
    public static IReadOnlyList<UyariBasariSatiri> Hesapla(IReadOnlyCollection<SonuclanmisUyari> uyarilar)
    {
        var satirlar = new List<UyariBasariSatiri>();
        if (uyarilar.Count == 0) return satirlar;
        satirlar.Add(Satir("genel", "tümü", uyarilar));
        void Ekle(string grup, IEnumerable<(string Anahtar, SonuclanmisUyari U)> ciftler) =>
            satirlar.AddRange(ciftler.GroupBy(c => c.Anahtar).OrderBy(g => g.Key, StringComparer.Ordinal)
                .Select(g => Satir(grup, g.Key, g.Select(c => c.U).ToList())));
        Ekle("dilim", uyarilar.Select(u => (u.Dilim.ToString(), u)));
        Ekle("yon", uyarilar.Select(u => (u.Yon == Yon.Al ? "AL" : "SAT", u)));
        Ekle("puan", uyarilar.Select(u => (PuanAraligi(u.Puan), u)));
        Ekle("tetik", uyarilar.SelectMany(u => u.Tetikler.Distinct().Select(t => (t, u))));
        Ekle("hisse", uyarilar.Select(u => (u.Sembol, u)));
        return satirlar;
    }

    private static UyariBasariSatiri Satir(string grup, string deger, IReadOnlyCollection<SonuclanmisUyari> u)
    {
        int h = u.Count(x => x.Sonuc.Tur == UyariSonucTuru.Hedef), s = u.Count(x => x.Sonuc.Tur == UyariSonucTuru.Stop);
        return new UyariBasariSatiri(grup, deger, u.Count, h, s, u.Count - h - s,
            h + s == 0 ? null : Math.Round((decimal)h / (h + s), 4),
            Math.Round(u.Average(x => x.Sonuc.Getiri), 6), Math.Round(u.Average(x => x.Sonuc.RKati), 4));
    }
}
