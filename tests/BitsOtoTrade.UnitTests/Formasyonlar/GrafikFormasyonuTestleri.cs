using BitsOtoTrade.Analysis.Formasyonlar;

namespace BitsOtoTrade.UnitTests.Formasyonlar;

/// <summary>
/// Grafik formasyonları. Diziler <see cref="SeriKurucu.Rota"/> ile kurulur: mum başına ~0,3 TL hareket ve 0,15 fitil,
/// yani ATR ≈ 0,6. "Aynı seviye" ±0,3, kırılım payı 0,12.
/// </summary>
public sealed class GrafikFormasyonuTestleri
{
    private static FormasyonTespiti? Ilk(IFormasyonDedektoru d, AnalizSerisi s) =>
        Enumerable.Range(0, s.Sayi).Select(i => d.Tara(s, i)).OfType<FormasyonTespiti>().FirstOrDefault();

    private static List<FormasyonTespiti> Hepsi(IFormasyonDedektoru d, AnalizSerisi s) =>
        [.. Enumerable.Range(0, s.Sayi).Select(i => d.Tara(s, i)).OfType<FormasyonTespiti>()];

    // ---- İkili dip / tepe ----
    private static SeriKurucu IkiliDip(decimal ikinciDip = 100.1m, decimal boyun = 103m) =>
        new SeriKurucu().Rota(1, 110m).Rota(33, 100m).Rota(10, boyun).Rota(10, ikinciDip).Rota(12, boyun + 1m);

    [Fact]
    public void Ikili_dip_bulunur_hedef_ve_noktalar_dogru()
    {
        var s = IkiliDip().Seri();
        var t = Ilk(new IkiliDedektoru(Yon.Al), s);
        Assert.NotNull(t);
        Assert.Equal(103.15m, t.KirilanSeviye);                     // boyun = tepe mumun en yükseği
        Assert.True(s[t.TamamlanmaIndeksi].Kapanis >= 103.15m + 0.2m * s.Atr[t.TamamlanmaIndeksi]!.Value);
        Assert.True(s[t.TamamlanmaIndeksi - 1].Kapanis < t.KirilanSeviye + 0.2m * s.Atr[t.TamamlanmaIndeksi]!.Value);
        Assert.Equal(["D1", "Boyun", "D2", "Kırılım"], t.Noktalar.Select(n => n.Etiket));
        Assert.True(t.Hedef > t.KirilanSeviye);
        Assert.Single(Hepsi(new IkiliDedektoru(Yon.Al), s));          // aynı formasyon her mumda yeniden bulunmaz
    }

    [Fact]
    public void Ikili_dip_dipler_esit_degilse_bulunmaz() =>
        Assert.Null(Ilk(new IkiliDedektoru(Yon.Al), IkiliDip(ikinciDip: 101.5m).Seri()));

    [Fact]
    public void Ikili_dip_boyun_alcaksa_bulunmaz()
    {
        // Kural ATR'ye göre ölçeklenir: yavaş harekette ATR de küçülür. Ön koşulu testin içinde doğrula:
        // formasyon yüksekliği, kırılım mumundaki 2 × ATR'den küçük olmalı.
        var s = IkiliDip(boyun: 100.4m).Seri();
        var kirilim = Enumerable.Range(45, s.Sayi - 45).First(i => s[i].Kapanis > 100.55m);
        Assert.True(100.55m - 99.925m < 2m * s.Atr[kirilim]!.Value, $"ön koşul: ATR {s.Atr[kirilim]}");
        Assert.Null(Ilk(new IkiliDedektoru(Yon.Al), s));
    }

    [Fact]
    public void Ikili_dip_kirilim_olmadan_bulunmaz()
    {
        var k = new SeriKurucu().Rota(1, 110m).Rota(33, 100m).Rota(10, 103m).Rota(10, 100.1m).Rota(6, 102.5m);
        Assert.Null(Ilk(new IkiliDedektoru(Yon.Al), k.Seri()));
    }

    [Fact]
    public void Ikili_tepe_bulunur_ikili_dip_dedektoru_bulmaz()
    {
        var s = new SeriKurucu().Rota(1, 90m).Rota(33, 100m).Rota(10, 97m).Rota(10, 99.9m).Rota(12, 96m).Seri();
        Assert.Equal(FormasyonTuru.IkiliTepe, Ilk(new IkiliDedektoru(Yon.Sat), s)?.Tur);
        Assert.Null(Ilk(new IkiliDedektoru(Yon.Al), s));
    }

