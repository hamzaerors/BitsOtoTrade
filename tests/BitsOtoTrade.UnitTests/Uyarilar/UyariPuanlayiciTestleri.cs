using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Analysis.Uyarilar;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.UnitTests.Formasyonlar;

namespace BitsOtoTrade.UnitTests.Uyarilar;

public sealed class UyariPuanlayiciTestleri
{
    /// <summary>Dalgalı yükseliş (RSI aşırı alıma girmez), sonra EMA 50 altına geri çekilme ve hacimli dönüş mumu.</summary>
    private static AnalizSerisi YukseliseHacimliDonus(long donusHacmi = 4000)
    {
        var k = new SeriKurucu().Rota(1, 100m);
        for (var n = 0; n < 34; n++) k.Rota(5, k.SonKapanis + 1.0m).Rota(3, k.SonKapanis - 0.6m);
        k.Rota(10, k.SonKapanis - 3.5m);                       // geri çekilme
        var s = k.Seri();
        var ema = s.Ema50[s.Sayi - 1]!.Value;
        var p = k.SonKapanis;
        Assert.True(p < ema, "ön koşul: geri çekilme EMA 50 altında bitmeli");
        var kapanis = Math.Round(ema + 0.6m, 2);
        return k.Mum(p, kapanis + 0.1m, p - 0.1m, kapanis, donusHacmi).Seri();
    }

    private static UstDilimDurumu UyumluUst => new(true, true, true);

    [Fact]
    public void Hacimli_ema50_donusu_al_uyarisi_uretir()
    {
        var s = YukseliseHacimliDonus();
        var uyari = Assert.Single(new UyariPuanlayici().Degerlendir(s, s.Sayi - 1, UyumluUst), u => u.Yon == Yon.Al);
        Assert.Contains("EMA 50 üstüne hacimli kapanış", uyari.Tetikler);
        Assert.Equal(20m, uyari.Bilesenler.Single(b => b.Ad == "Trend").Puan);
        Assert.Equal(15m, uyari.Bilesenler.Single(b => b.Ad == "Hacim").Puan);
        Assert.Equal(10m, uyari.Bilesenler.Single(b => b.Ad == "Üst dilim").Puan);
        Assert.True(uyari.Puan >= 60m);
        Assert.True(uyari.OnerilenStop < uyari.Giris && uyari.IlkHedef > uyari.Giris);
        Assert.Equal(2m * (uyari.Giris - uyari.OnerilenStop), uyari.IlkHedef - uyari.Giris);
        Assert.Contains("Tetik", uyari.Gerekce);
    }

    [Fact]
    public void Hacimsiz_donus_tetik_olmaz()
    {
        var s = YukseliseHacimliDonus(donusHacmi: 1000);
        Assert.DoesNotContain(new UyariPuanlayici(new UyariAyarlari { Esik = 0 }).Degerlendir(s, s.Sayi - 1, UyumluUst),
            u => u.Tetikler.Contains("EMA 50 üstüne hacimli kapanış"));
    }

    [Fact]
    public void Esik_sinir_degeri_dahil()
    {
        var s = YukseliseHacimliDonus();
        var puan = new UyariPuanlayici().Degerlendir(s, s.Sayi - 1, UyumluUst).Single(u => u.Yon == Yon.Al).Puan;
        Assert.Single(new UyariPuanlayici(new UyariAyarlari { Esik = puan }).Degerlendir(s, s.Sayi - 1, UyumluUst), u => u.Yon == Yon.Al);
        Assert.DoesNotContain(new UyariPuanlayici(new UyariAyarlari { Esik = puan + 0.01m }).Degerlendir(s, s.Sayi - 1, UyumluUst), u => u.Yon == Yon.Al);
    }

    [Fact]
    public void Ust_dilim_uyumsuzsa_puan_10_duser()
    {
        var s = YukseliseHacimliDonus();
        var p = new UyariPuanlayici(new UyariAyarlari { Esik = 0 });
        var uyumlu = p.Degerlendir(s, s.Sayi - 1, UyumluUst).Single(u => u.Yon == Yon.Al).Puan;
        var ters = p.Degerlendir(s, s.Sayi - 1, new UstDilimDurumu(false, false, false)).Single(u => u.Yon == Yon.Al).Puan;
        Assert.Equal(10m, uyumlu - ters);
        var bilinmiyor = p.Degerlendir(s, s.Sayi - 1, UstDilimDurumu.Yok).Single(u => u.Yon == Yon.Al);
        Assert.Contains("Üst dilim", bilinmiyor.VeriYetersizBilesenler);
    }

