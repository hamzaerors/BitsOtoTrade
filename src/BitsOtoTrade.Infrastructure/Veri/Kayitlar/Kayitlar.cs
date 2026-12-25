namespace BitsOtoTrade.Infrastructure.Veri.Kayitlar;

// Veritabanı kayıtları. Domain tiplerinden ayrı tutulur: şema değişikliği Domain'i etkilemez (architecture-rules).
// Para ve fiyat numeric(20,6); zamanlar UTC (timestamptz), ekranda İstanbul saatine çevrilir.

public sealed class KullaniciKaydi
{
    public Guid Id { get; set; }
    public required string Ad { get; set; }
    public required string EPosta { get; set; }
    public DateTimeOffset Olusturma { get; set; }

    /// <summary>PBKDF2 parola özeti (ASP.NET Core PasswordHasher biçimi). Parolanın kendisi saklanmaz.</summary>
    public string? ParolaOzeti { get; set; }

    /// <summary>İki adımlı doğrulama anahtarı, Data Protection ile şifreli (anahtarlar veritabanı dışında).</summary>
    public string? TotpSifreli { get; set; }

    /// <summary>Kullanıcı doğrulayıcı uygulamasından ilk kodu girip onayladı mı. Onaysızsa giriş yapılamaz.</summary>
    public bool TotpOnayli { get; set; }

    /// <summary>Son kabul edilen 2FA zaman adımı; aynı ya da daha eski adımdaki kod reddedilir (tekrar kullanım yok).</summary>
    public long? SonTotpAdimi { get; set; }

    /// <summary>Sistem sahibi: Demo süre sınırı yok (G-10). Kurulumda verilir.</summary>
    public bool SistemSahibi { get; set; }
}

public enum HesapTuru : short
{
    Demo = 1,
    Gercek = 2,
}

/// <summary>Kullanıcının bir hesabı (Demo ya da gerçek). Kullanıcıya ait her veri bir hesaba bağlıdır (N-01).</summary>
public sealed class HesapKaydi
{
    public Guid Id { get; set; }
    public Guid KullaniciId { get; set; }
    public required string Ad { get; set; }
    public HesapTuru Tur { get; set; }
    public decimal YatirimTutari { get; set; }
    public DateTimeOffset Olusturma { get; set; }
}

/// <summary>İzleme listesindeki pay ve hisse bazında alım oranı (R-02).</summary>
public sealed class IzlemeKaydi
{
    public Guid HesapId { get; set; }
    public required string Sembol { get; set; }
    public decimal? AlimOrani { get; set; }
    public DateTimeOffset Eklenme { get; set; }
}

/// <summary>Pay bilgisi: pazar ve tedbirler. Herkes için ortak piyasa verisidir (hesaba bağlı değil).</summary>
public sealed class PayKaydi
{
    public required string Sembol { get; set; }
    public short Pazar { get; set; }
    public int Tedbirler { get; set; }
    public DateTimeOffset Guncelleme { get; set; }
}

/// <summary>Mum. Tablo ay bazında bölümlenir; birincil anahtar (sembol, dilim, başlangıç).</summary>
public sealed class MumKaydi
{
    public required string Sembol { get; set; }
    public short Dilim { get; set; }
    public DateTimeOffset Baslangic { get; set; }
    public decimal Acilis { get; set; }
    public decimal EnYuksek { get; set; }
    public decimal EnDusuk { get; set; }
    public decimal Kapanis { get; set; }
    public long Hacim { get; set; }
    public bool Duzeltilmis { get; set; }
}

/// <summary>Formasyon tespiti; çizim noktaları jsonb.</summary>
public sealed class FormasyonKaydi
{
    public long Id { get; set; }
    public required string Sembol { get; set; }
    public short Dilim { get; set; }
    public short Tur { get; set; }
    public DateTimeOffset Tamamlanma { get; set; }
    public decimal Guven { get; set; }
    public required string Noktalar { get; set; }
    public decimal? Hedef { get; set; }
    public decimal? Gecersizlik { get; set; }
    public decimal? KirilanSeviye { get; set; }
}

/// <summary>Üretilen uyarı (G-06). Analiz çıktısı herkes için ortaktır; kime gönderildiği bildirim kayıtlarındadır.</summary>
public sealed class UyariKaydi
{
    public long Id { get; set; }
    public required string Sembol { get; set; }
    public short Dilim { get; set; }
    public short Yon { get; set; }
    public DateTimeOffset MumBaslangici { get; set; }
    public DateTimeOffset GecerlilikBitisi { get; set; }
    public decimal Puan { get; set; }
    public short Guc { get; set; }
    public required string Bilesenler { get; set; }
    public required string Tetikler { get; set; }
    public decimal Giris { get; set; }
    public decimal Stop { get; set; }
    public decimal IlkHedef { get; set; }
    public bool Gecikmis { get; set; }
    public DateTimeOffset Olusturma { get; set; }

