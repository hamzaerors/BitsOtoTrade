using BitsOtoTrade.Analysis.Formasyonlar;

namespace BitsOtoTrade.UnitTests.Formasyonlar;

public sealed class MumFormasyonuTestleri
{
    private static SeriKurucu Dusus() => new SeriKurucu().Trend(25, -0.6m);
    private static SeriKurucu Yukselis() => new SeriKurucu().Trend(25, 0.6m);

    private static FormasyonTespiti? SonMumda(IFormasyonDedektoru d, SeriKurucu k)
    {
        var s = k.Seri();
        return d.Tara(s, s.Sayi - 1);
    }

    // ---- Çekiç ----
    private static SeriKurucu Cekic(SeriKurucu k, decimal onayKapanis = 0)
    {
        var p = k.SonKapanis;
        k.Mum(p, p + 0.25m, p - 1.6m, p + 0.2m); // gövde 0,2; üst fitil 0,05; alt fitil 1,6
        return k.Mum(p + 0.2m, p + 1.0m, p + 0.1m, onayKapanis == 0 ? p + 0.9m : onayKapanis, 2000);
    }

    [Fact]
    public void Cekic_dususten_sonra_onayla_bulunur()
    {
        var t = SonMumda(new CekicDedektoru(), Cekic(Dusus()));
        Assert.NotNull(t);
        Assert.Equal(FormasyonTuru.Cekic, t.Tur);
        Assert.Equal(Yon.Al, t.Yon);
        Assert.InRange(t.Guven.Toplam, 0.5m, 1m);
        Assert.Equal(3, t.Noktalar.Count);
    }

    [Fact]
    public void Cekic_hacimsiz_onayla_da_bulunur_ama_guveni_dusuk()
    {
        var hacimli = SonMumda(new CekicDedektoru(), Cekic(Dusus()))!;
        var k = Dusus(); var p = k.SonKapanis;
        k.Mum(p, p + 0.25m, p - 1.6m, p + 0.2m).Mum(p + 0.2m, p + 1.0m, p + 0.1m, p + 0.9m, 500);
        var hacimsiz = SonMumda(new CekicDedektoru(), k)!;
        Assert.True(hacimsiz.Guven.Hacim < hacimli.Guven.Hacim);
    }

    [Fact]
    public void Cekic_onay_mumu_yoksa_bulunmaz()
    {
        var p = Dusus().SonKapanis;
        Assert.Null(SonMumda(new CekicDedektoru(), Cekic(Dusus(), onayKapanis: p + 0.1m)));
    }

    [Fact]
    public void Cekic_alt_fitil_kisaysa_bulunmaz()
    {
        // Yalnız alt fitil kuralı bozuk: gövde 0,4, alt fitil 0,7 (< 2 × gövde), üst fitil 0,05, aralık 1,15 (≥ 0,8 ATR),
        // gövde/aralık 0,35'in altında. Diğer bütün koşullar sağlanıyor.
        var k = Dusus(); var p = k.SonKapanis;
        k.Mum(p, p + 0.45m, p - 0.7m, p + 0.4m).Mum(p + 0.4m, p + 1.2m, p + 0.3m, p + 1.1m, 2000);
        Assert.Null(SonMumda(new CekicDedektoru(), k));
    }

    [Fact]
    public void Cekic_onceki_dusus_yoksa_bulunmaz() =>
        Assert.Null(SonMumda(new CekicDedektoru(), Cekic(Yukselis())));

    // ---- Yutan boğa / ayı ----
    private static SeriKurucu YutanBoga(SeriKurucu k, decimal ikinciKapanis)
    {
        var p = k.SonKapanis;
        k.Mum(p, p + 0.1m, p - 0.7m, p - 0.6m);                       // düşen, gövde 0,6
        return k.Mum(p - 0.65m, ikinciKapanis + 0.1m, p - 0.75m, ikinciKapanis, 2000);
    }

    [Fact]
    public void Yutan_boga_bulunur()
    {
        var k = Dusus(); var p = k.SonKapanis;
        var t = SonMumda(new YutanDedektoru(Yon.Al), YutanBoga(k, p + 0.5m));
        Assert.Equal(FormasyonTuru.YutanBoga, t?.Tur);
        Assert.Equal(4, t!.Noktalar.Count);
    }

    [Fact]
    public void Yutan_boga_kucuk_govdeyle_bulunmaz()
    {
        var k = Dusus(); var p = k.SonKapanis;
        Assert.Null(SonMumda(new YutanDedektoru(Yon.Al), YutanBoga(k, p - 0.1m))); // 1. gövdeyi kapsamıyor
    }

    [Fact]
    public void Yutan_boga_yukseliste_bulunmaz()
    {
        var k = Yukselis(); var p = k.SonKapanis;
        Assert.Null(SonMumda(new YutanDedektoru(Yon.Al), YutanBoga(k, p + 0.5m)));
    }

