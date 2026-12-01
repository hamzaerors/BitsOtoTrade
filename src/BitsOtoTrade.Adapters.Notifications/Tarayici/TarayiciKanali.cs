using System.Net;
using System.Text;
using System.Text.Json;
using BitsOtoTrade.Application.Bildirim;
using BitsOtoTrade.Application.Zaman;

namespace BitsOtoTrade.Adapters.Notifications.Tarayici;

/// <summary>
/// Tarayıcı bildirimi (Web Push): içerik RFC 8291 ile şifrelenip aboneliğin push servisine gönderilir; sayfa kapalıyken
/// de servis çalışanı (service worker) bildirimi gösterir. 404/410 → abonelik geçersiz (kalıcı hata).
/// </summary>
public sealed class TarayiciKanali(HttpClient http, Vapid? vapid, ISaat saat) : IBildirimKanali
{
    public string Ad => Kanal.Tarayici;
    public bool Hazir => vapid is not null;

    public async Task<GonderimSonucu> GonderAsync(BildirimHedefi hedef, BildirimMesaji mesaj, CancellationToken iptal)
    {
        if (vapid is null) return new GonderimSonucu(GonderimDurumu.GeciciHata, "VAPID anahtarı yapılandırılmamış");
        if (!Uri.TryCreate(hedef.Adres, UriKind.Absolute, out var adres) || adres.Scheme != Uri.UriSchemeHttps
            || !AbonelikDogrulama.GecerliMi(hedef.P256dh, hedef.Auth, out var anahtarHatasi))
            return new GonderimSonucu(GonderimDurumu.KaliciHata, "geçersiz abonelik");

        var icerik = JsonSerializer.SerializeToUtf8Bytes(new { baslik = mesaj.Baslik, govde = mesaj.Govde, baglanti = mesaj.Baglanti });
        var govde = WebPushSifreleme.Sifrele(icerik, AbonelikDogrulama.Coz(hedef.P256dh)!, AbonelikDogrulama.Coz(hedef.Auth)!);
        using var istek = new HttpRequestMessage(HttpMethod.Post, adres) { Content = new ByteArrayContent(govde) };
        istek.Content.Headers.ContentType = new("application/octet-stream");
        istek.Content.Headers.ContentEncoding.Add("aes128gcm");
        istek.Headers.TryAddWithoutValidation("Authorization", vapid.Baslik(adres, saat.SimdiUtc));
        istek.Headers.TryAddWithoutValidation("TTL", "900");      // 15 dk: uyarının geçerliliğinden uzun tutulmaz
        istek.Headers.TryAddWithoutValidation("Urgency", "high");
        try
        {
            using var yanit = await http.SendAsync(istek, iptal);
            if (yanit.IsSuccessStatusCode) return new GonderimSonucu(GonderimDurumu.Gonderildi);
            return yanit.StatusCode is HttpStatusCode.NotFound or HttpStatusCode.Gone
                ? new GonderimSonucu(GonderimDurumu.KaliciHata, $"abonelik geçersiz ({(int)yanit.StatusCode})")
                : new GonderimSonucu(GonderimDurumu.GeciciHata, $"push servisi {(int)yanit.StatusCode}");
        }
        catch (HttpRequestException e)
        {
            return new GonderimSonucu(GonderimDurumu.GeciciHata, e.Message);
        }
        catch (OperationCanceledException) when (!iptal.IsCancellationRequested)
        {
            // HttpClient zaman aşımı: push servisi yanıt vermedi; sonraki turda yeniden denenir.
            return new GonderimSonucu(GonderimDurumu.GeciciHata, "push servisi zaman aşımı");
        }
    }
}
