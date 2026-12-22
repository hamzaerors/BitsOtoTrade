using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.Domain;

/// <summary>PRJ-0004 T30: sıra durumu vermeyen kaynakta pay bazında devre kesicinin (%5, 15 dk) mumlardan tahmini.</summary>
public sealed class DevreKesiciTahminiTestleri
{
    private static readonly DateOnly Gun = new(2026, 12, 2);
    private const SiraDurumu Acik = SiraDurumu.SurekliIslem, Durdu = SiraDurumu.DevreKesici;

    private static Mum M(int saat, int dakika, decimal acilis, decimal kapanis, DateOnly? gun = null) =>
        new(new Sembol("THYAO"), ZamanDilimi.BesDakika, IstanbulSaati.Utc(gun ?? Gun, new TimeOnly(saat, dakika)), acilis, Math.Max(acilis, kapanis), Math.Min(acilis, kapanis), kapanis, 1000);

    private static (SiraDurumu, SiraDurumu) Hesapla(params Mum[] m) => HesaplaGun(Gun, SeansGunuTuru.TamGun, m);

    private static (SiraDurumu, SiraDurumu) HesaplaGun(DateOnly gun, SeansGunuTuru tur, params Mum[] m) =>
        DevreKesiciTahmini.Hesapla(m, SeansSaatleri.Olustur(gun, tur, OtomatikIslemSaatAyarlari.Varsayilan), Pazar.YildizPazar);

    [Fact]
    public void Yuzde_besin_altindaki_harekette_durma_yok() =>
        Assert.Equal((Acik, Acik), Hesapla(M(10, 0, 100m, 101m), M(10, 5, 101m, 104.90m), M(10, 10, 104.90m, 95.10m)));

    [Theory]
    [InlineData("95.00")]
    [InlineData("105.00")]
    public void Iki_yonde_yuzde_bes_durdurur_o_mumda_alim_yok(string fiyat)
    {
        // Mumun açılışında işlem sürüyordu: bekleyen emir dolar; kapanışında sıra durmuştur.
        var k = decimal.Parse(fiyat, System.Globalization.CultureInfo.InvariantCulture);
        Assert.Equal((Acik, Durdu), Hesapla(M(10, 0, 100m, 100m), M(10, 5, 100m, k)));
    }

    [Fact]
    public void Durma_on_bes_dakika_surer_referans_yeniden_acilis_fiyati_olur()
    {
        var a = M(10, 0, 100m, 100m);
        var tetik = M(10, 5, 100m, 95m);
        Assert.Equal((Durdu, Durdu), Hesapla(a, tetik, M(10, 10, 95m, 95m)));
        Assert.Equal((Durdu, Acik), Hesapla(a, tetik, M(10, 15, 95m, 95m)));       // 10:20'de yeniden açılır
        var yeni = M(10, 20, 94m, 93m);
        Assert.Equal((Acik, Acik), Hesapla(a, tetik, yeni));                       // referans 94: 100'e göre −%7 tetiklemez
        Assert.Equal((Acik, Durdu), Hesapla(a, tetik, yeni, M(10, 25, 93m, 89.30m)));   // 94 × 0,95 = 89,30
    }

    [Fact]
    public void Son_on_bes_dakikada_tetiklenirse_gun_sonuna_kadar_kapali()
    {
        var a = M(17, 40, 100m, 100m);
        Assert.Equal((Durdu, Durdu), Hesapla(a, M(17, 45, 100m, 95m), M(17, 55, 95m, 95m)));
        Assert.Equal((Durdu, Durdu), HesaplaGun(Gun, SeansGunuTuru.YarimGun, M(12, 10, 100m, 100m), M(12, 15, 100m, 95m), M(12, 25, 95m, 95m)));
    }

    [Fact]
    public void Yukari_yon_1_aralik_2026_oncesinde_yok()
    {
        var once = new DateOnly(2026, 11, 30);
        Assert.Equal((Acik, Acik), HesaplaGun(once, SeansGunuTuru.TamGun, M(10, 0, 100m, 106m, once)));
        Assert.Equal((Acik, Durdu), HesaplaGun(once, SeansGunuTuru.TamGun, M(10, 0, 100m, 94m, once)));
        var ilk = new DateOnly(2026, 12, 1);
        Assert.Equal((Acik, Durdu), HesaplaGun(ilk, SeansGunuTuru.TamGun, M(10, 0, 100m, 106m, ilk)));
    }
}
