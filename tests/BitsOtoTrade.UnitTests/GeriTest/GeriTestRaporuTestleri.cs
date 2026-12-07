using BitsOtoTrade.Adapters.Simulation.GeriTest;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.GeriTest;

/// <summary>PRJ-0004 T26: ekrandan geri test: gidiş-dönüş eşleme, istek sınırları, dönem seçimi ve rapor.</summary>
public sealed class GeriTestRaporuTestleri
{
    private static readonly DateTimeOffset An = new(2026, 12, 1, 8, 0, 0, TimeSpan.Zero);
    private static readonly Sembol Thy = new("THYAO"), Gar = new("GARAN");

    private static Gerceklesme G(Sembol s, IslemYonu yon, long adet, decimal fiyat, decimal kom, int dk, string neden = "AL uyarısı", long? uyari = null) =>
        new(Guid.NewGuid(), s, yon, adet, fiyat, kom, An.AddMinutes(dk), neden, uyari);

    [Fact]
    public void Gidis_donus_kismi_satislari_tek_islemde_toplar_acik_pozisyonu_almaz()
    {
        var islemler = GidisDonusler.Olustur([
            G(Thy, IslemYonu.Al, 100, 300m, 9m, 0, uyari: 7),
            G(Gar, IslemYonu.Al, 10, 140m, 0.5m, 5),
            G(Thy, IslemYonu.Sat, 50, 306m, 4.5m, 30, "kısmi kâr alma (R-06)"),
            G(Thy, IslemYonu.Sat, 50, 302m, 4.5m, 60, "gün sonu"),
            G(Thy, IslemYonu.Al, 10, 301m, 1m, 90),                       // test sonunda açık: listeye girmez
            G(Gar, IslemYonu.Sat, 10, 139m, 0.5m, 20, "sat uyarısı"),
        ]);
        Assert.Equal(2, islemler.Count);
        var t = islemler[0];
        Assert.Equal(("THYAO", 100L, 300m, 304m, 2), (t.Sembol, t.Adet, t.AlisFiyati, t.SatisFiyati, t.SatisSayisi));
        Assert.Equal((400m, 18m, 382m), (t.Brut, t.Komisyon, t.Net));    // 50×306 + 50×302 − 100×300; 9 + 4,5 + 4,5
        Assert.Equal(("gün sonu", 7L), (t.CikisNedeni, t.UyariId));
        Assert.Equal(An.AddMinutes(60), t.Satis);
        var g = islemler[1];
        Assert.Equal(("GARAN", -10m, 1m, -11m), (g.Sembol, g.Brut, g.Komisyon, g.Net));
    }

    [Theory]
    [InlineData("", "En az bir pay")]
    [InlineData("TH,GARAN", "Geçersiz pay kodu: TH")]
    [InlineData("A1,B2,C3,D4,E5,F6,G7,H8,I9,J10,K11", "En çok 10 pay")]
    public void Istek_pay_listesi_dogrulanir(string paylar, string beklenen)
    {
        var hata = GeriTestKurallari.Dogrula(paylar.Split(',', StringSplitOptions.RemoveEmptyEntries), null, null, 100_000m, null, new DateOnly(2026, 12, 7), out _);
        Assert.NotNull(hata);
        Assert.Contains(beklenen, hata);
    }

    [Fact]
    public void Istek_tutar_oran_ve_tarihleri_denetler_oran_bossa_pay_basina_esit_boler()
    {
        var bugun = new DateOnly(2026, 12, 7);
        Assert.NotNull(GeriTestKurallari.Dogrula(["THYAO"], null, null, 500m, null, bugun, out _));
        Assert.NotNull(GeriTestKurallari.Dogrula(["THYAO"], null, null, 100_000m, 1.5m, bugun, out _));
        Assert.NotNull(GeriTestKurallari.Dogrula(["THYAO"], new DateOnly(2026, 12, 3), new DateOnly(2026, 12, 1), 100_000m, null, bugun, out _));
        Assert.NotNull(GeriTestKurallari.Dogrula(["THYAO"], null, new DateOnly(2026, 12, 8), 100_000m, null, bugun, out _));
        Assert.Null(GeriTestKurallari.Dogrula([" thyao ", "GARAN", "THYAO", "asels"], null, null, 100_000m, null, bugun, out var t));
        Assert.Equal(["THYAO", "GARAN", "ASELS"], t!.Paylar.Select(p => p.Kod));
        Assert.Equal(0.3333m, t.AlimOrani);
    }

