using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Application.Rapor;

/// <summary>Kapanmış bir işlem (alış ve satışlarla eşleşmiş): ortalama maliyet yöntemiyle, komisyon dahil.</summary>
public sealed record KapanmisIslem(Sembol Sembol, DateTimeOffset Kapanis, long Adet, decimal KarZarar);

/// <summary>Performans ölçüleri (P3-1): getiri, düşüş, kazanma oranı, kâr faktörü, ortalama kazanç/kayıp.</summary>
public sealed record PerformansOzeti(
    decimal BaslangicTutari,
    decimal SonTutar,
    decimal ToplamGetiri,
    decimal EnBuyukDusus,
    int IslemSayisi,
    decimal? KazanmaOrani,
    decimal? KarFaktoru,
    decimal OrtalamaKazanc,
    decimal OrtalamaKayip,
    decimal ToplamKomisyon,
    int GunSayisi);

public static class Performans
{
    /// <summary>
    /// Gerçekleşmeleri pay bazında zaman sırasıyla eşler: alışlar ortalama maliyete (komisyon dahil) eklenir; her satış o anki ortalama
    /// maliyete göre gerçekleşen kâr/zarar üretir. Bir payın pozisyonu sıfırlanınca o işlem kapanmış sayılır.
    /// </summary>
    public static IReadOnlyList<KapanmisIslem> Eslestir(IEnumerable<Gerceklesme> gerceklesmeler)
    {
        var sonuc = new List<KapanmisIslem>();
        foreach (var g in gerceklesmeler.GroupBy(x => x.Sembol))
        {
            long elde = 0, satilan = 0;
            decimal maliyet = 0, kz = 0;
            foreach (var x in g.OrderBy(x => x.Zaman))
            {
                if (x.Yon == IslemYonu.Al)
                {
                    maliyet += x.Adet * x.Fiyat + x.Komisyon;
                    elde += x.Adet;
                    continue;
                }
                var ortalama = elde == 0 ? 0 : maliyet / elde;
                kz += x.Adet * x.Fiyat - x.Komisyon - x.Adet * ortalama;
                maliyet -= x.Adet * ortalama;
                elde -= x.Adet;
                satilan += x.Adet;
                if (elde == 0)
                {
                    sonuc.Add(new KapanmisIslem(g.Key, x.Zaman, satilan, Math.Round(kz, 2, MidpointRounding.AwayFromZero)));
                    (maliyet, kz, satilan) = (0, 0, 0);
                }
            }
        }
        return [.. sonuc.OrderBy(i => i.Kapanis).ThenBy(i => i.Sembol.Kod)];
    }

    public static PerformansOzeti Hesapla(decimal baslangicTutari, IReadOnlyList<GunlukSonuc> gunler, IEnumerable<Gerceklesme> gerceklesmeler)
    {
        var liste = gerceklesmeler.ToList();
        var islemler = Eslestir(liste);
        var kazanc = islemler.Where(i => i.KarZarar > 0).ToList();
        var kayip = islemler.Where(i => i.KarZarar < 0).ToList();
        var son = gunler.Count > 0 ? gunler[^1].Son : baslangicTutari;
        var toplamKayip = -kayip.Sum(i => i.KarZarar);
        return new PerformansOzeti(
            baslangicTutari,
            son,
            baslangicTutari == 0 ? 0 : Math.Round(son / baslangicTutari - 1, 6),
            BasariKapisi.EnBuyukDusus(gunler),
            islemler.Count,
            islemler.Count == 0 ? null : Math.Round((decimal)kazanc.Count / islemler.Count, 4),
            toplamKayip == 0 ? null : Math.Round(kazanc.Sum(i => i.KarZarar) / toplamKayip, 4),
            kazanc.Count == 0 ? 0 : Math.Round(kazanc.Average(i => i.KarZarar), 2),
            kayip.Count == 0 ? 0 : Math.Round(kayip.Average(i => i.KarZarar), 2),
            liste.Sum(x => x.Komisyon),
            gunler.Count);
    }
}
