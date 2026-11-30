using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.Veri;

public sealed class CsvIceAktariciTestleri
{
    private static CsvSonucu Oku(string metin) => CsvIceAktarici.Oku(new StringReader(metin));

    [Fact]
    public void Turkce_bicimli_dosya_okunur()
    {
        var s = Oku("""
            sembol;dilim;baslangic;acilis;yuksek;dusuk;kapanis;hacim;duzeltilmis
            thyao;5dk;2026-11-30 10:00;287,50;288,00;287,25;287,75;125000;evet
            THYAO;5dk;2026-11-30 10:05;287,75;288,25;287,50;288,00;98000;evet
            GARAN;1g;2026-11-27;130,10;132,00;129,50;131,40;45000000;hayır
            """);
        Assert.True(s.Gecerli);
        Assert.Equal(3, s.Mumlar.Count);
        var ilk = s.Mumlar.Single(m => m.Sembol.Kod == "THYAO" && m.Hacim == 125000);
        Assert.Equal(287.50m, ilk.Acilis);
        Assert.Equal(IstanbulSaati.Utc(new DateOnly(2026, 11, 30), new TimeOnly(10, 0)), ilk.Baslangic);
        Assert.True(ilk.Duzeltilmis);
        Assert.False(s.Mumlar.Single(m => m.Dilim == ZamanDilimi.BirGun).Duzeltilmis);
    }

    [Fact]
    public void Virgul_ayiricili_ve_duzeltme_kolonsuz_dosya_okunur()
    {
        var s = Oku("sembol,dilim,baslangic,acilis,yuksek,dusuk,kapanis,hacim\nASELS,1s,2026-11-30 11:00,60.5,61,60.2,60.8,5000\n");
        Assert.True(s.Gecerli);
        Assert.False(Assert.Single(s.Mumlar).Duzeltilmis);   // belirtilmemiş → düzeltilmemiş
    }

    [Fact]
    public void Tek_hatali_satir_dosyanin_tamamini_reddeder()
    {
        var s = Oku("""
            sembol;dilim;baslangic;acilis;yuksek;dusuk;kapanis;hacim
            THYAO;5dk;2026-11-30 10:00;287,50;288,00;287,25;287,75;125000
            THYAO;5dk;2026-11-30 10:05;287,75;286,00;287,50;288,00;98000
            THYAO;2dk;2026-11-30 10:10;1;1;1;1;1
            THYAO;5dk;30.11.2026 10:15;1;1;1;1;1
            THYAO;5dk;2026-11-30 10:00;287,50;288,00;287,25;287,75;125000
            """);
        Assert.False(s.Gecerli);
        Assert.Empty(s.Mumlar);
        Assert.Equal([3, 4, 5, 6], s.Hatalar.Select(h => h.Satir));
        Assert.Contains("Tutarsız mum", s.Hatalar[0].Mesaj);
        Assert.Contains("Bilinmeyen dilim", s.Hatalar[1].Mesaj);
        Assert.Contains("yyyy-MM-dd HH:mm", s.Hatalar[2].Mesaj);
        Assert.Contains("ikinci kez", s.Hatalar[3].Mesaj);
    }

    [Theory]
    [InlineData("")]
    [InlineData("tarih;fiyat\n2026-11-30;1")]
    [InlineData("sembol;dilim;baslangic;acilis;yuksek;dusuk;kapanis;hacim;fazla\n")]
    public void Baslik_yanlissa_reddedilir(string metin)
    {
        var s = Oku(metin);
        Assert.False(s.Gecerli);
        Assert.Equal(1, s.Hatalar[0].Satir);
    }

    [Fact]
    public void Gecersiz_sembol_ve_sayi_satir_numarasiyla_bildirilir()
    {
        var s = Oku("sembol;dilim;baslangic;acilis;yuksek;dusuk;kapanis;hacim\nX;5dk;2026-11-30 10:00;1;1;1;1;1\nTHYAO;5dk;2026-11-30 10:00;bir;1;1;1;1\n");
        Assert.Equal([2, 3], s.Hatalar.Select(h => h.Satir));
        Assert.Contains("pay kodu", s.Hatalar[0].Mesaj);
        Assert.Contains("açılış sayı değil", s.Hatalar[1].Mesaj);
    }
}
