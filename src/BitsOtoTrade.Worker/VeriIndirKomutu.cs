using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Yahoo;
using BitsOtoTrade.Domain.Piyasa;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.Infrastructure.Zaman;

namespace BitsOtoTrade.Worker;

/// <summary>
/// Yahoo Finance'tan gecikmeli geçmiş veriyi CSV'ye indirir (PRJ-0004 T25). Veritabanı kullanmaz. Dosya geri testte
/// <c>--csv</c> ile ya da ekranda içe aktarmada kullanılır; aynı dosyayla test tekrarlanabilir.
/// <code>
/// dotnet run --project src/BitsOtoTrade.Worker -- veri-indir --paylar THYAO,GARAN [--cikti mumlar.csv] [--gunluk-gun 600]
/// </code>
/// 5 dakikalık veri Yahoo sınırı nedeniyle yalnız son 59 gün için gelir.
/// </summary>
public static class VeriIndirKomutu
{
    public static async Task<int> CalistirAsync(string[] args, SeansTakvimi takvim)
    {
        string? Al(string ad) { var i = Array.IndexOf(args, ad); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        try
        {
            var paylar = (Al("--paylar") ?? throw new ArgumentException("--paylar gerekli (ör. THYAO,GARAN)."))
                .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).Select(p => new Sembol(p.ToUpperInvariant())).ToList();
            var cikti = Al("--cikti") ?? Path.Combine(Environment.CurrentDirectory, $"yahoo-{DateTime.Now:yyyyMMdd-HHmm}.csv");
            var gunlukGun = int.Parse(Al("--gunluk-gun") ?? "600", System.Globalization.CultureInfo.InvariantCulture);

            using var http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
            var saat = new SistemSaati();
            var sonuc = await YahooIndirici.IndirAsync(new YahooPiyasaVerisi(http, takvim, saat), saat, paylar, gunlukGun);
            foreach (var h in sonuc.Hatalar) Console.Error.WriteLine($"Yahoo: {h}");
            if (sonuc.Mumlar.Count == 0) { Console.Error.WriteLine("Hata: hiç veri indirilemedi."); return 3; }
            await using (var w = new StreamWriter(cikti)) CsvDisaAktarici.Yaz(w, sonuc.Mumlar);
            foreach (var g in sonuc.Mumlar.GroupBy(m => m.Sembol.Kod).OrderBy(g => g.Key))
            {
                var bes = g.Where(m => m.Dilim == ZamanDilimi.BesDakika).ToList();
                var gun = g.Count(m => m.Dilim == ZamanDilimi.BirGun);
                Console.WriteLine($"{g.Key}: günlük {gun}, 5 dk {bes.Count}" + (bes.Count > 0
                    ? $" ({IstanbulSaati.YereleCevir(bes[0].Baslangic):yyyy-MM-dd} … {IstanbulSaati.YereleCevir(bes[^1].Baslangic):yyyy-MM-dd HH:mm})" : ""));
            }
            Console.WriteLine($"Yazıldı: {cikti} (gecikmeli veri; kaynak Yahoo Finance)");
            return sonuc.Hatalar.Count == 0 ? 0 : 4;
        }
        catch (Exception e) when (e is ArgumentException or FormatException or IOException or HttpRequestException)
        {
            Console.Error.WriteLine($"Hata: {e.Message}");
            return 1;
        }
    }
}
