using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Adapters.Simulation.Islem;

/// <summary>
/// Demo'nun sanal aracı kurumu (R-08, R-14). Emir, verildiği mumdan sonraki mumda dolar; sürekli işlem dışında
/// (devre kesici, durdurma, bilinmiyor) hiçbir emir dolmaz. Kayma ve komisyon uygulanır; fiyatlar fiyat adımına yuvarlanır.
/// Alım limiti: mumun en düşüğü limite inmişse, açılış + kayma adımı (R-08, varsayılan 1 fiyat adımı) ile limitin küçüğünden dolar.
/// Satış (piyasa): açılıştan (fiyat adımına aşağı), taban fiyatın altına inmeden. Mum boyunca
/// tabanda kilitli payda satış, tavanda kilitli payda alım dolmaz (T33): emir bekler. Gidiş-dönüş kayma bir alış-satış farkıdır.
/// </summary>
public sealed class SanalAraciKurum(RiskAyarlari? ayarlar = null) : IEmirDoldurucu
{
    private readonly RiskAyarlari _a = ayarlar ?? RiskAyarlari.Varsayilan;

    public IReadOnlyList<Gerceklesme> Doldur(HesapDurumu d, Mum mum, SiraDurumu sira, FiyatLimiti? limit)
    {
        if (!sira.EmirDolabilir()) return [];
        var sonuc = new List<Gerceklesme>();
        foreach (var e in d.Bekleyenler.Where(e => e.Sembol == mum.Sembol && e.Verilis <= mum.Baslangic).ToList())
        {
            decimal fiyat;
            if (e.Yon == IslemYonu.Al)
            {
                var lim = e.LimitFiyat ?? throw new InvalidOperationException("Alım emri limitli olmalı (R-14).");
                if (mum.EnDusuk > lim) continue;
                if (limit is { } tl && mum.EnDusuk >= tl.Tavan) continue;      // tavanda kilitli: satıcı yok, sıra alıcıda bekler
                var acilis = FiyatAdimi.Yuvarla(mum.Acilis, YuvarlamaYonu.Yukari);
                fiyat = Math.Min(lim, acilis + _a.KaymaAdimi * FiyatAdimi.Bul(acilis));
                if (limit is { } l && fiyat > l.Tavan) fiyat = l.Tavan;
            }
            else
            {
                if (limit is { } bl && mum.EnYuksek <= bl.Taban) continue;     // tabanda kilitli: alıcı yok, satış dolmaz (stop da)
                fiyat = FiyatAdimi.Yuvarla(mum.Acilis, YuvarlamaYonu.Asagi);
                if (limit is { } l && fiyat < l.Taban) fiyat = l.Taban;
                if (fiyat < FiyatAdimi.EnDusukFiyat) fiyat = FiyatAdimi.EnDusukFiyat;
            }
            var komisyon = Math.Round(e.Adet * fiyat * _a.Komisyon, 2, MidpointRounding.AwayFromZero);
            sonuc.Add(new Gerceklesme(e.IstemciEmirKimligi, e.Sembol, e.Yon, e.Adet, fiyat, komisyon, mum.Baslangic, e.Neden, e.UyariId));
        }
        return sonuc;
    }
}
