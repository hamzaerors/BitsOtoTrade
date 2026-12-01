using BitsOtoTrade.Application.Bildirim;
using MailKit.Net.Smtp;
using MailKit.Security;
using MimeKit;

namespace BitsOtoTrade.Adapters.Notifications.EPosta;

/// <summary>SMTP ayarları. Parola user-secrets ya da ortam değişkeninden gelir; repoya ve log'a yazılmaz (N-05).</summary>
public sealed record SmtpAyarlari(string Sunucu, int Port, string Kullanici, string Parola, string Gonderen, bool StartTls = true)
{
    public override string ToString() => $"{Kullanici}@{Sunucu}:{Port}"; // parola maskelenir
}

/// <summary>E-posta kanalı (MailKit, MIT). SMTP ayarlanmamışsa kanal hazır değildir; kuyruk kaydı "atlandı" olur.</summary>
public sealed class EPostaKanali(SmtpAyarlari? ayar, string uygulamaAdresi) : IBildirimKanali
{
    public string Ad => Kanal.EPosta;
    public bool Hazir => ayar is not null;

    public async Task<GonderimSonucu> GonderAsync(BildirimHedefi hedef, BildirimMesaji mesaj, CancellationToken iptal)
    {
        if (ayar is null) return new GonderimSonucu(GonderimDurumu.GeciciHata, "SMTP yapılandırılmamış");
        var eposta = new MimeMessage();
        try
        {
            eposta.From.Add(MailboxAddress.Parse(ayar.Gonderen));
            eposta.To.Add(MailboxAddress.Parse(hedef.Adres));
        }
        catch (ParseException)
        {
            return new GonderimSonucu(GonderimDurumu.KaliciHata, "geçersiz e-posta adresi");
        }
        eposta.Subject = mesaj.Baslik;
        eposta.Body = new TextPart("plain") { Text = $"{mesaj.Govde}\n\n{uygulamaAdresi.TrimEnd('/')}{mesaj.Baglanti}" };
        try
        {
            using var smtp = new SmtpClient { Timeout = 15_000 };
            await smtp.ConnectAsync(ayar.Sunucu, ayar.Port, ayar.StartTls ? SecureSocketOptions.StartTls : SecureSocketOptions.Auto, iptal);
            if (!string.IsNullOrEmpty(ayar.Kullanici)) await smtp.AuthenticateAsync(ayar.Kullanici, ayar.Parola, iptal);
            await smtp.SendAsync(eposta, iptal);
            await smtp.DisconnectAsync(true, iptal);
            return new GonderimSonucu(GonderimDurumu.Gonderildi);
        }
        catch (Exception e) when (e is SmtpCommandException or SmtpProtocolException or System.Net.Sockets.SocketException or IOException or AuthenticationException)
        {
            // Hata mesajı sunucunun yanıtıdır; parola içermez.
            return new GonderimSonucu(GonderimDurumu.GeciciHata, e.Message);
        }
        catch (Exception e) when (e is TimeoutException || e is OperationCanceledException && !iptal.IsCancellationRequested)
        {
            return new GonderimSonucu(GonderimDurumu.GeciciHata, "SMTP zaman aşımı");
        }
    }
}

/// <summary>SMS kanalı: sağlayıcı seçilene kadar (Q-012) hazır değildir.</summary>
public sealed class SmsKanali : IBildirimKanali
{
    public string Ad => Kanal.Sms;
    public bool Hazir => false;

    public Task<GonderimSonucu> GonderAsync(BildirimHedefi hedef, BildirimMesaji mesaj, CancellationToken iptal) =>
        Task.FromResult(new GonderimSonucu(GonderimDurumu.GeciciHata, "SMS sağlayıcısı seçilmedi (Q-012)"));
}