    /// <summary>G-19 sonucu: 1 hedef, 2 stop, 3 süre doldu; null ise henüz açık.</summary>
    public short? SonucTur { get; set; }
    public DateTimeOffset? SonucZamani { get; set; }
    public decimal? SonucGetiri { get; set; }
    public decimal? SonucR { get; set; }
}

/// <summary>Hesap ayarı (jsonb) ve değişiklik geçmişi.</summary>
public sealed class AyarKaydi
{
    public Guid HesapId { get; set; }
    public required string Anahtar { get; set; }
    public required string Deger { get; set; }
    public DateTimeOffset Guncelleme { get; set; }
}

public sealed class AyarGecmisiKaydi
{
    public long Id { get; set; }
    public Guid HesapId { get; set; }
    public required string Anahtar { get; set; }
    public string? EskiDeger { get; set; }
    public required string YeniDeger { get; set; }
    public DateTimeOffset Zaman { get; set; }
}

/// <summary>
/// Oturum (PRJ-0004 T14): her girişte bir satır; erişim ve yenileme belirteci ile çerez bu kimliği taşır. Çıkışta iptal edilir;
/// iptal edilmiş oturumun belirteci ya da çerezi kabul edilmez.
/// </summary>
public sealed class OturumKaydi
{
    public Guid Id { get; set; }
    public Guid KullaniciId { get; set; }
    public required string Istemci { get; set; }
    public DateTimeOffset Olusturma { get; set; }
    public DateTimeOffset SonYenileme { get; set; }
    public DateTimeOffset? Iptal { get; set; }
}

/// <summary>Kullanıcıya ait ayar (ör. uyarı filtresi): hesaptan bağımsız, kullanıcı kapsamında (RLS).</summary>
public sealed class KullaniciAyarKaydi
{
    public Guid KullaniciId { get; set; }
    public required string Anahtar { get; set; }
    public required string Deger { get; set; }
    public DateTimeOffset Guncelleme { get; set; }
}

public sealed class KullaniciAyarGecmisiKaydi
{
    public long Id { get; set; }
    public Guid KullaniciId { get; set; }
    public required string Anahtar { get; set; }
    public string? EskiDeger { get; set; }
    public required string YeniDeger { get; set; }
    public DateTimeOffset Zaman { get; set; }
}

/// <summary>Servislerin sağlık kaydı (tek satır / servis).</summary>
public sealed class ServisDurumuKaydi
{
    public required string Ad { get; set; }
    public DateTimeOffset? SonMum { get; set; }
    public DateTimeOffset SonCalisma { get; set; }
    public required string Durum { get; set; }
}

/// <summary>Kullanıcının bir bildirim kanalını açıp açmadığı (varsayılan kapalı, G-07).</summary>
public sealed class BildirimTercihiKaydi
{
    public Guid KullaniciId { get; set; }
    public required string Kanal { get; set; }
    public bool Acik { get; set; }
}

/// <summary>Tarayıcı push aboneliği (endpoint + şifreleme anahtarları). Sır değil ama kullanıcıya aittir.</summary>
public sealed class TarayiciAboneligiKaydi
{
    public long Id { get; set; }
    public Guid KullaniciId { get; set; }
    public required string Adres { get; set; }
    public required string P256dh { get; set; }
    public required string Auth { get; set; }
    public DateTimeOffset Olusturma { get; set; }
}

/// <summary>Bildirim kuyruğu (outbox): (uyarı, kullanıcı, kanal) başına bir satır.</summary>
public sealed class BildirimKaydi
{
    public long Id { get; set; }
    public Guid KullaniciId { get; set; }
    public long UyariId { get; set; }
    public required string Kanal { get; set; }
    public short Durum { get; set; }
    public int Deneme { get; set; }
    public string? SonHata { get; set; }
    public DateTimeOffset Olusturma { get; set; }
    public DateTimeOffset Guncelleme { get; set; }
}

/// <summary>Bir Demo denemesi: sanal tutar, başlangıç, 7 gün sınırı (sahipte yok) ve bitince sonucu (G-10).</summary>
public sealed class DemoOturumuKaydi
{
    public long Id { get; set; }
    public Guid HesapId { get; set; }
    public decimal BaslangicTutari { get; set; }
    public DateTimeOffset Baslangic { get; set; }
    public DateTimeOffset? BitisSiniri { get; set; }
    public DateTimeOffset? Bitis { get; set; }
    public string? BitisNedeni { get; set; }
    public decimal? SonucTutari { get; set; }