    [Fact]
    public void Basarisiz_kirilim_isaretlenir()
    {
        var k = IkiliDip();
        var tamam = Ilk(new IkiliDedektoru(Yon.Al), k.Seri())!;
        // Kırılımdan hemen sonra boynun altına dönüş: seriyi kırılım mumunda kesip iki düşük kapanış ekle.
        var kesik = new SeriKurucu();
        foreach (var m in k.Seri().Mumlar.Take(tamam.TamamlanmaIndeksi + 1)) kesik.Mum(m.Acilis, m.EnYuksek, m.EnDusuk, m.Kapanis, m.Hacim);
        kesik.Rota(2, 102m);
        Assert.True(tamam.BasarisizKirilimMi(kesik.Seri()));
        var devam = new SeriKurucu();
        foreach (var m in k.Seri().Mumlar.Take(tamam.TamamlanmaIndeksi + 1)) devam.Mum(m.Acilis, m.EnYuksek, m.EnDusuk, m.Kapanis, m.Hacim);
        devam.Rota(2, 104m);
        Assert.False(tamam.BasarisizKirilimMi(devam.Seri()));
        Assert.Null(tamam.BasarisizKirilimMi(k.Seri().Mumlar.Count > tamam.TamamlanmaIndeksi + 2 ? new AnalizSerisi([.. k.Seri().Mumlar.Take(tamam.TamamlanmaIndeksi + 1)]) : k.Seri()));
    }

    // ---- Direnç kırılımı ----
    private static SeriKurucu Direnc(long kirilimHacmi) =>
        new SeriKurucu().Rota(25, 100m).Rota(8, 103m).Rota(8, 101m).Rota(8, 103m).Rota(8, 101m).Rota(6, 102.8m)
            .Mum(102.8m, 104.1m, 102.7m, 104m, kirilimHacmi);

    [Fact]
    public void Direnc_kirilimi_hacimle_bulunur()
    {
        var s = Direnc(3000).Seri();
        var t = new DirencKirilimiDedektoru().Tara(s, s.Sayi - 1);
        Assert.NotNull(t);
        Assert.Equal(103.15m, t.KirilanSeviye);
        Assert.True(t.Noktalar.Count(n => n.Etiket.StartsWith("Temas")) >= 2);
    }

    [Fact]
    public void Direnc_kirilimi_hacimsiz_bulunmaz()
    {
        var s = Direnc(1100).Seri();
        Assert.Null(new DirencKirilimiDedektoru().Tara(s, s.Sayi - 1));
    }

    [Fact]
    public void Direnc_tek_temasla_bulunmaz()
    {
        var s = new SeriKurucu().Rota(25, 100m).Rota(8, 103m).Rota(20, 100.5m).Rota(5, 102.8m)
            .Mum(102.8m, 104.1m, 102.7m, 104m, 3000).Seri();
        Assert.Null(new DirencKirilimiDedektoru().Tara(s, s.Sayi - 1));
    }

    // ---- Ters omuz-baş-omuz ----
    private static SeriKurucu TersObo(decimal bas = 98m, decimal sagOmuz = 100m) =>
        new SeriKurucu().Rota(1, 110m).Rota(30, 100m).Rota(8, 102.5m).Rota(10, bas).Rota(10, 102.5m).Rota(8, sagOmuz).Rota(10, 104m);

    [Fact]
    public void Ters_obo_bulunur()
    {
        var s = TersObo().Seri();
        var t = Ilk(new TersOboDedektoru(), s);
        Assert.NotNull(t);
        Assert.Equal(["Sol omuz", "Boyun 1", "Baş", "Boyun 2", "Sağ omuz", "Kırılım"], t.Noktalar.Select(n => n.Etiket));
        Assert.Equal(97.85m, t.Noktalar[2].Fiyat);
    }

    [Fact]
    public void Ters_obo_bas_derin_degilse_bulunmaz() =>
        Assert.Null(Ilk(new TersOboDedektoru(), TersObo(bas: 99.8m).Seri()));

    [Fact]
    public void Ters_obo_bas_mumu_en_yuksek_oldugunda_hata_vermez()
    {
        // Gerçek veride (Yahoo, T25) görüldü: baş mumunun uzun üst fitili iki boyun aralığının da en yükseği olunca boyun tepeleri
        // aynı mum çıkıyor ve eğim sıfıra bölünüyordu. Böyle bir "boyun" formasyon sayılmaz; tarama hatasız sürmeli.
        var s = new SeriKurucu().Rota(1, 110m).Rota(30, 100m).Rota(8, 102.5m).Rota(9, 98m).Mum(98m, 107m, 97m, 98.1m)
            .Rota(10, 102.5m).Rota(8, 100m).Rota(10, 104m).Seri();
        var hata = Record.Exception(() => FormasyonTarayici.Tumu().TumSeri(s));
        Assert.Null(hata);
    }

    [Fact]
    public void Ters_obo_omuzlar_esit_degilse_bulunmaz() =>
        Assert.Null(Ilk(new TersOboDedektoru(), TersObo(sagOmuz: 101.5m).Seri()));

    // ---- Boğa bayrağı ----
    private static SeriKurucu Bayrak(decimal bayrakDibi = 104.5m, long kirilimHacmi = 4000, decimal direkTepesi = 106m)
    {
        var k = new SeriKurucu().Rota(30, 100m, 1000).Rota(6, direkTepesi, 3000);      // direk
        k.Rota(4, bayrakDibi, 600).Rota(3, bayrakDibi + 0.6m, 600).Rota(3, bayrakDibi, 600); // bayrak
        var p = k.SonKapanis;
        return k.Mum(p, direkTepesi - 0.2m, p - 0.1m, direkTepesi - 0.3m, kirilimHacmi);
    }

