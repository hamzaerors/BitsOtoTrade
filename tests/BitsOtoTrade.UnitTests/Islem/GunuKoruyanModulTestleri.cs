using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Islem;

/// <summary>PRJ-0004 T33: zarar freni, maliyet filtresi, modül kodu ve ekrandan seçim.</summary>
public sealed class GunuKoruyanModulTestleri
{
    private static readonly Sembol Thy = IslemSenaryosu.Thy;
    private static IslemSenaryosu Kur(ModulAyarlari m) => new(strateji: StratejiAyarlari.Klasik with { Moduller = m });

    /// <summary>Adı verilen payda stopla zararlı bir işlem kapatır.</summary>
    private static void ZararliIslem(IslemSenaryosu s, string pay, int dakika)
    {
        var p = new Sembol(pay);
        s.PozisyonKur(p, 10, 100m, stop: 99m);
        s.Mum(10, dakika, 98.5m, sembol: p);
        s.Mum(10, dakika + 5, 98.5m, acilis: 98.5m, sembol: p);
        Assert.DoesNotContain(p, s.Durum.Pozisyonlar.Keys);
    }

    [Fact]
    public void Zarar_freni_ust_uste_n_zararda_alimi_keser_ertesi_gun_acar()
    {
        var s = Kur(new() { ZararFreni = true, EnCokArdisikZarar = 2 });
        ZararliIslem(s, "ASELS", 15);
        Assert.Equal(1, s.Durum.BugunArdisikZarar);
        ZararliIslem(s, "KCHOL", 25);
        s.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        Assert.Contains("zarar freni: bugün üst üste 2 zarar", s.Ret);
        s.Gun = IslemSenaryosu.Gun1.AddDays(1);
        s.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        Assert.Equal(0, s.Durum.BugunArdisikZarar);
        Assert.Single(s.Emirler, e => e.Yon == IslemYonu.Al);
    }

    [Fact]
    public void Karli_islem_seriyi_sifirlar_ve_sinirin_altinda_alim_surer()
    {
        var s = Kur(new() { ZararFreni = true, EnCokArdisikZarar = 2 });
        ZararliIslem(s, "ASELS", 15);
        var k = new Sembol("KCHOL");
        s.PozisyonKur(k, 10, 90m, stop: 99m);
        s.Mum(10, 25, 98.5m, sembol: k);
        s.Mum(10, 30, 98.5m, acilis: 98.5m, sembol: k);       // stop, ama maliyetin üstünde
        Assert.Equal(0, s.Durum.BugunArdisikZarar);
        s.Mum(11, 0, 100m, IslemYonu.Al, stop: 98m);
        Assert.Single(s.Emirler, e => e.Yon == IslemYonu.Al);
    }

    [Theory]
    [InlineData(98, true)]      // risk %2: maliyet küçük kalır
    [InlineData(99.5, false)]   // risk %0,5: maliyet riskin dörtte birini aşar
    public void Maliyet_filtresi_dar_stoplu_islemi_reddeder(double stop, bool izin)
    {
        var s = Kur(new() { MaliyetFiltresi = true });
        s.Mum(11, 0, 100m, IslemYonu.Al, stop: (decimal)stop);
        Assert.Equal(izin, s.Emirler.Any(e => e.Yon == IslemYonu.Al));
        if (!izin) Assert.Contains("maliyet yüksek", s.Ret);
    }

    [Fact]
    public void Veto_modulleri_oylamada_oy_sayilmaz()
    {
        var m = new ModulAyarlari { TrendGucu = true, GoreceliGuc = true, ZararFreni = true, MaliyetFiltresi = true, Koordinasyon = KoordinasyonKurali.Oylama, EnAzOnay = 1 };
        Assert.Null(m.Dogrula());
        Assert.NotNull((m with { EnAzOnay = 3 }).Dogrula());
        var o = new ModulOlcumu(30m, true, 0.05m, null, ArdisikZarar: 3, MaliyetR: 0.1m);
        Assert.Contains("zarar freni", KoordinasyonMerkezi.Degerlendir(m, null, o).Ret);
        Assert.Contains("maliyet yüksek", KoordinasyonMerkezi.Degerlendir(m, null, o with { ArdisikZarar = 0, MaliyetR = 0.3m }).Ret);
        Assert.True(KoordinasyonMerkezi.Degerlendir(m, null, o with { ArdisikZarar = 0 }).Izin);
    }

    [Theory]
    [InlineData("")]
    [InlineData("rejim")]
    [InlineData("adx=25;hacim=1.5")]
    [InlineData("rejim;adx=20;goreceli;hacim=2;fren=3;maliyet=0.25;onay=2")]
    public void Modul_kodu_gidis_donus_ayni(string kod)
    {
        var (ayar, hata) = ModulKodu.Coz(kod);
        Assert.Null(hata);
        Assert.Equal(kod, ModulKodu.Yaz(ayar!));
        Assert.True(kod.Length <= ModulKodu.EnCokUzunluk);
    }

    [Theory]
    [InlineData("balina")]
    [InlineData("rejim=1")]
    [InlineData("adx")]
    [InlineData("adx=abc")]
    [InlineData("adx=20;adx=30")]
    [InlineData("fren=0")]
    [InlineData("fren=2.5")]
    [InlineData("maliyet=9")]
    [InlineData("adx=20;onay=2")]
    [InlineData("onay=99999999999999999999")]
    public void Gecersiz_modul_kodu_reddedilir(string kod)
    {
        var (ayar, hata) = ModulKodu.Coz(kod);
        Assert.Null(ayar);
        Assert.False(string.IsNullOrEmpty(hata));
    }

    [Fact]
    public void Ekran_secimi_stratejiye_gecer_klasikte_uygulanmaz_bozuk_kayit_kapali_sayilir()
    {
        var m = ModulKodu.Coz("rejim;fren=3").Ayar!;
        Assert.Equal(m, (StratejiSecimi.Varsayilan with { Moduller = m }).Ayarlar.Moduller);
        Assert.Equal(m, (StratejiSecimi.Varsayilan with { Moduller = m, GeceTasima = true }).Ayarlar.Moduller);
        Assert.False((StratejiSecimi.Varsayilan with { Moduller = m, Profil = StratejiProfili.Klasik }).Ayarlar.Moduller.AcikVar);
        var bozuk = new BitsOtoTrade.Application.Islem.AktifDemo(Guid.NewGuid(), 1, null, Moduller: "bozuk");
        Assert.Equal(ModulAyarlari.Kapali, bozuk.Strateji.Moduller);
    }
}
