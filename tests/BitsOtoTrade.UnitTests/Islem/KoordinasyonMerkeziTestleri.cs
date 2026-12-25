using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Islem;

/// <summary>PRJ-0004 T32: modül görüşlerinin birleştirilmesi. Merkez yalnız reddedebilir; risk kuralları üstündür.</summary>
public sealed class KoordinasyonMerkeziTestleri
{
    private static readonly ModulAyarlari Hepsi = new() { RejimFiltresi = true, TrendGucu = true, GoreceliGuc = true, OlaganDisiHacim = true };
    private static ModulAyarlari Oylama(int onay) => Hepsi with { Koordinasyon = KoordinasyonKurali.Oylama, EnAzOnay = onay };
    private static EndeksDurumu Endeks(PiyasaRejimi? r) => new(10_000m, null, 9_900m, null, r);
    private static ModulOlcumu Olcum(bool trend, bool guc, bool hacim) => new(trend ? 30m : 10m, true, guc ? 0.05m : -0.05m, hacim ? 3m : 1m);

    [Fact]
    public void Acik_modul_yoksa_karisma()
    {
        var k = KoordinasyonMerkezi.Degerlendir(ModulAyarlari.Kapali, null, null);
        Assert.True(k.Izin);
        Assert.Equal("", k.Ozet);
        Assert.Empty(k.Gorusler);
    }

    [Theory]
    [InlineData(true, true, true, 3)]
    [InlineData(true, true, false, 2)]
    [InlineData(false, true, false, 1)]
    [InlineData(false, false, false, 0)]
    public void Oylama_en_az_onay_ister(bool trend, bool guc, bool hacim, int onay)
    {
        for (var enAz = 1; enAz <= 3; enAz++)
            Assert.Equal(onay >= enAz, KoordinasyonMerkezi.Degerlendir(Oylama(enAz), Endeks(PiyasaRejimi.Sakin), Olcum(trend, guc, hacim)).Izin);
        Assert.Equal(onay == 3, KoordinasyonMerkezi.Degerlendir(Hepsi, Endeks(PiyasaRejimi.Sakin), Olcum(trend, guc, hacim)).Izin);
    }

    [Fact]
    public void Rejim_oylamada_da_veto_eder_ve_oy_sayilmaz()
    {
        var tam = Olcum(true, true, true);
        Assert.Equal("piyasa rejimi sert düşüş", KoordinasyonMerkezi.Degerlendir(Oylama(1), Endeks(PiyasaRejimi.SertDusus), tam).Ret);
        Assert.Contains("rejimi bilinmiyor", KoordinasyonMerkezi.Degerlendir(Oylama(1), null, tam).Ret);
        Assert.Contains("0/3 onay", KoordinasyonMerkezi.Degerlendir(Oylama(1), Endeks(PiyasaRejimi.Sakin), Olcum(false, false, false)).Ret);
    }

    [Fact]
    public void Verisi_olmayan_modul_onay_vermemis_sayilir()
    {
        var o = new ModulOlcumu(Adx: 30m, TrendYukari: true);                    // güç ve hacim bilinmiyor
        Assert.True(KoordinasyonMerkezi.Degerlendir(Oylama(1), Endeks(PiyasaRejimi.Sakin), o).Izin);
        var ret = KoordinasyonMerkezi.Degerlendir(Oylama(2), Endeks(PiyasaRejimi.Sakin), o).Ret;
        Assert.StartsWith("koordinasyon: 1/3 onay, en az 2 gerekli", ret);
        Assert.Contains("olağan hacim bilinmiyor", ret);
    }

    [Fact]
    public void Alim_kaydinda_her_modulun_gorusu_yazar()
    {
        var s = new IslemSenaryosu(strateji: StratejiAyarlari.Klasik with { Moduller = Oylama(2) }) { Endeks = Endeks(PiyasaRejimi.Yatay), Moduller = Olcum(true, true, false) };
        s.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        var a = s.Son(RiskOlayiTuru.AlimEmri)!.Aciklama;
        Assert.Contains("Rejim: yatay.", a);
        Assert.Contains("Koordinasyon: 2/3 onay (+ trend yukarı (ADX 30); + BIST 100'den güçlü (+5,0 puan); − hacim olağan (1,0 kat < 2,0)).", a);
    }

    [Fact]
    public void Tam_onay_risk_kuralini_ve_boyutu_degistirmez()
    {
        IslemSenaryosu Kur(ModulAyarlari m) => new(strateji: StratejiAyarlari.Klasik with { Moduller = m }) { Endeks = Endeks(PiyasaRejimi.Sakin), Moduller = Olcum(true, true, true) };
        var (acik, kapali) = (Kur(Oylama(1)), Kur(ModulAyarlari.Kapali));
        foreach (var s in new[] { acik, kapali }) s.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        Assert.Equal(kapali.Emirler.Single().Adet, acik.Emirler.Single().Adet);
        Assert.Equal(kapali.Emirler.Single().Stop, acik.Emirler.Single().Stop);

        var tedbirli = Kur(Oylama(1));
        tedbirli.Tedbir = PayTedbiri.BrutTakas;
        tedbirli.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        Assert.Contains("tedbirli pay", tedbirli.Ret);
    }

    [Fact]
    public void Karsilanamaz_oylama_ayari_reddedilir()
    {
        Assert.Null(Oylama(3).Dogrula());
        Assert.NotNull(Oylama(4).Dogrula());
        Assert.NotNull(Oylama(0).Dogrula());
        Assert.NotNull(new ModulAyarlari { RejimFiltresi = true, Koordinasyon = KoordinasyonKurali.Oylama, EnAzOnay = 1 }.Dogrula());   // yalnız rejim: oy veren yok
        Assert.Null(new ModulAyarlari { TrendGucu = true, EnAzOnay = 3 }.Dogrula());                                                      // Hepsi kuralında kullanılmaz
    }
}
