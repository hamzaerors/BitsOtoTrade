using BitsOtoTrade.Domain.Islem;

namespace BitsOtoTrade.Application.Rapor;

/// <summary>
/// "Günü kârla kapatma" karnesi (PRJ-0004 T33). Kârlı gün oranı tek başına yanıltıcıdır: çok sayıda küçük kârlı günü tek büyük zararlı
/// gün silebilir. Bu yüzden ortalama kârlı ve zararlı gün, en kötü gün ve günlük getirinin t değeri birlikte verilir.
/// </summary>
/// <param name="IslemsizGun">Tutarın değişmediği gün (alım yapılmadı); orana girmez.</param>
/// <param name="KarliOran">Kârlı ÷ (kârlı + zararlı); işlem yapılan gün yoksa null.</param>
/// <param name="BasabasOrani">Ortalama kârlı ve zararlı güne göre sıfıra gelmek için gereken kârlı gün oranı.</param>
/// <param name="T">Günlük getiri ortalaması ÷ standart hatası; 2'den az işlem günü varsa null. 3'ün altı şanstan ayırt edilemez sayılır.</param>
public sealed record GunKarnesi(int KarliGun, int ZararliGun, int IslemsizGun, decimal? KarliOran, decimal? BasabasOrani,
    decimal OrtalamaKarliGun, decimal OrtalamaZararliGun, decimal EnIyiGun, decimal EnKotuGun, int EnUzunZararSerisi, decimal? T)
{
    public static GunKarnesi Hesapla(IReadOnlyList<GunlukSonuc> gunler)
    {
        var getiriler = gunler.Where(g => g.GunBasi > 0).OrderBy(g => g.Gun).Select(g => g.Son / g.GunBasi - 1).ToList();
        var kar = getiriler.Where(g => g > 0).ToList();
        var zarar = getiriler.Where(g => g < 0).ToList();
        int seri = 0, enUzun = 0;
        foreach (var g in getiriler)
        {
            if (g < 0) enUzun = Math.Max(enUzun, ++seri);
            else if (g > 0) seri = 0;
        }
        var ortKar = kar.Count == 0 ? 0 : kar.Average();
        var ortZarar = zarar.Count == 0 ? 0 : zarar.Average();
        // t değeri işlemsiz günleri de sayar: strateji o günlerde de sermayeyi bekletir.
        decimal? t = null;
        if (getiriler.Count >= 2 && kar.Count + zarar.Count >= 2)
        {
            var ort = getiriler.Average();
            var ss = Math.Sqrt((double)(getiriler.Sum(x => (x - ort) * (x - ort)) / (getiriler.Count - 1)));
            if (ss > 0) t = Math.Round((decimal)((double)ort / (ss / Math.Sqrt(getiriler.Count))), 2);
        }
        return new GunKarnesi(kar.Count, zarar.Count, getiriler.Count - kar.Count - zarar.Count,
            kar.Count + zarar.Count == 0 ? null : Math.Round((decimal)kar.Count / (kar.Count + zarar.Count), 4),
            kar.Count == 0 || zarar.Count == 0 ? null : Math.Round(-ortZarar / (ortKar - ortZarar), 4),
            Math.Round(ortKar, 6), Math.Round(ortZarar, 6), getiriler.Count == 0 ? 0 : Math.Round(getiriler.Max(), 6),
            getiriler.Count == 0 ? 0 : Math.Round(getiriler.Min(), 6), enUzun, t);
    }
}

/// <summary>Aynı dönemde hiçbir şey yapmadan elde edilecek getiri (T33). Verisi yoksa null.</summary>
/// <param name="AlTut">Payları dönem başında eşit ağırlıkla alıp sonunda satmak; bir gidiş-dönüş maliyet düşülür.</param>
/// <param name="Endeks">BIST 100'ün değişimi (maliyetsiz).</param>
public sealed record Kiyas(decimal? AlTut, decimal? Endeks);
