namespace BitsOtoTrade.Application.Bildirim;

/// <summary>Bildirim kanalları (G-07). Ekran her zaman açıktır ve burada yer almaz; bunlar profilden açılır.</summary>
public static class Kanal
{
    public const string Tarayici = "tarayici";
    public const string EPosta = "eposta";
    public const string Sms = "sms";
    public static readonly string[] Hepsi = [Tarayici, EPosta, Sms];
}

public sealed record BildirimMesaji(string Baslik, string Govde, string Baglanti);

/// <summary>Bir kullanıcının bir kanaldaki adresi: e-posta adresi ya da tarayıcı aboneliği (endpoint + anahtarlar).</summary>
public sealed record BildirimHedefi(Guid KullaniciId, string Kanal, string Adres, string? P256dh = null, string? Auth = null);

public enum GonderimDurumu
{
    Gonderildi,
    GeciciHata,

    /// <summary>Hedef artık geçersiz (ör. tarayıcı aboneliği silinmiş, 404/410): yeniden denenmez, abonelik kaldırılır.</summary>
    KaliciHata,
}

public sealed record GonderimSonucu(GonderimDurumu Durum, string? Hata = null);

/// <summary>Bir bildirim kanalı (N-02): yeni kanal (ör. mobil anlık bildirim) bu arayüzle eklenir.</summary>
public interface IBildirimKanali
{
    string Ad { get; }

    /// <summary>Kanal yapılandırılmış mı (ör. SMTP ayarı ya da SMS sağlayıcısı var mı).</summary>
    bool Hazir { get; }

    Task<GonderimSonucu> GonderAsync(BildirimHedefi hedef, BildirimMesaji mesaj, CancellationToken iptal);
}

public enum KuyrukDurumu : short
{
    Bekliyor = 0,
    Gonderildi = 1,
    Basarisiz = 2,
    Atlandi = 3,
}

public sealed record KuyrukKaydi(long Id, Guid KullaniciId, long UyariId, string Kanal, int Deneme, DateTimeOffset Olusturma);

/// <summary>Yeni (gecikmemiş) uyarının bildirim için gereken özü.</summary>
public sealed record BildirilecekUyari(long Id, string Sembol, string Dilim, string Yon, decimal Puan, string Guc, decimal Giris, decimal Stop, decimal IlkHedef, DateTimeOffset MumBaslangici);

/// <summary>Bildirim kuyruğu ve tercihleri (Infrastructure uygular). Kullanıcı verisi kullanıcı kapsamında okunur (RLS).</summary>
public interface IBildirimDeposu
{
    Task<IReadOnlyList<BildirilecekUyari>> YeniUyarilarAsync(DateTimeOffset sonra, CancellationToken iptal);
    Task<IReadOnlyList<Guid>> PayiIzleyenlerAsync(string sembol, CancellationToken iptal);
    Task<IReadOnlyList<BildirimHedefi>> HedeflerAsync(Guid kullanici, CancellationToken iptal);

    /// <summary>Sistem sahibi kullanıcıların kimlikleri (sistem alarmı alıcıları; yalnız kimlik).</summary>
    Task<IReadOnlyList<Guid>> SistemSahipleriAsync(CancellationToken iptal);

    /// <summary>Kullanıcının uyarı filtresi; kayıt yoksa <see cref="UyariFiltresi.Varsayilan"/> (hepsi).</summary>
    Task<UyariFiltresi> UyariFiltresiAsync(Guid kullanici, CancellationToken iptal);

    /// <summary>Kuyruğa ekler; aynı (uyarı, kullanıcı, kanal) zaten varsa eklemez.</summary>
    Task KuyrugaEkleAsync(Guid kullanici, long uyariId, string kanal, DateTimeOffset an, CancellationToken iptal);

    Task<IReadOnlyList<KuyrukKaydi>> BekleyenlerAsync(Guid kullanici, CancellationToken iptal);
    Task<int> SonSaatteGonderilenAsync(Guid kullanici, string kanal, DateTimeOffset an, CancellationToken iptal);
    Task SonucYazAsync(Guid kullanici, long kayitId, KuyrukDurumu durum, int deneme, string? hata, DateTimeOffset an, CancellationToken iptal);
    Task TarayiciAboneliginiSilAsync(Guid kullanici, string adres, CancellationToken iptal);
}