    // ---- Rapor (yapay veriyle: yalnız yazılımın doğruluğu) ----

    private static readonly SeansTakvimi Takvim = new([], []);
    private static readonly DateOnly Bas = new(2026, 9, 14), Bit = new(2026, 9, 25);

    private static async Task<List<Mum>> MumlarAsync(Sembol[] paylar, int besDakikaGun = 70)
    {
        var y = new YapayPiyasaVerisi(Takvim, new SanalSaat(IstanbulSaati.Utc(Bit.AddDays(1), new TimeOnly(19, 0))));
        var liste = new List<Mum>();
        foreach (var p in paylar.Append(BitsOtoTrade.Application.Islem.DemoServisi.EndeksSembolu))
            foreach (var (dilim, gun) in new[] { (ZamanDilimi.BirGun, 420), (ZamanDilimi.BesDakika, besDakikaGun) })
                liste.AddRange(await y.GecmisMumlarAsync(p, dilim, IstanbulSaati.Utc(Bas.AddDays(-gun), TimeOnly.MinValue), IstanbulSaati.Utc(Bit.AddDays(1), TimeOnly.MinValue), default));
        return liste;
    }

    [Fact]
    public async Task Rapor_motorla_ayni_islemleri_ve_yalniz_test_donemi_mumlarini_verir()
    {
        Sembol[] paylar = [new("SISE"), new("BIMAS"), new("ASELS")];
        var mumlar = await MumlarAsync(paylar);
        var r = await GeriTestRaporlayici.CalistirAsync(mumlar, "yapay", Takvim, new GeriTestTalebi(paylar, Bas, Bit, 100_000m, 0.3m));
        var m = await GeriTestMotoru.CalistirAsync(new ListePiyasaVerisi(mumlar), Takvim, new GeriTestAyarlari(paylar, Bas, Bit, 100_000m, 0.3m));

        Assert.Equal(m.Gerceklesmeler.Count, r.Gerceklesmeler.Count);
        Assert.Equal(GidisDonusler.Olustur(m.Gerceklesmeler), r.Islemler);
        Assert.NotEmpty(r.Islemler);
        Assert.Equal(m.Donemler[0].Performans, r.Performans);
        Assert.Equal((Bas, Bit, 10), (r.Baslangic, r.Bitis, r.IslemGunu));
        Assert.Equal(["SISE", "BIMAS", "ASELS"], r.Paylar);
        // Grafik mumları: yalnız 5 dakikalık ve test dönemi içi (ısınma geçmişi değil).
        Assert.All(r.Mumlar, x => Assert.InRange(IstanbulSaati.TarihVeSaat(x.Baslangic).Tarih, Bas, Bit));
        Assert.Equal(3 * 10 * 96, r.Mumlar.Count);
        Assert.DoesNotContain(r.Olaylar, o => o.Tur == nameof(RiskOlayiTuru.GunBasladi));
        Assert.Equal(r.Islemler.Sum(i => i.Komisyon), r.Gerceklesmeler.Where(g => r.Islemler.Any(i => i.Sembol == g.Sembol && g.Zaman >= i.Alis && g.Zaman <= i.Satis)).Sum(g => g.Komisyon));
    }

    [Fact]
    public async Task Donem_bossa_isinmadan_sonraki_ilk_gunden_son_gune_erken_baslangic_reddedilir()
    {
        var mumlar = await MumlarAsync([Thy], besDakikaGun: 50);
        var ilk = mumlar.Where(m => m.Dilim == ZamanDilimi.BesDakika).Min(m => IstanbulSaati.TarihVeSaat(m.Baslangic).Tarih);
        var (bas, bit) = GeriTestRaporlayici.Donem(mumlar, Takvim, null, null);
        Assert.Equal(GeriTestRaporlayici.IslemGunuSonra(Takvim, ilk, GeriTestRaporlayici.IsinmaGunu), bas);
        Assert.Equal(Bit, bit);
        var e = Assert.Throws<InvalidOperationException>(() => GeriTestRaporlayici.Donem(mumlar, Takvim, ilk.AddDays(3), null));
        Assert.Contains("ısınması", e.Message);
        Assert.Throws<InvalidOperationException>(() => GeriTestRaporlayici.Donem([], Takvim, null, null));
        // Verinin sonrasındaki bitiş son güne çekilir.
        Assert.Equal(Bit, GeriTestRaporlayici.Donem(mumlar, Takvim, null, Bit.AddDays(5)).Bitis);
    }
}
