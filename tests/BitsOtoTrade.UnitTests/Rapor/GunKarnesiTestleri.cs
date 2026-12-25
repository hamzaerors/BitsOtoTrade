using BitsOtoTrade.Adapters.Simulation.GeriTest;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Rapor;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.RaporHesaplari;

/// <summary>PRJ-0004 T33: günü kârla kapatma karnesi, kıyas ve varyant karşılaştırması.</summary>
public sealed class GunKarnesiTestleri
{
    private static readonly DateOnly Ilk = new(2026, 12, 1);

    private static List<GunlukSonuc> Gunler(params decimal[] getiriler)
    {
        var tutar = 100_000m;
        return [.. getiriler.Select((g, i) => { var bas = tutar; tutar *= 1 + g; return new GunlukSonuc(Ilk.AddDays(i), bas, tutar, tutar, bas, tutar); })];
    }

    [Fact]
    public void Kucuk_karlar_ve_tek_buyuk_zarar_basabas_oraniyla_gorunur()
    {
        var k = GunKarnesi.Hesapla(Gunler(0.005m, 0.005m, 0m, 0.005m, 0.005m, -0.03m));
        Assert.Equal((4, 1, 1), (k.KarliGun, k.ZararliGun, k.IslemsizGun));
        Assert.Equal(0.8m, k.KarliOran);
        Assert.Equal(0.8571m, k.BasabasOrani);                 // 0,03 ÷ (0,005 + 0,03): %80 kârlı gün yetmez
        Assert.True(k.KarliOran < k.BasabasOrani);
        Assert.Equal((0.005m, -0.03m), (Math.Round(k.EnIyiGun, 4), Math.Round(k.EnKotuGun, 4)));
        Assert.True(k.T < 0);
    }

    [Fact]
    public void T_degeri_ve_zarar_serisi()
    {
        var k = GunKarnesi.Hesapla(Gunler(0.01m, -0.01m, -0.01m, 0m, -0.01m, 0.03m));
        Assert.Equal(3, k.EnUzunZararSerisi);                  // işlemsiz gün seriyi bozmaz
        // ortalama 0,0016667; örneklem ss 0,0160208; √6 → 0,2548
        Assert.Equal(0.25m, k.T);
    }

    [Fact]
    public void Veri_yoksa_oran_ve_t_bos()
    {
        var bos = GunKarnesi.Hesapla([]);
        Assert.Equal((null, null, null), (bos.KarliOran, bos.BasabasOrani, bos.T));
        var tek = GunKarnesi.Hesapla(Gunler(0.01m));
        Assert.Equal((1m, null, null), (tek.KarliOran, tek.BasabasOrani, tek.T));
    }

    private static VaryantSonucu V(string ad, string grup, decimal getiri, decimal? t) =>
        new(ad, grup, "x", getiri, 0.01m, 10, 1.5m, new GunKarnesi(5, 3, 0, 0.6m, 0.5m, 0.01m, -0.01m, 0.02m, -0.02m, 1, t), new Kiyas(0.05m, 0.04m));

    [Fact]
    public void Aday_her_grupta_kar_tabandan_iyi_ve_t_uc_ister()
    {
        VaryantSonucu[] s =
        [
            V("taban", "a", 0.01m, 1m), V("taban", "b", 0.01m, 1m),
            V("iyi", "a", 0.05m, 3.2m), V("iyi", "b", 0.04m, 3m),
            V("tek grupta iyi", "a", 0.20m, 5m), V("tek grupta iyi", "b", -0.01m, 3.5m),
            V("şans", "a", 0.10m, 2.4m), V("şans", "b", 0.10m, 2.4m),
            V("t yok", "a", 0.10m, null), V("t yok", "b", 0.10m, null),
        ];
        Assert.Equal(["iyi"], s.Select(x => x.Varyant).Distinct().Where(v => VaryantKarsilastirici.AdayMi(v, s)));
        Assert.Contains("**Aday: iyi.**", VaryantKarsilastirici.RaporMarkdown(s, Ilk, Ilk, "CSV", 12));
        Assert.Contains("daha önce 12 deneme", VaryantKarsilastirici.RaporMarkdown(s, Ilk, Ilk, "CSV", 12));
        var hicbiri = VaryantKarsilastirici.RaporMarkdown(s[..2], Ilk, Ilk, "yapay", 0);
        Assert.Contains("koşulları karşılayan varyant yok", hicbiri);
        Assert.Contains("Yapay veri", hicbiri);
        Assert.Equal(s.Length, VaryantKarsilastirici.DenemeSatirlari(s, DateTimeOffset.UnixEpoch, Ilk, Ilk, "CSV").Count());   // başarısızlar da yazılır
    }

    [Fact]
    public void Varyant_ayarlari_gecerli_gruplar_ortusmez()
    {
        Assert.All(VaryantKarsilastirici.Varyantlar(), v => Assert.Null(v.Strateji.Dogrula()));
        Assert.Empty(VaryantKarsilastirici.Gruplar["ayar"].Intersect(VaryantKarsilastirici.Gruplar["doğrulama"]));
    }

    [Fact]
    public async Task Geri_test_gunleri_ve_kiyasi_verir()
    {
        var takvim = new SeansTakvimi([], []);
        var veri = new YapayPiyasaVerisi(takvim, new SanalSaat(IstanbulSaati.Utc(new DateOnly(2026, 11, 28), new TimeOnly(19, 0))));
        var s = await GeriTestMotoru.CalistirAsync(veri, takvim, new GeriTestAyarlari([new("THYAO"), new("GARAN")], new DateOnly(2026, 11, 23), new DateOnly(2026, 11, 27), 100_000m, 0.5m));
        Assert.Equal(5, s.Gunler.Count);
        Assert.NotNull(s.Kiyas.AlTut);
        var rapor = GeriTestMotoru.RaporMarkdown(s);
        Assert.Contains("al-tut (maliyet dahil)", rapor);
        Assert.Contains("Günü kârla kapatma karnesi", rapor);
    }
}
