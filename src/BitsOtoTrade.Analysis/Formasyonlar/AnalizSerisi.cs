using BitsOtoTrade.Analysis.Gostergeler;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Formasyonlar;

/// <summary>
/// Bir pay ve dilimin kapanmış mumları ve dedektörlerin ortak kullandığı göstergeler (bir kez hesaplanır).
/// Mumlar başlangıç zamanına göre artan sırada olmalı.
/// </summary>
public sealed class AnalizSerisi
{
    public IReadOnlyList<Mum> Mumlar { get; }
    public decimal?[] Atr { get; }
    public decimal?[] Ema50 { get; }
    public decimal?[] HacimOrt { get; }
    public int PivotK { get; }

    public AnalizSerisi(IReadOnlyList<Mum> mumlar, int? pivotK = null)
    {
        ArgumentNullException.ThrowIfNull(mumlar);
        if (mumlar.Count > 0 && mumlar.Any(m => m.Sembol != mumlar[0].Sembol || m.Dilim != mumlar[0].Dilim))
            throw new ArgumentException("Seri tek pay ve tek dilimden oluşmalı.", nameof(mumlar));
        for (var i = 1; i < mumlar.Count; i++)
            if (mumlar[i].Baslangic <= mumlar[i - 1].Baslangic)
                throw new ArgumentException("Mumlar artan zaman sırasında olmalı.", nameof(mumlar));
        Mumlar = mumlar;
        var kapanislar = mumlar.Select(m => m.Kapanis).ToList();
        Atr = Gostergeler.Atr.Hesapla(mumlar);
        Ema50 = Ema.Hesapla(kapanislar, 50);
        HacimOrt = HacimOrtalamasi.Hesapla(mumlar.Select(m => m.Hacim).ToList());
        PivotK = pivotK ?? (mumlar.Count > 0 ? PivotBulucu.VarsayilanK(mumlar[0].Dilim) : 3);
    }

    private IReadOnlyList<Pivot>? _pivotlar;

    /// <summary>Tüm seride pivotlar (bir kez hesaplanır).</summary>
    public IReadOnlyList<Pivot> Pivotlar => _pivotlar ??= PivotBulucu.Bul(Mumlar, PivotK);

    /// <summary><paramref name="indeks"/> mumu kapandığında kesinleşmiş pivotlar (sağındaki k mum da ≤ indeks).</summary>
    public IEnumerable<Pivot> KesinPivotlar(int indeks, PivotTuru tur) =>
        Pivotlar.Where(p => p.Tur == tur && p.Indeks + PivotK <= indeks);

    public Mum this[int i] => Mumlar[i];
    public int Sayi => Mumlar.Count;
}
