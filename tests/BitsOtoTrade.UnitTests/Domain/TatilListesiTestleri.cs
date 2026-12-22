using System.Text.Json;
using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.UnitTests.Domain;

/// <summary>PRJ-0004 T30 (GAP-003): Worker ve API ayarlarındaki tatil listeleri dolu, aynı ve hafta içi günlerden oluşur.</summary>
public sealed class TatilListesiTestleri
{
    private static (DateOnly[] Tatiller, DateOnly[] YarimGunler) Oku(string proje)
    {
        var dizin = new DirectoryInfo(AppContext.BaseDirectory);
        while (dizin is not null && !File.Exists(Path.Combine(dizin.FullName, "BitsOtoTrade.slnx"))) dizin = dizin.Parent;
        using var j = JsonDocument.Parse(File.ReadAllText(Path.Combine(dizin!.FullName, "src", proje, "appsettings.json")));
        DateOnly[] Liste(string ad) => [.. j.RootElement.GetProperty("Seans").GetProperty(ad).EnumerateArray()
            .Select(e => DateOnly.ParseExact(e.GetString()!, "yyyy-MM-dd", System.Globalization.CultureInfo.InvariantCulture))];
        return (Liste("Tatiller"), Liste("YarimGunler"));
    }

    [Fact]
    public void Worker_ve_api_listeleri_ayni_ve_hafta_ici()
    {
        var (w, a) = (Oku("BitsOtoTrade.Worker"), Oku("BitsOtoTrade.Api"));
        Assert.Equal(w.Tatiller, a.Tatiller);
        Assert.Equal(w.YarimGunler, a.YarimGunler);
        Assert.All(w.Tatiller.Concat(w.YarimGunler), t => Assert.False(t.DayOfWeek is DayOfWeek.Saturday or DayOfWeek.Sunday, t.ToString("O")));
    }

    [Fact]
    public void Takvim_2026_ve_2027()
    {
        var (tatiller, yarim) = Oku("BitsOtoTrade.Worker");
        var takvim = new SeansTakvimi(tatiller, yarim);
        Assert.True(takvim.YilTanimli(2026) && takvim.YilTanimli(2027));
        Assert.False(takvim.YilTanimli(2028));
        Assert.Equal(11, tatiller.Count(t => t.Year == 2027));              // Borsa İstanbul duyurusu, 22.12.2026
        Assert.Equal(SeansGunuTuru.Tatil, takvim.GunTuru(new DateOnly(2027, 1, 1)));
        Assert.Equal(new TimeOnly(12, 15), takvim.Saatler(new DateOnly(2027, 3, 8))!.PozisyonKapatma);
        Assert.Equal(new TimeOnly(12, 15), takvim.Saatler(new DateOnly(2027, 10, 28))!.PozisyonKapatma);
        Assert.Equal(new TimeOnly(17, 45), takvim.Saatler(new DateOnly(2026, 12, 31))!.PozisyonKapatma);
    }
}
