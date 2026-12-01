using BitsOtoTrade.Contracts;
using BitsOtoTrade.Infrastructure.Depolar;

namespace BitsOtoTrade.Api.Guvenlik;

/// <summary>
/// Geliştirmede test kullanıcısı (K-035): iki adımlı doğrulama kapalıyken ve Gelistirme:TestKullanicisi ayarlıysa API açılışında
/// kullanıcı yoksa oluşturulur. Yalnız Development ortamında çalışır (başlangıç denetimi üretimde bu ayarı reddeder).
/// </summary>
public sealed class GelistirmeTestKullanicisi(IServiceProvider servisler, IConfiguration ayar, IHostEnvironment ortam, ILogger<GelistirmeTestKullanicisi> log) : IHostedService
{
    public async Task StartAsync(CancellationToken iptal)
    {
        var ePosta = ayar["Gelistirme:TestKullanicisi:EPosta"];
        var girisBilgisi = ayar["Gelistirme:TestKullanicisi:Parola"];
        var kimlik = servisler.GetRequiredService<KimlikServisi>();
        if (!ortam.IsDevelopment() || kimlik.IkiAdimZorunlu || string.IsNullOrEmpty(ePosta) || string.IsNullOrEmpty(girisBilgisi)
            || string.IsNullOrEmpty(ayar.GetConnectionString("BitsOto"))) return;
        try
        {
            if (await servisler.GetRequiredService<KimlikDeposu>().GirisIcinAsync(ePosta, iptal) is not null) return;
            await kimlik.KullaniciKurAsync(new KurulumIstegi("Test Kullanıcı", ePosta, girisBilgisi, SistemSahibi: true), iptal);
            log.LogWarning("Geliştirme test kullanıcısı oluşturuldu: {EPosta} (yalnız geliştirme; iki adımlı doğrulama kapalı)", ePosta);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            log.LogError(e, "Geliştirme test kullanıcısı oluşturulamadı");
        }
    }

    public Task StopAsync(CancellationToken iptal) => Task.CompletedTask;
}
