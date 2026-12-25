using System.Globalization;
using System.Text;
using BitsOtoTrade.Adapters.Simulation.GeriTest;
using BitsOtoTrade.Adapters.Simulation.Veri;
using BitsOtoTrade.Adapters.Simulation.Zaman;
using BitsOtoTrade.Application.Veri;
using BitsOtoTrade.Domain.Seans;
using BitsOtoTrade.Infrastructure.Zaman;

namespace BitsOtoTrade.Worker;

/// <summary>
/// Modülleri ve gece taşımayı iki hisse grubunda aynı veriyle karşılaştırır (PRJ-0004 T33). Her deneme, başarısız olanlar dahil,
/// <c>--kayit</c> dosyasına eklenir.
/// <code>
/// dotnet run --project src/BitsOtoTrade.Worker -- karsilastir --csv yahoo.csv --baslangic 2026-11-17 --bitis 2026-12-24
///     [--tutar 100000] [--oran 0,2] [--cikti karsilastirma.md] [--kayit denemeler.csv] [--grup ayar|doğrulama]
/// </code>
/// CSV verilmezse yapay veri kullanılır (yalnız yazılım denemesi). CSV'de olmayan paylar gruptan çıkarılır ve ekrana yazılır.
/// </summary>
public static class KarsilastirKomutu
{
    public static async Task<int> CalistirAsync(string[] args, SeansTakvimi takvim)
    {
        string? Al(string ad) { var i = Array.IndexOf(args, ad); return i >= 0 && i + 1 < args.Length ? args[i + 1] : null; }
        var tr = CultureInfo.GetCultureInfo("tr-TR");
        try
        {
            DateOnly Tarih(string ad) => DateOnly.ParseExact(Al(ad) ?? throw new ArgumentException($"{ad} gerekli (yyyy-MM-dd)."), "yyyy-MM-dd", CultureInfo.InvariantCulture);
            var (bas, bit) = (Tarih("--baslangic"), Tarih("--bitis"));
            if (bas > bit) throw new ArgumentException("--baslangic, --bitis'ten sonra olamaz.");
            var gruplar = VaryantKarsilastirici.Gruplar.Where(g => Al("--grup") is not { } x || x == g.Key).ToDictionary(g => g.Key, g => g.Value);
            if (gruplar.Count == 0) throw new ArgumentException("--grup: ayar ya da doğrulama.");

            IPiyasaVerisi kaynak = new YapayPiyasaVerisi(takvim, new SanalSaat(IstanbulSaati.Utc(bit.AddDays(1), new TimeOnly(19, 0))));
            var kaynakAdi = "yapay";
            if (Al("--csv") is { } csv)
            {
                using var okuyucu = new StreamReader(csv);
                var o = CsvIceAktarici.Oku(okuyucu);
                if (!o.Gecerli)
                {
                    foreach (var h in o.Hatalar.Take(20)) Console.Error.WriteLine($"CSV satır {h.Satir}: {h.Mesaj}");
                    return 2;
                }
                var olan = o.Mumlar.Select(m => m.Sembol.Kod).ToHashSet();
                foreach (var g in gruplar.Keys.ToList())
                {
                    var eksik = gruplar[g].Where(p => !olan.Contains(p)).ToList();
                    if (eksik.Count > 0) Console.WriteLine($"{g}: CSV'de olmayan paylar atlandı: {string.Join(", ", eksik)}");
                    gruplar[g] = [.. gruplar[g].Where(olan.Contains)];
                    if (gruplar[g].Length == 0) throw new ArgumentException($"{g} grubunun hiçbir payı CSV'de yok.");
                }
                (kaynak, kaynakAdi) = (new ListePiyasaVerisi(o.Mumlar), $"CSV ({Path.GetFileName(csv)}, {o.Mumlar.Count:N0} mum)");
            }

            var kayit = Al("--kayit") ?? "denemeler.csv";
            var onceki = File.Exists(kayit) ? Math.Max(0, File.ReadLines(kayit).Count(s => s.Length > 0) - 1) : 0;
            var sonuc = await VaryantKarsilastirici.CalistirAsync(kaynak, takvim, gruplar, bas, bit, decimal.Parse(Al("--tutar") ?? "100000", tr),
                decimal.Parse(Al("--oran") ?? "0,2", tr), kaynakAdi,
                ilerleme: x => Console.WriteLine($"{x.Grup} · {x.Varyant}: getiri %{x.Getiri * 100:0.##}, {x.Islem} işlem, kârlı/zararlı gün {x.Karne.KarliGun}/{x.Karne.ZararliGun}"));
            var satirlar = VaryantKarsilastirici.DenemeSatirlari(sonuc, new SistemSaati().SimdiUtc, bas, bit, kaynakAdi);
            await File.AppendAllLinesAsync(kayit, onceki == 0 && !File.Exists(kayit) ? satirlar.Prepend(VaryantKarsilastirici.DenemeBasligi) : satirlar, Encoding.UTF8);
            var cikti = Al("--cikti") ?? "karsilastirma.md";
            await File.WriteAllTextAsync(cikti, VaryantKarsilastirici.RaporMarkdown(sonuc, bas, bit, kaynakAdi, onceki));
            Console.WriteLine($"Rapor: {cikti} · deneme kaydı: {kayit}");
            return 0;
        }
        catch (Exception e) when (e is ArgumentException or FormatException or IOException)
        {
            Console.Error.WriteLine($"Hata: {e.Message}");
            return 1;
        }
    }
}
