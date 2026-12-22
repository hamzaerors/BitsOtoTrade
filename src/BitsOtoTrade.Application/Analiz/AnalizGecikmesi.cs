using BitsOtoTrade.Domain.Seans;

namespace BitsOtoTrade.Application.Analiz;

/// <summary>
/// Analiz gecikmesi kuralı (ekran bandı ve sistem alarmı aynı kuralı kullanır, PRJ-0004 T13). Yalnız sürekli işlemde anlamlıdır.
/// Beklenen son an, son işlenen mumun kapanışı ile bugünkü sürekli işlem başlangıcının geç olanıdır; ondan bu yana 10 dakikadan
/// (2 mum) fazla geçtiyse gecikme vardır; gecikmeli kaynakta (Yahoo) kaynağın bilinen gecikmesi düşülür (T30). Böylece seans açılışında dünkü son mum yüzünden yanlış "gecikme" çıkmaz.
/// </summary>
public static class AnalizGecikmesi
{
    public static readonly TimeSpan Sinir = TimeSpan.FromMinutes(10);

    public static bool GecikmedeMi(ServisDurumu? durum, SeansTakvimi takvim, DateTimeOffset simdi, TimeSpan veriGecikmesi = default) =>
        Gecikme(durum, takvim, simdi, veriGecikmesi) is not null;

    /// <summary>Gecikme süresi; seans dışında ya da gecikme yoksa boş.</summary>
    public static TimeSpan? Gecikme(ServisDurumu? durum, SeansTakvimi takvim, DateTimeOffset simdi, TimeSpan veriGecikmesi = default)
    {
        var (tarih, an) = IstanbulSaati.TarihVeSaat(simdi);
        if (takvim.Saatler(tarih) is not { } s || !s.SurekliIslemde(an)) return null;
        var seansBasi = IstanbulSaati.Utc(tarih, s.SurekliIslemBaslangic);
        var beklenen = durum?.SonMum is { } sm && sm.AddMinutes(5) > seansBasi ? sm.AddMinutes(5) : seansBasi;
        var gecikme = simdi - beklenen - veriGecikmesi;
        return gecikme > Sinir ? gecikme : null;
    }

    /// <summary>
    /// Gün kapatılabilir mi: seans bitti ve kaynağın gecikmesi kadar beklendi. Gecikmeli kaynakta günün son mumları seans bitişinden
    /// sonra gelir; erken kapatılırsa günlük mum eksik üretilir (T30).
    /// </summary>
    public static bool GunKapatilabilir(SeansSaatleri seans, DateTimeOffset simdi, TimeSpan veriGecikmesi = default) =>
        simdi >= IstanbulSaati.Utc(seans.Tarih, seans.KapanisBitis) + veriGecikmesi;
}
