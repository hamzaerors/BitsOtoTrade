using BitsOtoTrade.Application.Analiz;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Domain.Seans;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;

namespace BitsOtoTrade.Application.Bakim;

/// <summary>
/// Saklama ayarları. 5 dakikalık mum saklama süresi analiz dokümanında belirtilmedi: varsayılan 24 ay (doğrulanacak).
/// Saatlik ve günlük mumlar silinmez (EMA 200 için uzun geçmiş gerekir). Uyarılar, işlemler ve risk olayları silinmez (N-08).
/// </summary>
public sealed record BakimAyarlari(int BesDakikalikSaklamaAy = 24, TimeOnly CalismaSaati = default)
{
    public static BakimAyarlari Varsayilan { get; } = new(24, new TimeOnly(2, 30));
}

public interface IBakimDeposu
{
    /// <summary>Verilen andan önceki 5 dakikalık mumları siler; silinen sayı.</summary>
    Task<long> EskiBesDakikalikMumlariSilAsync(DateTimeOffset oncesi, CancellationToken iptal);
}

/// <summary>Gece bakımı: günde bir kez, ayardaki İstanbul saatinden sonra. Sonuç servis durumuna yazılır.</summary>
public sealed class BakimServisi(IBakimDeposu depo, IServisDurumuDeposu servisDurumu, ISaat saat, BakimAyarlari? ayarlar = null, ILogger<BakimServisi>? log = null)
{
    public const string ServisAdi = "bakim";
    private readonly BakimAyarlari _a = ayarlar ?? BakimAyarlari.Varsayilan;
    private readonly ILogger _log = log ?? NullLogger<BakimServisi>.Instance;
    private DateOnly? _sonGun;

    /// <summary>Zamanı geldiyse ve bugün çalışmadıysa bakımı yapar; yaptıysa true.</summary>
    public async Task<bool> GerekirseCalistirAsync(CancellationToken iptal)
    {
        var an = saat.SimdiUtc;
        var (gun, s) = IstanbulSaati.TarihVeSaat(an);
        if (_sonGun == gun || s < _a.CalismaSaati) return false;
        if (_sonGun is null && await servisDurumu.OkuAsync(ServisAdi, iptal) is { } d && IstanbulSaati.TarihVeSaat(d.SonCalisma).Tarih == gun)
        {
            _sonGun = gun; // yeniden başlatmada aynı gün ikinci kez çalışmaz
            return false;
        }
        var sinir = an.AddMonths(-_a.BesDakikalikSaklamaAy);
        var silinen = await depo.EskiBesDakikalikMumlariSilAsync(sinir, iptal);
        _sonGun = gun;
        _log.LogInformation("Bakım: {Silinen} adet 5 dakikalık mum silindi ({Sinir:yyyy-MM-dd} öncesi)", silinen, sinir);
        await servisDurumu.YazAsync(new ServisDurumu(ServisAdi, null, an, $"{silinen} eski 5 dk mum silindi"), iptal);
        return true;
    }
}
