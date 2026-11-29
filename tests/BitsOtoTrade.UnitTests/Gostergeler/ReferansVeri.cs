using System.Globalization;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.UnitTests.Gostergeler;

/// <summary>
/// Veri/gosterge_referansi.py ile TA-Lib'den üretilmiş 300 mumluk referans seri.
/// Boş hücre = TA-Lib o indekste değer üretmedi.
/// </summary>
internal sealed class ReferansVeri
{
    public required IReadOnlyList<Mum> Mumlar { get; init; }
    public required IReadOnlyDictionary<string, decimal?[]> Kolonlar { get; init; }

    public IReadOnlyList<decimal> Kapanislar => Mumlar.Select(m => m.Kapanis).ToList();
    public IReadOnlyList<long> Hacimler => Mumlar.Select(m => m.Hacim).ToList();

    public static ReferansVeri Yukle()
    {
        var yol = Path.Combine(AppContext.BaseDirectory, "Gostergeler", "Veri", "referans.csv");
        var satirlar = File.ReadAllLines(yol);
        var basliklar = satirlar[0].Split(',');
        var mumlar = new List<Mum>();
        var kolonlar = basliklar.Skip(5).ToDictionary(b => b, _ => new decimal?[satirlar.Length - 1]);
        var sembol = new Sembol("TEST");
        var baslangic = new DateTimeOffset(2026, 1, 1, 7, 0, 0, TimeSpan.Zero);
        for (var i = 1; i < satirlar.Length; i++)
        {
            var h = satirlar[i].Split(',');
            mumlar.Add(new Mum(sembol, ZamanDilimi.BirGun, baslangic.AddDays(i - 1),
                D(h[0]), D(h[1]), D(h[2]), D(h[3]), long.Parse(h[4], CultureInfo.InvariantCulture)));
            for (var k = 5; k < basliklar.Length; k++)
                kolonlar[basliklar[k]][i - 1] = h[k].Length == 0 ? null : D(h[k]);
        }
        return new ReferansVeri { Mumlar = mumlar, Kolonlar = kolonlar };
    }

    private static decimal D(string s) => decimal.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);
}
