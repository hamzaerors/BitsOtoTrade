using BitsOtoTrade.Contracts;
using Microsoft.JSInterop;

namespace BitsOtoTrade.Ui.Servisler;

/// <summary>Oturum ve seçili hesap. Sayfalar değişikliğe abone olur.</summary>
public sealed class OturumDurumu(ApiIstemcisi api, IJSRuntime? js = null)
{
    public KullaniciYaniti? Kullanici { get; private set; }
    public HesapYaniti? SeciliHesap { get; private set; }
    public IReadOnlyList<HesapYaniti> Hesaplar { get; private set; } = [];
    public bool Yuklendi { get; private set; }

    public event Action? Degisti;

    public async Task YukleAsync()
    {
        try
        {
            Kullanici = await api.BenAsync();
            Hesaplar = Kullanici is null ? [] : await api.HesaplarAsync();
            SeciliHesap ??= Hesaplar.FirstOrDefault();
        }
        catch (ApiHatasi e) when (e.Durum == System.Net.HttpStatusCode.Unauthorized)
        {
            Kullanici = null;
            Hesaplar = [];
            SeciliHesap = null;
        }
        Yuklendi = true;
        Degisti?.Invoke();
    }

    public async Task GirisAsync(string ePosta, string parola, string kod)
    {
        await api.GirisAsync(ePosta, parola, kod);
        await YukleAsync();
    }

    public async Task CikisAsync(bool tumCihazlar = false)
    {
        // Paylaşılan cihazda bu kullanıcının uyarıları çıkıştan sonra bu tarayıcıya gelmesin: sunucudaki abonelik silinir.
        // Tarayıcıdaki abonelik kalır (aynı tarayıcıyı kullanan başka kullanıcının aboneliği de aynı adrese bağlı olabilir).
        try
        {
            if (js is not null)
            {
                await using var modul = await js.InvokeAsync<IJSObjectReference>("import", "./_content/BitsOtoTrade.Ui/bildirim.js");
                if (await modul.InvokeAsync<string?>("mevcutAdres") is { Length: > 0 } adres) await api.TarayiciAboneliginiSilAsync(adres);
            }
        }
        catch (Exception e) when (e is JSException or ApiHatasi or InvalidOperationException or TaskCanceledException)
        {
            // Bildirim desteği yoksa ya da silinemezse çıkış yine yapılır.
        }
        await api.CikisAsync(tumCihazlar);
        Kullanici = null;
        Hesaplar = [];
        SeciliHesap = null;
        Degisti?.Invoke();
    }

    public async Task HesapAcAsync(string ad, decimal tutar)
    {
        SeciliHesap = await api.HesapAcAsync(ad, tutar);
        await YukleAsync();
    }

    public void HesapSec(HesapYaniti hesap)
    {
        SeciliHesap = hesap;
        Degisti?.Invoke();
    }
}
