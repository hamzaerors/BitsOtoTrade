using System.Globalization;
using System.Text;
using BitsOtoTrade.Adapters.Simulation.GeriTest;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Domain.Islem;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.GeriTest;

/// <summary>Geriye dönük test (G-18): aynı girdi aynı sonuç, CSV ile yapay veri aynı işlemleri üretir, dönem ayrımı, rapor.</summary>
public sealed class GeriTestMotoruTestleri
{
    private static readonly SeansTakvimi Takvim = new([], []);
    private static readonly Sembol[] Paylar = [new("SISE"), new("BIMAS"), new("ASELS")];
    private static readonly DateOnly Bas = new(2026, 9, 14), Bit = new(2026, 9, 25);

    private static YapayPiyasaVerisi Yapay() => new(Takvim, new SanalSaat(IstanbulSaati.Utc(Bit.AddDays(1), new TimeOnly(19, 0))));
    private static GeriTestAyarlari Ayar(DateOnly? ayrim = null, string kaynak = "yapay") => new(Paylar, Bas, Bit, 100_000m, 0.3m, ayrim, VeriKaynagi: kaynak);

    private static IEnumerable<string> Izi(GeriTestSonucu s) =>
        s.Gerceklesmeler.Select(g => $"{g.Zaman:O} {g.Sembol} {g.Yon} {g.Adet} {g.Fiyat} {g.Komisyon} {g.Neden}");

    [Fact]
    public async Task Ayni_girdi_ayni_sonucu_verir_ve_islem_yapar()
    {
        var a = await GeriTestMotoru.CalistirAsync(Yapay(), Takvim, Ayar());
        var b = await GeriTestMotoru.CalistirAsync(Yapay(), Takvim, Ayar());
        Assert.NotEmpty(a.Gerceklesmeler);
        Assert.Equal(Izi(a), Izi(b));
        Assert.Equal(GeriTestMotoru.RaporMarkdown(a), GeriTestMotoru.RaporMarkdown(b));
        Assert.Equal(10, a.IslemGunu);
        // Gece pozisyon yok: her günün alım ve satış adetleri eşit.
        foreach (var gun in a.Gerceklesmeler.GroupBy(g => IstanbulSaati.TarihVeSaat(g.Zaman).Tarih))
            Assert.Equal(gun.Where(g => g.Yon == IslemYonu.Al).Sum(g => g.Adet), gun.Where(g => g.Yon == IslemYonu.Sat).Sum(g => g.Adet));
    }

    [Fact]
    public async Task Csv_verisi_yapay_veriyle_ayni_islemleri_uretir()
    {
        // Aynı mumlar CSV'ye yazılıp okununca (ısınma geçmişi dahil) motor aynı işlemleri üretmeli: CSV yolu canlıdakiyle aynı motoru kullanır.
        var y = Yapay();
        var csv = new StringBuilder("sembol;dilim;baslangic;acilis;yuksek;dusuk;kapanis;hacim;duzeltilmis\n");
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        // T28: BIST 100 (endeks filtresi) da CSV'ye yazılır; yapay kaynak her kod için mum üretir.
        foreach (var p in Paylar.Append(BitsOtoTrade.Application.Islem.DemoServisi.EndeksSembolu))
            foreach (var (dilim, kod, gun) in new[] { (ZamanDilimi.BirGun, "1g", 420), (ZamanDilimi.BesDakika, "5dk", 70) })
                foreach (var m in await y.GecmisMumlarAsync(p, dilim, IstanbulSaati.Utc(Bas.AddDays(-gun), TimeOnly.MinValue), IstanbulSaati.Utc(Bit.AddDays(1), TimeOnly.MinValue), default))
                {
                    var yerel = IstanbulSaati.YereleCevir(m.Baslangic);
                    csv.Append($"{p.Kod};{kod};{(dilim == ZamanDilimi.BirGun ? yerel.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture) : yerel.ToString("yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture))};")
                       .Append(string.Join(';', new[] { m.Acilis, m.EnYuksek, m.EnDusuk, m.Kapanis }.Select(v => v.ToString(tr)))).Append($";{m.Hacim};evet\n");
                }
        var okunan = CsvIceAktarici.Oku(new StringReader(csv.ToString()));
        Assert.True(okunan.Gecerli, string.Join(" | ", okunan.Hatalar.Take(3).Select(h => $"{h.Satir}: {h.Mesaj}")));
        var c = await GeriTestMotoru.CalistirAsync(new ListePiyasaVerisi(okunan.Mumlar), Takvim, Ayar(kaynak: "CSV"));
        var a = await GeriTestMotoru.CalistirAsync(Yapay(), Takvim, Ayar());
        Assert.Equal(Izi(a), Izi(c));
        Assert.Contains("pazar, tedbir ve sıra durumu yoktur", GeriTestMotoru.RaporMarkdown(c));
    }

    [Fact]
    public async Task Ayrim_tarihi_donemleri_ayirir_rapor_yapay_veriyi_belirtir()
    {
        var tek = await GeriTestMotoru.CalistirAsync(Yapay(), Takvim, Ayar());
        var iki = await GeriTestMotoru.CalistirAsync(Yapay(), Takvim, Ayar(new DateOnly(2026, 9, 21)));
        Assert.Equal(["Tüm dönem"], tek.Donemler.Select(d => d.Ad));
        Assert.Equal(["Örneklem içi", "Örneklem dışı"], iki.Donemler.Select(d => d.Ad));
        Assert.Equal(tek.Donemler[0].UyariSayisi, iki.Donemler.Sum(d => d.UyariSayisi));
        Assert.Equal(new DateOnly(2026, 9, 20), iki.Donemler[0].Bitis);
        var rapor = GeriTestMotoru.RaporMarkdown(iki);
        Assert.Contains("Yapay veri", rapor);
        Assert.Contains("Başarı kapısı (K-031)", rapor);
        Assert.Contains("| 5 dk |", rapor);
        Assert.StartsWith("zaman;sembol;yon;adet;fiyat;komisyon;neden;uyari", GeriTestMotoru.IslemlerCsv(iki));
    }
}
