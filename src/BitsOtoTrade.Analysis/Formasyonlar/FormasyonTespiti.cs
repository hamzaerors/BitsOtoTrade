using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Formasyonlar;

/// <summary>Grafikte çizilecek bir nokta (G-08).</summary>
public sealed record CizimNoktasi(string Etiket, DateTimeOffset Zaman, decimal Fiyat);

/// <summary>Güven puanının bileşenleri (0–1): geometri %50, hacim %25, bağlam %25.</summary>
public sealed record GuvenBilesenleri(decimal Geometri, decimal Hacim, decimal Baglam)
{
    public decimal Toplam => Math.Round(0.50m * Geometri + 0.25m * Hacim + 0.25m * Baglam, 4);
}

/// <summary>
/// Bir formasyon tespiti. Uyarıya dönüşmese de kaydedilir. <see cref="TamamlanmaIndeksi"/> formasyonun
/// tamamlandığı (son) mumdur; tespit yalnız o muma kadarki kapanmış mumlarla yapılır.
/// </summary>
public sealed record FormasyonTespiti(
    FormasyonTuru Tur,
    Sembol Sembol,
    ZamanDilimi Dilim,
    int TamamlanmaIndeksi,
    DateTimeOffset TamamlanmaZamani,
    GuvenBilesenleri Guven,
    IReadOnlyList<CizimNoktasi> Noktalar,
    decimal? Hedef = null,
    decimal? GecersizlikSeviyesi = null)
{
    public Yon Yon => Tur.Yon();
}
