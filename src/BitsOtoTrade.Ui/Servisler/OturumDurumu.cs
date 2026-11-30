using BitsOtoTrade.Contracts;

namespace BitsOtoTrade.Ui.Servisler;

/// <summary>Oturum ve seçili hesap. Sayfalar değişikliğe abone olur.</summary>
public sealed class OturumDurumu(ApiIstemcisi api)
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

    public async Task CikisAsync()
    {
        await api.CikisAsync();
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
