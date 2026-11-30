using BitsOtoTrade.Application.Islem;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Adapters.Simulation.Islem;

/// <summary>
/// Demo'nun sanal aracı kurumu (R-08, R-14). Emir, verildiği mumdan sonraki mumda dolar; sürekli işlem dışında
/// (devre kesici, durdurma, bilinmiyor) hiçbir emir dolmaz. Kayma ve komisyon uygulanır; fiyatlar fiyat adımına yuvarlanır.
/// Alım limiti: mumun en düşüğü limite inmişse, açılış + kayma ile limitin küçüğünden dolar.
/// Satış (piyasa): açılış − kayma, taban fiyatın altına inmeden.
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
                fiyat = Math.Min(lim, FiyatAdimi.Yuvarla(mum.Acilis * (1 + _a.Kayma), YuvarlamaYonu.Yukari));
                if (limit is { } l && fiyat > l.Tavan) fiyat = l.Tavan;
            }
            else
            {
                fiyat = FiyatAdimi.Yuvarla(mum.Acilis * (1 - _a.Kayma), YuvarlamaYonu.Asagi);
                if (limit is { } l && fiyat < l.Taban) fiyat = l.Taban;
                if (fiyat < FiyatAdimi.EnDusukFiyat) fiyat = FiyatAdimi.EnDusukFiyat;
            }
            var komisyon = Math.Round(e.Adet * fiyat * _a.Komisyon, 2, MidpointRounding.AwayFromZero);
            sonuc.Add(new Gerceklesme(e.IstemciEmirKimligi, e.Sembol, e.Yon, e.Adet, fiyat, komisyon, mum.Baslangic, e.Neden, e.UyariId));
        }
        return sonuc;
    }
}