    /// <summary>T27: oturum başlatılırken seçilen analiz ufku ve strateji profili (oturum boyunca değişmez).</summary>
    public short AnalizUfku { get; set; }
    public short StratejiProfili { get; set; }

    /// <summary>T28: BIST 100 filtresi ve gece taşıma seçimi.</summary>
    public bool BistFiltresi { get; set; } = true;
    public bool GeceTasima { get; set; }

    /// <summary>T33: seçilen modüller (<see cref="Domain.Islem.ModulKodu"/> metni); null: seçim yok.</summary>
    public string? Moduller { get; set; }
}

/// <summary>Hesabın işlem durumu anlık görüntüsü (nakit, pozisyonlar, bekleyen emirler, gün başı, zirve, koruma, kilitler; R-09).</summary>
public sealed class IslemDurumuKaydi
{
    public Guid HesapId { get; set; }
    public long OturumId { get; set; }
    public required string Durum { get; set; }
    public DateTimeOffset Guncelleme { get; set; }
}

/// <summary>Gerçekleşen alım ya da satış ve tetikleyen uyarı.</summary>
public sealed class IslemGecmisiKaydi
{
    public long Id { get; set; }
    public Guid HesapId { get; set; }
    public long OturumId { get; set; }
    public Guid EmirKimligi { get; set; }
    public required string Sembol { get; set; }
    public short Yon { get; set; }
    public long Adet { get; set; }
    public decimal Fiyat { get; set; }
    public decimal Komisyon { get; set; }
    public DateTimeOffset Zaman { get; set; }
    public required string Neden { get; set; }
    public long? UyariId { get; set; }
}

/// <summary>Risk kapısı kararı ya da olayı (ret gerekçesi, sınır, koruma, stop...).</summary>
public sealed class RiskOlayiKaydi
{
    public long Id { get; set; }
    public Guid HesapId { get; set; }
    public long OturumId { get; set; }
    public DateTimeOffset Zaman { get; set; }
    public short Tur { get; set; }
    public string? Sembol { get; set; }
    public required string Aciklama { get; set; }

    /// <summary>Sınır olaylarında tetiklendiği andaki tutar ve aşılan çizgi (sarkma ölçümü).</summary>
    public decimal? Tutar { get; set; }
    public decimal? Sinir { get; set; }
}

/// <summary>Bir Demo gününün tutar özeti: gün başı, son, gün içi en yüksek ve en düşük, zirve.</summary>
public sealed class GunlukSonucKaydi
{
    public Guid HesapId { get; set; }
    public DateOnly Gun { get; set; }
    public long OturumId { get; set; }
    public decimal GunBasi { get; set; }
    public decimal Son { get; set; }
    public decimal EnYuksek { get; set; }
    public decimal EnDusuk { get; set; }
    public decimal Zirve { get; set; }
}

/// <summary>Para ekleme (+) ya da çekme (−); kâr/zarar sayılmaz (R-15).</summary>
public sealed class ParaHareketiKaydi
{
    public long Id { get; set; }
    public Guid HesapId { get; set; }
    public long OturumId { get; set; }
    public decimal Tutar { get; set; }
    public DateTimeOffset Zaman { get; set; }
}

/// <summary>Ekrandan başlatılan geriye dönük test (PRJ-0004 T26). Kullanıcıya ait (RLS); sonuç tamamlanınca JSON olarak yazılır.</summary>
public sealed class GeriTestKaydi
{
    public long Id { get; set; }
    public Guid KullaniciId { get; set; }
    public short Durum { get; set; }
    /// <summary>Virgülle ayrılmış pay kodları.</summary>
    public required string Paylar { get; set; }
    public DateOnly? Baslangic { get; set; }
    public DateOnly? Bitis { get; set; }
    public decimal Tutar { get; set; }
    public decimal AlimOrani { get; set; }
    public DateTimeOffset Olusturma { get; set; }
    public DateTimeOffset Guncelleme { get; set; }
    public string? Hata { get; set; }
    public string? Sonuc { get; set; }

    /// <summary>T27: <see cref="Domain.Islem.AnalizUfku"/> ve <see cref="Domain.Islem.StratejiProfili"/>.</summary>
    public short AnalizUfku { get; set; }
    public short StratejiProfili { get; set; }

    /// <summary>T28: BIST 100 filtresi ve gece taşıma seçimi.</summary>
    public bool BistFiltresi { get; set; } = true;
    public bool GeceTasima { get; set; }

    /// <summary>T33: seçilen modüller (<see cref="Domain.Islem.ModulKodu"/> metni); null: seçim yok.</summary>
    public string? Moduller { get; set; }
}