    private static FormasyonTespiti SahteFormasyon(AnalizSerisi s, int i, FormasyonTuru tur, decimal guven = 1m) =>
        new(tur, s[i].Sembol, s[i].Dilim, i, s[i].Baslangic, new GuvenBilesenleri(guven, guven, guven), []);

    [Fact]
    public void Rsi_70_ustunde_al_verilmez()
    {
        var s = new SeriKurucu().Rota(1, 100m).Rota(80, 140m).Seri();   // kesintisiz yükseliş: RSI 100
        var i = s.Sayi - 1;
        var g = new UyariPuanlayici.SeriGostergeleri(s);
        var formasyon = new[] { SahteFormasyon(s, i, FormasyonTuru.YutanBoga) };
        Assert.Null(new UyariPuanlayici(new UyariAyarlari { Esik = 0 }).Puanla(g, i, Yon.Al, formasyon, UyumluUst));
        Assert.NotNull(new UyariPuanlayici(new UyariAyarlari { Esik = 0, RsiAsiriAlim = 101 }).Puanla(g, i, Yon.Al, formasyon, UyumluUst));
    }

    [Fact]
    public void Dusuk_guvenli_formasyon_tetik_olmaz()
    {
        var s = new SeriKurucu().Yatay(80, 100m).Seri();
        var i = s.Sayi - 1;
        var g = new UyariPuanlayici.SeriGostergeleri(s);
        var p = new UyariPuanlayici(new UyariAyarlari { Esik = 0 });
        Assert.Null(p.Puanla(g, i, Yon.Al, [SahteFormasyon(s, i, FormasyonTuru.Cekic, 0.49m)], UyumluUst));
        Assert.NotNull(p.Puanla(g, i, Yon.Al, [SahteFormasyon(s, i, FormasyonTuru.Cekic, 0.50m)], UyumluUst));
        Assert.Null(p.Puanla(g, i, Yon.Al, [SahteFormasyon(s, i, FormasyonTuru.YutanAyi)], UyumluUst)); // yön yanlış
    }

    [Fact]
    public void Birden_cok_tetik_tek_uyari_ve_tek_tetik_puani()
    {
        var s = YukseliseHacimliDonus();
        var i = s.Sayi - 1;
        var g = new UyariPuanlayici.SeriGostergeleri(s);
        var u = new UyariPuanlayici().Puanla(g, i, Yon.Al, [SahteFormasyon(s, i, FormasyonTuru.YutanBoga)], UyumluUst)!;
        Assert.True(u.Tetikler.Count >= 2);
        Assert.Equal(30m, u.Bilesenler.Single(b => b.Ad == "Tetik").Puan);
    }

    [Fact]
    public void Isinmamis_seride_uyari_yok_ve_veri_yetersiz()
    {
        var s = new SeriKurucu().Trend(40, 0.3m).Seri();
        var i = s.Sayi - 1;
        Assert.Empty(new UyariPuanlayici(new UyariAyarlari { Esik = 0 }).Degerlendir(s, i, UyumluUst));
        var g = new UyariPuanlayici.SeriGostergeleri(s);
        var (tetik, _, _) = new UyariPuanlayici().Tetik(g, i, Yon.Al, []);
        Assert.True(tetik.VeriYetersiz);
        Assert.True(new UyariPuanlayici().Trend(g, i, Yon.Al).VeriYetersiz);
    }

    [Fact]
    public void Gunluk_dilimde_puan_90_uzerinden_olceklenir()
    {
        var k5 = YukseliseHacimliDonus();
        var gun = k5.Mumlar.Select((m, n) => new Mum(m.Sembol, ZamanDilimi.BirGun, m.Baslangic.AddDays(n), m.Acilis, m.EnYuksek, m.EnDusuk, m.Kapanis, m.Hacim)).ToList();
        var s = new AnalizSerisi(gun);
        var u = Assert.Single(new UyariPuanlayici(new UyariAyarlari { Esik = 0 }).Degerlendir(s, s.Sayi - 1), x => x.Yon == Yon.Al);
        Assert.DoesNotContain(u.Bilesenler, b => b.Ad == "Üst dilim");
        Assert.Equal(90m, u.Bilesenler.Sum(b => b.EnCok));
        Assert.Equal(Math.Round(u.Bilesenler.Sum(b => b.Puan) * 100m / 90m, 2), u.Puan);
    }

