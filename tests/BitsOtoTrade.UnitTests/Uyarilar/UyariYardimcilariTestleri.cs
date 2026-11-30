using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.UnitTests.Formasyonlar;

namespace BitsOtoTrade.UnitTests.Uyarilar;

public sealed class UyariYardimcilariTestleri
{
    private static readonly DateTimeOffset T0 = new(2026, 11, 30, 7, 0, 0, TimeSpan.Zero);

    private static Uyari U(ZamanDilimi dilim, Yon yon, DateTimeOffset an) =>
        new(new Sembol("THYAO"), dilim, yon, 0, an, an, 70m, UyariGucu.Orta, [], [], 100m, 99m, 102m, []);

    [Fact]
    public void Bekleme_suresi_icinde_ayni_uyari_tekrar_edilmez()
    {
        var b = new UyariBekleme();
        Assert.True(b.Kabul(U(ZamanDilimi.BesDakika, Yon.Al, T0)));
        Assert.False(b.Kabul(U(ZamanDilimi.BesDakika, Yon.Al, T0.AddMinutes(25))));
        Assert.True(b.Kabul(U(ZamanDilimi.BesDakika, Yon.Sat, T0.AddMinutes(25))));   // yön farklı
        Assert.True(b.Kabul(U(ZamanDilimi.BirSaat, Yon.Al, T0.AddMinutes(25))));      // dilim farklı
        Assert.True(b.Kabul(U(ZamanDilimi.BesDakika, Yon.Al, T0.AddMinutes(30))));
        Assert.False(b.Kabul(U(ZamanDilimi.BirSaat, Yon.Al, T0.AddHours(2))));
    }

    [Fact]
    public void Bekleme_sureleri() =>
        Assert.Equal((TimeSpan.FromMinutes(30), TimeSpan.FromHours(3), TimeSpan.FromDays(1)),
            (UyariBekleme.Sure(ZamanDilimi.BesDakika), UyariBekleme.Sure(ZamanDilimi.BirSaat), UyariBekleme.Sure(ZamanDilimi.BirGun)));

    private static List<Mum> SaatlikYukselis(int adet)
    {
        var k = new SeriKurucu().Rota(1, 100m).Rota(adet - 1, 150m);
        return [.. k.Seri().Mumlar.Select((m, n) => new Mum(m.Sembol, ZamanDilimi.BirSaat, T0.AddHours(n), m.Acilis, m.EnYuksek, m.EnDusuk, m.Kapanis, m.Hacim))];
    }

    [Fact]
    public void Ust_dilimde_kapanmamis_mum_kullanilmaz()
    {
        var mumlar = SaatlikYukselis(260);
        var son = mumlar[^1];
        // Son saatlik mumu çöküşe çevir: kullanılırsa fiyat EMA 200 altına iner.
        mumlar[^1] = new Mum(son.Sembol, son.Dilim, son.Baslangic, son.Acilis, son.Acilis, 50m, 50m, son.Hacim);

        var acikken = UstDilimDurumu.Hesapla(mumlar, son.Baslangic.AddMinutes(59));
        Assert.True(acikken.FiyatEma200Ustunde);   // önceki (kapanmış) mum kullanıldı
        var kapaninca = UstDilimDurumu.Hesapla(mumlar, son.Baslangic.AddMinutes(60));
        Assert.False(kapaninca.FiyatEma200Ustunde);
    }

    [Fact]
    public void Ust_dilim_isinmadiysa_bilinmiyor() =>
        Assert.True(UstDilimDurumu.Hesapla(SaatlikYukselis(100), T0.AddDays(30)).Bilinmiyor);

    [Fact]
    public void Ust_dilim_uyum_kurali()
    {
        Assert.True(new UstDilimDurumu(true, false, true).Uyumlu(Yon.Al));
        Assert.False(new UstDilimDurumu(true, true, false).Uyumlu(Yon.Al));
        Assert.True(new UstDilimDurumu(false, false, false).Uyumlu(Yon.Sat));
        Assert.False(UstDilimDurumu.Yok.Uyumlu(Yon.Al));
    }

    [Fact]
    public void Genel_durum_yukseliste()
    {
        var k = new SeriKurucu().Rota(1, 100m);
        for (var n = 0; n < 34; n++) k.Rota(5, k.SonKapanis + 1.0m).Rota(3, k.SonKapanis - 0.6m);
        var o = GenelDurumOzeti.Hesapla(k.Seri());
        Assert.Equal(TrendYonu.Yukselis, o.Trend);
        Assert.NotNull(o.Ema200);
        Assert.Equal("nötr", o.RsiBolgesi);
    }

    [Fact]
    public void Genel_durum_kisa_seride_belirsiz()
    {
        var o = GenelDurumOzeti.Hesapla(new SeriKurucu().Trend(30, 0.2m).Seri());
        Assert.Equal(TrendYonu.Belirsiz, o.Trend);
        Assert.Null(o.Ema200);
        Assert.Equal("veri yetersiz", o.RsiBolgesi);
    }
}
