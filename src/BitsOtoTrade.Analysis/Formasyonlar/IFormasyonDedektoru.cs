namespace BitsOtoTrade.Analysis.Formasyonlar;

/// <summary>
/// Bir formasyon türünü arayan dedektör. <see cref="Tara"/> yalnız <paramref name="indeks"/> mumunda TAMAMLANAN
/// formasyonu döner ve yalnız 0..indeks mumlarını kullanır (geleceğe bakmaz). Yeni formasyon bu arayüzü
/// uygulayarak, mevcut kodu değiştirmeden eklenir (N-02).
/// </summary>
public interface IFormasyonDedektoru
{
    FormasyonTuru Tur { get; }

    FormasyonTespiti? Tara(AnalizSerisi seri, int indeks);
}