    [Fact]
    public void Onerilen_stop_yuzde_1_ile_3_arasinda()
    {
        var p = new UyariPuanlayici();
        var sakin = new SeriKurucu().Yatay(30, 100m, 0.02m).Seri();   // ATR çok küçük → %1
        Assert.Equal(99.00m, p.OnerilenStop(sakin, sakin.Sayi - 1, Yon.Al, 100m));
        var oynak = new SeriKurucu().Rota(1, 100m);
        for (var n = 0; n < 9; n++) oynak.Rota(1, 110m).Rota(1, 100m);
        var o = oynak.Seri();                                          // 19 mum, ATR ~10 → %3
        Assert.NotNull(o.Atr[o.Sayi - 1]);
        Assert.Equal(97.00m, p.OnerilenStop(o, o.Sayi - 1, Yon.Al, 100m));
        Assert.Equal(103.00m, p.OnerilenStop(o, o.Sayi - 1, Yon.Sat, 100m));
        // Dışa yuvarlama %3'ü aşarsa içe yuvarlanır: 10,01 × %3 = 0,3003 → 9,7097; 9,70 (%3,1) değil 9,71 (%3,0).
        Assert.Equal(9.71m, p.OnerilenStop(o, o.Sayi - 1, Yon.Al, 10.01m));
        Assert.Equal(10.31m, p.OnerilenStop(o, o.Sayi - 1, Yon.Sat, 10.01m));
        foreach (var giris in new[] { 10.01m, 19.99m, 20.02m, 49.98m, 100.1m, 251.25m })
            foreach (var yon in new[] { Yon.Al, Yon.Sat })
                Assert.True(Math.Abs(giris - p.OnerilenStop(o, o.Sayi - 1, yon, giris)) <= 0.03m * giris, $"{giris} {yon}");
    }

    [Fact]
    public void Onceden_taranan_formasyonla_puanlama_ayni_sonucu_verir()
    {
        var k = new SeriKurucu().Rota(1, 100m);
        for (var n = 0; n < 34; n++) k.Rota(5, k.SonKapanis + 1.0m).Rota(3, k.SonKapanis - 0.6m);
        var s = k.Seri();
        var p = new UyariPuanlayici();
        for (var i = 200; i < s.Sayi; i++)
            Assert.Equal(p.Degerlendir(s, i).Select(u => (u.Yon, u.Puan)), p.Degerlendir(s, i, null, FormasyonTarayici.Tumu().IndekseKadar(s, i)).Select(u => (u.Yon, u.Puan)));
    }

    [Fact]
    public void Gecerlilik_suresi_dilime_gore()
    {
        var m = new Mum(new Sembol("TEST"), ZamanDilimi.BesDakika, new DateTimeOffset(2026, 11, 30, 7, 0, 0, TimeSpan.Zero), 1m, 1m, 1m, 1m, 1);
        Assert.Equal(m.Baslangic.AddMinutes(20), UyariPuanlayici.GecerlilikBitisi(m));
        var h = new Mum(m.Sembol, ZamanDilimi.BirSaat, m.Baslangic, 1m, 1m, 1m, 1m, 1);
        Assert.Equal(m.Baslangic.AddHours(3), UyariPuanlayici.GecerlilikBitisi(h));
    }

    [Fact]
    public void Pozitif_uyumsuzluk_bulunur()
    {
        var s = new SeriKurucu().Rota(1, 110m).Rota(16, 100m).Rota(8, 103m).Rota(20, 99.6m).Rota(5, 101m).Seri();
        var g = new UyariPuanlayici.SeriGostergeleri(s);
        var dipler = s.KesinPivotlar(s.Sayi - 1, PivotTuru.Dip).TakeLast(2).ToList();
        Assert.True(g.Rsi[dipler[0].Indeks] < 40 && g.Rsi[dipler[1].Indeks] > g.Rsi[dipler[0].Indeks], "ön koşul");
        Assert.True(UyariPuanlayici.Uyumsuzluk(g, s.Sayi - 1, Yon.Al));
        Assert.False(UyariPuanlayici.Uyumsuzluk(g, s.Sayi - 1, Yon.Sat));
    }
}
