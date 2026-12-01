using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using BitsOtoTrade.Application.Guvenlik;
using BitsOtoTrade.Application.Zaman;
using BitsOtoTrade.Contracts;
using BitsOtoTrade.Infrastructure.Depolar;
using BitsOtoTrade.Infrastructure.Veri.Kayitlar;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Identity;

namespace BitsOtoTrade.Api.Guvenlik;

/// <summary>
/// Kullanıcı kurulumu, iki adımlı doğrulama ve giriş kontrolü (G-17, security-rules). Parola PBKDF2 özetiyle,
/// 2FA anahtarı Data Protection ile kullanıcıya bağlı amaçla şifreli saklanır. Hiçbir sır log'a yazılmaz.
/// </summary>
public sealed class KimlikServisi(
    KimlikDeposu kimlik, HesapDeposu hesaplar, IDataProtectionProvider koruma, ISaat saat, IConfiguration ayar, ILogger<KimlikServisi> log)
{
    public const int EnKisaParola = 12;
    private readonly PasswordHasher<KullaniciKaydi> _ozetleyici = new();

    /// <summary>
    /// İki adımlı doğrulama herkes için zorunlu mu (G-17). Zorunlu değilse (yalnız geliştirme; başlangıç denetimi üretimde reddeder,
    /// K-035) her kullanıcı Profil'den açar ya da kapatır: açan kullanıcıdan kod istenir, açmayan yalnız parolayla girer.
    /// Herkes için yeniden zorunlu yapma işi ertelendi (geliştirme tamamlanınca).
    /// </summary>
    public bool IkiAdimZorunlu { get; } = ayar.GetValue("Guvenlik:IkiAdimZorunlu", true);

    public static bool IkiAdimAcik(KullaniciKaydi k) => k.TotpOnayli && k.TotpSifreli is not null;

    private IDataProtector TotpKoruyucu(Guid kullanici) => koruma.CreateProtector("BitsOtoTrade.Totp.v1", kullanici.ToString());

    /// <summary>Kurulum anahtarı ayarlanmamışsa kurulum ucu kapalıdır.</summary>
    public bool KurulumAnahtariDogruMu(string? verilen)
    {
        var beklenen = ayar["Kurulum:Anahtar"];
        if (string.IsNullOrEmpty(beklenen) || string.IsNullOrEmpty(verilen)) return false;
        return CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(beklenen), Encoding.UTF8.GetBytes(verilen));
    }

    public async Task<KurulumYaniti> KullaniciKurAsync(KurulumIstegi istek, CancellationToken iptal)
    {
        if (istek.Parola.Length < EnKisaParola)
            throw new KimlikHatasi($"Parola en az {EnKisaParola} karakter olmalı.");
        var id = await hesaplar.KullaniciOlusturAsync(istek.Ad, istek.EPosta, saat.SimdiUtc, iptal, istek.SistemSahibi);
        var kayit = (await kimlik.KullaniciAsync(id, iptal))!;
        var anahtar = Totp.YeniAnahtar();
        await kimlik.KimlikBilgisiYazAsync(id, _ozetleyici.HashPassword(kayit, istek.Parola),
            TotpKoruyucu(id).Protect(Convert.ToBase64String(anahtar)), iptal);
        log.LogInformation("Kullanıcı kuruldu {KullaniciId}; 2FA onayı bekleniyor", id);
        return new KurulumYaniti(id, Totp.KurulumAdresi(anahtar, kayit.EPosta));
    }

    public async Task TotpOnaylaAsync(TotpOnayIstegi istek, CancellationToken iptal)
    {
        var k = await DogrulaAsync(istek.EPosta, istek.Parola, istek.Kod, onayGerekli: false, iptal)
            ?? throw new KimlikHatasi("E-posta, parola ya da kod hatalı.");
        await kimlik.TotpOnaylaAsync(k.Id, iptal);
        log.LogInformation("2FA onaylandı {KullaniciId}", k.Id);
    }

    /// <summary>Parola ve 2FA kodu doğruysa kullanıcıyı döner. Hangi bilginin yanlış olduğu söylenmez.</summary>
    public async Task<KullaniciKaydi?> DogrulaAsync(string ePosta, string parola, string kod, bool onayGerekli, CancellationToken iptal)
    {
        var k = await kimlik.GirisIcinAsync(ePosta, iptal);
        if (onayGerekli && !IkiAdimZorunlu && k is { ParolaOzeti: not null } && !IkiAdimAcik(k))
            // 2FA zorunlu değil ve kullanıcı açmamış (yalnız geliştirme): parola yeterli.
            return _ozetleyici.VerifyHashedPassword(k, k.ParolaOzeti, parola) == PasswordVerificationResult.Failed ? null : k;
        if (k?.ParolaOzeti is null || k.TotpSifreli is null || (onayGerekli && !k.TotpOnayli))
        {
            _ozetleyici.VerifyHashedPassword(new KullaniciKaydi { Ad = "", EPosta = "" }, SahteOzet, parola); // süre farkı vermemek için
            return null;
        }
        if (_ozetleyici.VerifyHashedPassword(k, k.ParolaOzeti, parola) == PasswordVerificationResult.Failed) return null;
        var anahtar = Convert.FromBase64String(TotpKoruyucu(k.Id).Unprotect(k.TotpSifreli));
        // Kod geçerli ve daha önce kullanılmamış olmalı (ele geçirilen kod ikinci oturum açamaz).
        return Totp.EslesenAdim(anahtar, kod, saat.SimdiUtc) is { } adim && await kimlik.TotpAdiminiKullanAsync(k.Id, adim, iptal) ? k : null;
    }

    // ---- Kullanıcının kendi 2FA ayarı (Profil) ----

    /// <summary>Parola doğruysa yeni 2FA anahtarı üretir (onaysız); doğrulayıcıya eklenip ilk kodla onaylanınca açılır.</summary>
    public async Task<IkiAdimKurulumYaniti> IkiAdimBaslatAsync(Guid kullanici, string parola, CancellationToken iptal)
    {
        var k = await kimlik.KullaniciAsync(kullanici, iptal) ?? throw new KimlikHatasi("Kullanıcı bulunamadı.");
        if (IkiAdimAcik(k)) throw new KimlikHatasi("İki adımlı doğrulama zaten açık.");
        if (k.ParolaOzeti is null || _ozetleyici.VerifyHashedPassword(k, k.ParolaOzeti, parola) == PasswordVerificationResult.Failed)
            throw new KimlikHatasi("Parola hatalı.");
        var anahtar = Totp.YeniAnahtar();
        await kimlik.TotpAnahtariYazAsync(kullanici, TotpKoruyucu(kullanici).Protect(Convert.ToBase64String(anahtar)), iptal);
        return new IkiAdimKurulumYaniti(Totp.KurulumAdresi(anahtar, k.EPosta), Totp.Base32Kodla(anahtar));
    }

    /// <summary>Başlatılmış anahtarı doğrulayıcıdaki kodla onaylar; 2FA açılır.</summary>
    public async Task IkiAdimOnaylaAsync(Guid kullanici, string kod, CancellationToken iptal)
    {
        var k = await kimlik.KullaniciAsync(kullanici, iptal) ?? throw new KimlikHatasi("Kullanıcı bulunamadı.");
        if (IkiAdimAcik(k)) throw new KimlikHatasi("İki adımlı doğrulama zaten açık.");
        if (k.TotpSifreli is null) throw new KimlikHatasi("Önce etkinleştirmeyi başlatın.");
        if (!await KodDogruMuAsync(k, kod, iptal)) throw new KimlikHatasi("Kod hatalı.");
        await kimlik.TotpOnaylaAsync(kullanici, iptal);
        log.LogInformation("2FA kullanıcı tarafından açıldı {KullaniciId}", kullanici);
    }

    /// <summary>Parola ve geçerli kodla 2FA kapatılır; zorunluyken kapatılamaz.</summary>
    public async Task IkiAdimKapatAsync(Guid kullanici, string parola, string kod, CancellationToken iptal)
    {
        if (IkiAdimZorunlu) throw new KimlikHatasi("İki adımlı doğrulama zorunlu; kapatılamaz.");
        var k = await kimlik.KullaniciAsync(kullanici, iptal) ?? throw new KimlikHatasi("Kullanıcı bulunamadı.");
        if (!IkiAdimAcik(k)) throw new KimlikHatasi("İki adımlı doğrulama zaten kapalı.");
        if (_ozetleyici.VerifyHashedPassword(k, k.ParolaOzeti!, parola) == PasswordVerificationResult.Failed || !await KodDogruMuAsync(k, kod, iptal))
            throw new KimlikHatasi("Parola ya da kod hatalı.");
        await kimlik.TotpKapatAsync(kullanici, iptal);
        log.LogInformation("2FA kullanıcı tarafından kapatıldı {KullaniciId}", kullanici);
    }

    private async Task<bool> KodDogruMuAsync(KullaniciKaydi k, string kod, CancellationToken iptal)
    {
        var anahtar = Convert.FromBase64String(TotpKoruyucu(k.Id).Unprotect(k.TotpSifreli!));
        return Totp.EslesenAdim(anahtar, kod, saat.SimdiUtc) is { } adim && await kimlik.TotpAdiminiKullanAsync(k.Id, adim, iptal);
    }

    public static ClaimsPrincipal Kimlik(KullaniciKaydi k, string sema, Guid oturum) => new(new ClaimsIdentity(
        [new Claim(ClaimTypes.NameIdentifier, k.Id.ToString()), new Claim(ClaimTypes.Name, k.Ad), new Claim(OturumDenetimi.Iddia, oturum.ToString())], sema));

    private static readonly string SahteOzet = new PasswordHasher<KullaniciKaydi>().HashPassword(new KullaniciKaydi { Ad = "", EPosta = "" }, "sahte-parola-zamanlama");
}

public sealed class KimlikHatasi(string mesaj) : Exception(mesaj);

public static class KimlikUzantilari
{
    public static Guid KullaniciId(this ClaimsPrincipal p) =>
        Guid.TryParse(p.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : throw new UnauthorizedAccessException();

    public static Guid? OturumId(this ClaimsPrincipal p) => Guid.TryParse(p.FindFirstValue(OturumDenetimi.Iddia), out var id) ? id : null;
}
