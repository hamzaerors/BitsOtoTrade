using System.Text.RegularExpressions;

namespace BitsOtoTrade.Domain.Piyasa;

/// <summary>BIST pay işlem kodu (ör. THYAO, A1CAP). Büyük harfe çevrilerek saklanır.</summary>
public readonly partial record struct Sembol
{
    public string Kod { get; }

    public Sembol(string kod)
    {
        ArgumentNullException.ThrowIfNull(kod);
        var temiz = kod.Trim().ToUpperInvariant();
        if (!Bicim().IsMatch(temiz))
            throw new ArgumentException($"Geçersiz pay kodu: '{kod}'. 3–6 karakter, harf ya da rakam olmalı ve harfle başlamalı.", nameof(kod));
        Kod = temiz;
    }

    public override string ToString() => Kod;

    [GeneratedRegex("^[A-Z][A-Z0-9]{2,5}$")]
    private static partial Regex Bicim();
}
