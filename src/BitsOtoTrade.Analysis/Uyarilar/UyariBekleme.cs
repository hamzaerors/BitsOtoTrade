using BitsOtoTrade.Analysis.Formasyonlar;
using BitsOtoTrade.Domain.Piyasa;

namespace BitsOtoTrade.Analysis.Uyarilar;

/// <summary>
/// Tekrar engeli (N-07): aynı pay, dilim ve yönde yeni uyarı için bekleme süresi 5 dk'da 30 dakika, 1 saatte 3 saat,
/// günlükte 1 gün. Süre mum başlangıcından ölçülür; böylece sanal saatte ve geçmiş veride de aynı sonuç çıkar.
/// </summary>
public sealed class UyariBekleme
{
    private readonly Dictionary<(Sembol, ZamanDilimi, Yon), DateTimeOffset> _son = [];

    public static TimeSpan Sure(ZamanDilimi dilim) => dilim switch
    {
        ZamanDilimi.BesDakika => TimeSpan.FromMinutes(30),
        ZamanDilimi.BirSaat => TimeSpan.FromHours(3),
        _ => TimeSpan.FromDays(1),
    };

    /// <summary>Uyarı gösterilebilir mi; gösterilebilirse kaydeder ve true döner.</summary>
    public bool Kabul(Uyari uyari)
    {
        var anahtar = (uyari.Sembol, uyari.Dilim, uyari.Yon);
        if (_son.TryGetValue(anahtar, out var onceki) && uyari.MumBaslangici - onceki < Sure(uyari.Dilim))
            return false;
        _son[anahtar] = uyari.MumBaslangici;
        return true;
    }
}
