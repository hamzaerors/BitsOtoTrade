using BitsOtoTrade.Application.Mumlar;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.Mumlar;

public sealed class MumToplayiciTestleri
{
    private static readonly Sembol Thyao = new("THYAO");
    private static readonly Sembol Garan = new("GARAN");
    private static readonly DateOnly Pazartesi = new(2026, 11, 30);
    private static readonly DateOnly OrnekYarimGun = new(2026, 12, 2);
    private static readonly DateOnly OrnekTatil = new(2026, 12, 1);

    private static SeansTakvimi Takvim() => new([OrnekTatil], [OrnekYarimGun]);

    // i. 5 dakikalık mum: açılış 100+i, kapanış 100+i+0,5, aralık ±1, hacim 10+i. Saatlik değerler elle hesaplanabilir.
    private static Mum Bes(DateOnly tarih, int saat, int dakika, Sembol? sembol = null, decimal kaydir = 0m)
    {
        var i = ((saat - 10) * 60 + dakika) / 5;
        var acilis = 100m + i + kaydir;
        var kapanis = acilis + 0.5m;
        return new Mum(sembol ?? Thyao, ZamanDilimi.BesDakika, IstanbulSaati.Utc(tarih, new TimeOnly(saat, dakika)),
            acilis, kapanis + 0.5m, acilis - 0.5m, kapanis, 10 + i);
    }

    private static IEnumerable<Mum> Gun(DateOnly tarih, int bitisSaati, int bitisDakikasi)
    {
        for (var t = new TimeOnly(10, 0); t < new TimeOnly(bitisSaati, bitisDakikasi); t = t.AddMinutes(5))
            yield return Bes(tarih, t.Hour, t.Minute);
    }

    [Fact]
    public void Tam_gunde_96_mumdan_8_saatlik_mum()
    {
        var toplayici = new MumToplayici(Takvim());
        var saatlikler = Gun(Pazartesi, 18, 0).SelectMany(m => toplayici.Ekle(m).KapananSaatlikMumlar).ToList();

        Assert.Equal(8, saatlikler.Count);
        Assert.All(saatlikler, m => Assert.Equal(ZamanDilimi.BirSaat, m.Dilim));
        Assert.Equal(Enumerable.Range(10, 8).Select(h => IstanbulSaati.Utc(Pazartesi, new TimeOnly(h, 0))),
            saatlikler.Select(m => m.Baslangic));

        // 10:00 aralığı: i = 0..11.
        var ilk = saatlikler[0];
        Assert.Equal(100m, ilk.Acilis);        // i=0 açılışı
        Assert.Equal(111.5m, ilk.Kapanis);     // i=11 kapanışı
        Assert.Equal(112m, ilk.EnYuksek);      // i=11 en yükseği
        Assert.Equal(99.5m, ilk.EnDusuk);      // i=0 en düşüğü
        Assert.Equal(Enumerable.Range(0, 12).Sum(i => 10L + i), ilk.Hacim);

        // Son aralık (17:00) gün bitmeden, 17:55 mumuyla kapanır.
        Assert.Equal(Enumerable.Range(84, 12).Sum(i => 10L + i), saatlikler[^1].Hacim);
        Assert.Empty(toplayici.GunuKapat(Pazartesi));
    }

    [Fact]
    public void Yarim_gunde_son_saatlik_mum_yarim_saat()
    {
        var toplayici = new MumToplayici(Takvim());
        var saatlikler = Gun(OrnekYarimGun, 12, 30).SelectMany(m => toplayici.Ekle(m).KapananSaatlikMumlar).ToList();

        Assert.Equal(3, saatlikler.Count);
        Assert.Equal(IstanbulSaati.Utc(OrnekYarimGun, new TimeOnly(12, 0)), saatlikler[^1].Baslangic);
        Assert.Equal(Enumerable.Range(24, 6).Sum(i => 10L + i), saatlikler[^1].Hacim); // 12:00–12:25, 6 mum
    }

    [Fact]
    public void Saatlik_mum_sonraki_araliktan_mum_gelince_de_kapanir()
    {
        var toplayici = new MumToplayici(Takvim());
        toplayici.Ekle(Bes(Pazartesi, 10, 0));
        toplayici.Ekle(Bes(Pazartesi, 10, 5));

        var sonuc = toplayici.Ekle(Bes(Pazartesi, 11, 0));

        var saatlik = Assert.Single(sonuc.KapananSaatlikMumlar);
        Assert.Equal(IstanbulSaati.Utc(Pazartesi, new TimeOnly(10, 0)), saatlik.Baslangic);
        Assert.Equal(21L, saatlik.Hacim); // yalnız iki parça: 10 + 11
        Assert.Equal(10, sonuc.EksikBesDakikalikBaslangiclar.Count); // 10:10–10:55
    }

    [Fact]
    public void Gun_sonu_acik_araligi_kapatir()
    {
        var toplayici = new MumToplayici(Takvim());
        toplayici.Ekle(Bes(Pazartesi, 17, 0));
        toplayici.Ekle(Bes(Pazartesi, 17, 5));

        var kapanan = Assert.Single(toplayici.GunuKapat(Pazartesi));
        Assert.Equal(IstanbulSaati.Utc(Pazartesi, new TimeOnly(17, 0)), kapanan.Baslangic);
        Assert.Empty(toplayici.GunuKapat(Pazartesi));
    }