    [Fact]
    public void Boga_bayragi_bulunur()
    {
        var s = Bayrak().Seri();
        var t = new BogaBayragiDedektoru().Tara(s, s.Sayi - 1);
        Assert.NotNull(t);
        Assert.Equal(7, t.Noktalar.Count);
        Assert.True(t.Hedef > s[s.Sayi - 1].Kapanis);
    }

    [Fact]
    public void Boga_bayragi_derin_geri_cekilmede_bulunmaz()
    {
        // Yatay bayrak; tek fark ortadaki mumun fitilinin direğin yarısından derine (102,5) inmesi.
        // Aynı dizi derin fitil olmadan bulunuyor, yani testi yalnız geri çekilme kuralı belirliyor.
        static AnalizSerisi Kur(decimal ortaDip)
        {
            var k = new SeriKurucu().Rota(30, 100m, 1000).Rota(6, 106m, 3000);
            for (var n = 0; n < 10; n++)
            {
                var (a, c) = n % 2 == 0 ? (105.4m, 105.2m) : (105.2m, 105.4m);
                k.Mum(a, 105.6m, n == 5 ? ortaDip : 105.0m, c, 600);
            }
            return k.Mum(105.4m, 106.2m, 105.3m, 106.1m, 4000).Seri();
        }
        var sig = Kur(105.0m);
        Assert.NotNull(new BogaBayragiDedektoru().Tara(sig, sig.Sayi - 1));
        var derin = Kur(102.5m);
        Assert.Null(new BogaBayragiDedektoru().Tara(derin, derin.Sayi - 1));
    }

    [Fact]
    public void Boga_bayragi_kisa_direkte_bulunmaz()
    {
        var s = Bayrak(bayrakDibi: 101.2m, direkTepesi: 101.6m).Seri();
        Assert.Null(new BogaBayragiDedektoru().Tara(s, s.Sayi - 1));
    }

    [Fact]
    public void Boga_bayragi_hacimsiz_kirilimda_bulunmaz()
    {
        var s = Bayrak(kirilimHacmi: 900).Seri();
        Assert.Null(new BogaBayragiDedektoru().Tara(s, s.Sayi - 1));
    }

    // ---- Yükselen üçgen ----
    private static SeriKurucu Ucgen(decimal ikinciDip = 101.5m, long kirilimHacmi = 3000) =>
        new SeriKurucu().Rota(25, 100m).Rota(6, 104m).Rota(6, 100m).Rota(6, 104m).Rota(6, ikinciDip).Rota(6, 104m).Rota(4, 102.8m).Rota(3, 103.8m)
            .Mum(103.8m, 104.9m, 103.7m, 104.8m, kirilimHacmi);

    [Fact]
    public void Yukselen_ucgen_bulunur()
    {
        var s = Ucgen().Seri();
        var t = new YukselenUcgenDedektoru().Tara(s, s.Sayi - 1);
        Assert.NotNull(t);
        Assert.Equal(104.15m, t.KirilanSeviye);
        Assert.True(t.Noktalar.Count(n => n.Etiket.StartsWith("Destek")) >= 2);
    }

    [Fact]
    public void Yukselen_ucgen_dipler_yukselmezse_bulunmaz()
    {
        var s = Ucgen(ikinciDip: 100.1m).Seri();
        Assert.Null(new YukselenUcgenDedektoru().Tara(s, s.Sayi - 1));
    }

    [Fact]
    public void Yukselen_ucgen_hacimsiz_kirilimda_bulunmaz()
    {
        var s = Ucgen(kirilimHacmi: 1000).Seri();
        Assert.Null(new YukselenUcgenDedektoru().Tara(s, s.Sayi - 1));
    }

    // ---- Ortak ----
    [Fact]
    public void Grafik_formasyonlari_gelecege_bakmaz()
    {
        var tam = TersObo().Rota(15, 108m).Seri();
        var t = Ilk(new TersOboDedektoru(), tam)!;
        var kesik = new AnalizSerisi([.. tam.Mumlar.Take(t.TamamlanmaIndeksi + 1)]);
        var t2 = new TersOboDedektoru().Tara(kesik, t.TamamlanmaIndeksi);
        Assert.NotNull(t2);
        Assert.Equal(t.Guven, t2.Guven);
        Assert.Equal(t.Noktalar, t2.Noktalar);
    }

    [Fact]
    public void Tarayici_11_dedektor_icerir()
    {
        var s = IkiliDip().Seri();
        var bulunan = FormasyonTarayici.Tumu().TumSeri(s);
        Assert.Contains(bulunan, t => t.Tur == FormasyonTuru.IkiliDip);
        Assert.Equal(11, Enum.GetValues<FormasyonTuru>().Length);
    }
}
