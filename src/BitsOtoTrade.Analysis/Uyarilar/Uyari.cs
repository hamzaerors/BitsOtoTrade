using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Uyarilar;

public enum UyariGucu
{
    Orta,
    Guclu,
}

/// <summary>Bir puan bileşeninin sonucu. <see cref="VeriYetersiz"/> ise puan 0'dır ve uyarıda "veri yetersiz" yazar.</summary>
public sealed record UyariBileseni(string Ad, decimal Puan, decimal EnCok, string Aciklama, bool VeriYetersiz = false);

/// <summary>
/// Al/sat uyarısı (G-06). Ekranda gerekçe (sağlanan bileşenler), giriş bölgesi, önerilen stop ve ilk hedef
/// (riskin 2 katı) gösterilir.
/// </summary>
public sealed record Uyari(
    Sembol Sembol,
    ZamanDilimi Dilim,
    Yon Yon,
    int MumIndeksi,
    DateTimeOffset MumBaslangici,
    DateTimeOffset GecerlilikBitisi,
    decimal Puan,
    UyariGucu Guc,
    IReadOnlyList<UyariBileseni> Bilesenler,
    IReadOnlyList<string> Tetikler,
    decimal Giris,
    decimal OnerilenStop,
    decimal IlkHedef,
    IReadOnlyList<FormasyonTespiti> Formasyonlar)
{
    public string Gerekce => string.Join("; ", Bilesenler.Where(b => b.Puan > 0).Select(b => $"{b.Ad}: {b.Aciklama}"));
    public IEnumerable<string> VeriYetersizBilesenler => Bilesenler.Where(b => b.VeriYetersiz).Select(b => b.Ad);
}
