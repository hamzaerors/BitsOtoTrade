using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Application.Mumlar;

public enum MumKabulDurumu
{
    /// <summary>Sırasında gelen yeni mum.</summary>
    Yeni,

    /// <summary>Aynı mum ikinci kez geldi; yok sayıldı.</summary>
    AyniTekrar,

    /// <summary>Saati henüz kapanmamış bir mumun düzeltilmiş hâli; eskisinin yerine geçti.</summary>
    Duzeltildi,

    /// <summary>
    /// Geç geldi: sırası geçmiş bir boşluğu dolduruyor ya da saati kapanmış. Kaydedilir ve analiz edilir
    /// ama işlem kararı vermez (N-03).
    /// </summary>
    Gecikmis,

    /// <summary>Kabul edilmedi (yanlış dilim, ızgaraya oturmuyor, seans dışı ya da tatil).</summary>
    Reddedildi,
}

/// <summary>Bir 5 dakikalık mumun toplayıcıya eklenmesinin sonucu.</summary>
public sealed record MumToplamaSonucu(
    MumKabulDurumu Durum,
    IReadOnlyList<Mum> KapananSaatlikMumlar,
    IReadOnlyList<DateTimeOffset> EksikBesDakikalikBaslangiclar,
    string? RedNedeni = null)
{
    public static MumToplamaSonucu Red(string neden) => new(MumKabulDurumu.Reddedildi, [], [], neden);
}
