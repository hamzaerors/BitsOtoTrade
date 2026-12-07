using BitsOtoTrade.Adapters.Simulation.Islem;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using static BitsOtoTrade.UnitTests.Islem.IslemSenaryosu;

namespace BitsOtoTrade.UnitTests.Islem;

/// <summary>R-08 maliyet modeli (PRJ-0004 T28): komisyon + BSMV + borsa payı; fiyat adımı tabanlı kayma.</summary>
public sealed class MaliyetTestleri
{
    private static readonly Sembol Edata = new("EDATA");
    private static readonly DateOnly Gun = new(2026, 12, 7);

    private static BekleyenEmir Emir(IslemYonu yon, decimal? limit = null) => new()
    {
        IstemciEmirKimligi = Guid.NewGuid(), Sembol = Edata, Yon = yon, Adet = 1000, LimitFiyat = limit, Stop = 3.40m,
        Verilis = IstanbulSaati.Utc(Gun, new TimeOnly(11, 0)), Neden = "test",
    };

    private static Gerceklesme Doldur(RiskAyarlari a, BekleyenEmir e, decimal acilis)
    {
        var d = HesapDurumu.Yeni(Guid.Empty, 100_000m);
        d.Bekleyenler.Add(e);
        return Assert.Single(new SanalAraciKurum(a).Doldur(d, M(Edata, Gun, 11, 5, acilis, acilis), SiraDurumu.SurekliIslem, null));
    }

    [Fact]
    public void Varsayilan_bir_yon_maliyeti_komisyon_bsmv_ve_borsa_payi()
    {
        var a = RiskAyarlari.Varsayilan;
        Assert.Equal(0.001075m, a.Komisyon);                     // 0,001 × 1,05 + 0,000025
        Assert.Equal(0.01m / 3.5m, a.KaymaOrani(3.5m));          // 1 adım (0,01) ÷ 3,50
        Assert.Equal(0.1m / 141m, a.KaymaOrani(141m));           // 1 adım (0,10) ÷ 141
    }

    [Fact]
    public void Alis_acilisin_bir_adim_ustunden_satis_acilistan_dolar()
    {
        var a = RiskAyarlari.Varsayilan;
        var al = Doldur(a, Emir(IslemYonu.Al, limit: 3.60m), 3.50m);
        Assert.Equal(3.51m, al.Fiyat);
        Assert.Equal(Math.Round(1000 * 3.51m * 0.001075m, 2), al.Komisyon);
        var sat = Doldur(a, Emir(IslemYonu.Sat), 3.50m);
        Assert.Equal(3.50m, sat.Fiyat);                          // gidiş-dönüş kayma tam bir adım (alış-satış farkı)
    }

    [Fact]
    public void Alis_limitin_ustunde_dolmaz_kayma_limiti_asmaz()
    {
        var al = Doldur(RiskAyarlari.Varsayilan, Emir(IslemYonu.Al, limit: 3.50m), 3.50m);
        Assert.Equal(3.50m, al.Fiyat);                           // açılış + 1 adım limiti aşar: limitten dolar
    }

    [Fact]
    public void Kayma_adimi_sifirsa_acilistan_dolar()
    {
        var al = Doldur(RiskAyarlari.Varsayilan with { KaymaAdimi = 0 }, Emir(IslemYonu.Al, limit: 3.60m), 3.50m);
        Assert.Equal(3.50m, al.Fiyat);
    }
}