    [Fact]
    public void Yutan_ayi_yukselisten_sonra_bulunur_dususte_bulunmaz()
    {
        static SeriKurucu Ayi(SeriKurucu k)
        {
            var p = k.SonKapanis;
            k.Mum(p, p + 0.7m, p - 0.1m, p + 0.6m);
            return k.Mum(p + 0.65m, p + 0.75m, p - 0.6m, p - 0.5m, 2000);
        }
        Assert.Equal(FormasyonTuru.YutanAyi, SonMumda(new YutanDedektoru(Yon.Sat), Ayi(Yukselis()))?.Tur);
        Assert.Null(SonMumda(new YutanDedektoru(Yon.Sat), Ayi(Dusus())));
        Assert.Null(SonMumda(new YutanDedektoru(Yon.Al), Ayi(Yukselis()))); // renk yanlış
    }

    // ---- Sabah / akşam yıldızı ----
    private static SeriKurucu Sabah(SeriKurucu k, decimal ucuncuKapanis)
    {
        var p = k.SonKapanis;
        k.Mum(p, p + 0.1m, p - 1.3m, p - 1.2m);                 // uzun düşen, gövde 1,2, orta p − 0,6
        k.Mum(p - 1.3m, p - 1.2m, p - 1.5m, p - 1.25m);         // yıldız, gövde 0,05
        return k.Mum(p - 1.2m, ucuncuKapanis + 0.1m, p - 1.3m, ucuncuKapanis, 2000);
    }

    [Fact]
    public void Sabah_yildizi_bulunur()
    {
        var k = Dusus(); var p = k.SonKapanis;
        var t = SonMumda(new YildizDedektoru(Yon.Al), Sabah(k, p - 0.3m));
        Assert.Equal(FormasyonTuru.SabahYildizi, t?.Tur);
        Assert.Equal(p - 1.5m, t!.GecersizlikSeviyesi);
    }

    [Fact]
    public void Sabah_yildizi_ucuncu_mum_ortayi_gecmezse_bulunmaz()
    {
        var k = Dusus(); var p = k.SonKapanis;
        Assert.Null(SonMumda(new YildizDedektoru(Yon.Al), Sabah(k, p - 0.8m)));
    }

    [Fact]
    public void Sabah_yildizi_yildiz_govdesi_buyukse_bulunmaz()
    {
        var k = Dusus(); var p = k.SonKapanis;
        k.Mum(p, p + 0.1m, p - 1.3m, p - 1.2m);
        k.Mum(p - 1.2m, p - 0.7m, p - 1.6m, p - 0.75m);  // gövde 0,45 > 0,36 ve ortaya değiyor
        k.Mum(p - 0.8m, p - 0.2m, p - 0.9m, p - 0.3m);
        Assert.Null(SonMumda(new YildizDedektoru(Yon.Al), k));
    }

    [Fact]
    public void Aksam_yildizi_yukselisten_sonra_bulunur()
    {
        var k = Yukselis(); var p = k.SonKapanis;
        k.Mum(p, p + 1.3m, p - 0.1m, p + 1.2m);
        k.Mum(p + 1.3m, p + 1.5m, p + 1.2m, p + 1.25m);
        k.Mum(p + 1.2m, p + 1.3m, p + 0.2m, p + 0.3m, 2000);
        Assert.Equal(FormasyonTuru.AksamYildizi, SonMumda(new YildizDedektoru(Yon.Sat), k)?.Tur);
        Assert.Null(SonMumda(new YildizDedektoru(Yon.Al), k));
    }

    // ---- Ortak ----
    [Fact]
    public void Gelecege_bakmaz_kesik_seride_ayni_sonuc()
    {
        var k = Cekic(Dusus()).Trend(10, 0.5m); // formasyondan sonra 10 mum daha
        var tam = k.Seri();
        var i = tam.Sayi - 11;                   // onay mumu
        var kesik = new AnalizSerisi([.. tam.Mumlar.Take(i + 1)]);
        Assert.Equal(new CekicDedektoru().Tara(kesik, i), new CekicDedektoru().Tara(tam, i), new TespitKarsilastirici());
        Assert.NotNull(new CekicDedektoru().Tara(tam, i));
    }

    [Fact]
    public void Veri_yetersizse_tespit_yok()
    {
        var k = new SeriKurucu().Trend(5, -0.6m);
        Cekic(k);
        Assert.Null(SonMumda(new CekicDedektoru(), k)); // ATR yok
    }

    [Fact]
    public void Tarayici_tum_seride_formasyonlari_bulur()
    {
        var k = Cekic(Dusus());
        var bulunan = FormasyonTarayici.Tumu().TumSeri(k.Seri());
        Assert.Contains(bulunan, t => t.Tur == FormasyonTuru.Cekic && t.TamamlanmaIndeksi == k.Sayi - 1);
    }

    private sealed class TespitKarsilastirici : IEqualityComparer<FormasyonTespiti?>
    {
        public bool Equals(FormasyonTespiti? x, FormasyonTespiti? y) =>
            x is null ? y is null : y is not null && x.Tur == y.Tur && x.TamamlanmaIndeksi == y.TamamlanmaIndeksi
                && x.Guven == y.Guven && x.Noktalar.SequenceEqual(y.Noktalar);

        public int GetHashCode(FormasyonTespiti? obj) => obj?.TamamlanmaIndeksi ?? 0;
    }
}