    [Fact]
    public void Gunun_ilk_mumu_gec_gelirse_bastaki_eksikler_bildirilir()
    {
        var toplayici = new MumToplayici(Takvim());
        var sonuc = toplayici.Ekle(Bes(Pazartesi, 10, 10));

        Assert.Equal(MumKabulDurumu.Yeni, sonuc.Durum);
        Assert.Equal([IstanbulSaati.Utc(Pazartesi, new TimeOnly(10, 0)), IstanbulSaati.Utc(Pazartesi, new TimeOnly(10, 5))],
            sonuc.EksikBesDakikalikBaslangiclar);
    }

    [Fact]
    public void Ayni_mum_ikinci_kez_yok_sayilir_farkli_ise_duzeltilir()
    {
        var toplayici = new MumToplayici(Takvim());
        toplayici.Ekle(Bes(Pazartesi, 10, 0));

        Assert.Equal(MumKabulDurumu.AyniTekrar, toplayici.Ekle(Bes(Pazartesi, 10, 0)).Durum);
        Assert.Equal(MumKabulDurumu.Duzeltildi, toplayici.Ekle(Bes(Pazartesi, 10, 0, kaydir: 2m)).Durum);

        var saatlik = Gun(Pazartesi, 11, 0).Skip(1).SelectMany(m => toplayici.Ekle(m).KapananSaatlikMumlar).Single();
        Assert.Equal(102m, saatlik.Acilis); // düzeltilmiş 10:00 mumu kullanıldı
    }

    [Fact]
    public void Acik_araliktaki_boslugu_dolduran_gec_mum_saatlige_katilir()
    {
        var toplayici = new MumToplayici(Takvim());
        toplayici.Ekle(Bes(Pazartesi, 10, 0));
        toplayici.Ekle(Bes(Pazartesi, 10, 10));

        var gec = toplayici.Ekle(Bes(Pazartesi, 10, 5));
        Assert.Equal(MumKabulDurumu.Gecikmis, gec.Durum);

        var saatlik = Assert.Single(toplayici.GunuKapat(Pazartesi));
        Assert.Equal(10L + 11 + 12, saatlik.Hacim);
    }

    [Fact]
    public void Kapanmis_araliga_gec_gelen_mum_saatligi_degistirmez()
    {
        var toplayici = new MumToplayici(Takvim());
        toplayici.Ekle(Bes(Pazartesi, 10, 0));
        var kapanan = toplayici.Ekle(Bes(Pazartesi, 11, 0)).KapananSaatlikMumlar.Single();

        var gec = toplayici.Ekle(Bes(Pazartesi, 10, 30));

        Assert.Equal(MumKabulDurumu.Gecikmis, gec.Durum);
        Assert.Empty(gec.KapananSaatlikMumlar);
        Assert.Equal(10L, kapanan.Hacim);
    }

    [Fact]
    public void Paylar_birbirinden_bagimsiz_toplanir()
    {
        var toplayici = new MumToplayici(Takvim());
        toplayici.Ekle(Bes(Pazartesi, 10, 0, Thyao));
        var garan = toplayici.Ekle(Bes(Pazartesi, 10, 0, Garan));

        Assert.Equal(MumKabulDurumu.Yeni, garan.Durum);
        Assert.Equal(2, toplayici.GunuKapat(Pazartesi).Count);
    }

    [Fact]
    public void Onceki_gunun_acik_araligi_yeni_gunun_ilk_mumuyla_kapanir()
    {
        var toplayici = new MumToplayici(Takvim());
        toplayici.Ekle(Bes(new DateOnly(2026, 11, 27), 17, 50)); // cuma, gün sonu kapatılmadı

        var sonuc = toplayici.Ekle(Bes(Pazartesi, 10, 0));

        var kapanan = Assert.Single(sonuc.KapananSaatlikMumlar);
        Assert.Equal(IstanbulSaati.Utc(new DateOnly(2026, 11, 27), new TimeOnly(17, 0)), kapanan.Baslangic);
        Assert.Empty(sonuc.EksikBesDakikalikBaslangiclar); // eksikler gün sınırını aşmaz
    }

    [Theory]
    [InlineData(9, 55, "sürekli işlem dışında")]
    [InlineData(18, 0, "sürekli işlem dışında")]
    [InlineData(10, 2, "ızgaraya oturmuyor")]
    public void Seans_disi_ya_da_hizasiz_mum_reddedilir(int saat, int dakika, string neden)
    {
        var mum = new Mum(Thyao, ZamanDilimi.BesDakika, IstanbulSaati.Utc(Pazartesi, new TimeOnly(saat, dakika)), 1m, 1m, 1m, 1m, 1);
        var sonuc = new MumToplayici(Takvim()).Ekle(mum);
        Assert.Equal(MumKabulDurumu.Reddedildi, sonuc.Durum);
        Assert.Contains(neden, sonuc.RedNedeni);
    }

    [Fact]
    public void Tatil_ve_yanlis_dilim_reddedilir()
    {
        var toplayici = new MumToplayici(Takvim());
        Assert.Equal(MumKabulDurumu.Reddedildi, toplayici.Ekle(Bes(OrnekTatil, 10, 0)).Durum);
        var saatlik = new Mum(Thyao, ZamanDilimi.BirSaat, IstanbulSaati.Utc(Pazartesi, new TimeOnly(10, 0)), 1m, 1m, 1m, 1m, 1);
        Assert.Equal(MumKabulDurumu.Reddedildi, toplayici.Ekle(saatlik).Durum);
    }
}
