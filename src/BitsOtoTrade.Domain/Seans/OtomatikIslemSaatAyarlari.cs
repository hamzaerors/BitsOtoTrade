namespace BitsOtoTrade.Domain.Seans;

/// <summary>
/// Otomatik işlemin seans içindeki zaman pencereleri (G-16, onaylı piyasa kuralları). Ayardır.
/// Varsayılan: açılıştan sonra 15 dk alım yok; sürekli işlemin bitişinden 30 dk önce son alım, 15 dk önce kapatma.
/// </summary>
public sealed record OtomatikIslemSaatAyarlari(TimeSpan AcilisBeklemesi, TimeSpan SonAlimPayi, TimeSpan KapatmaPayi)
{
    public static OtomatikIslemSaatAyarlari Varsayilan { get; } =
        new(TimeSpan.FromMinutes(15), TimeSpan.FromMinutes(30), TimeSpan.FromMinutes(15));
}
