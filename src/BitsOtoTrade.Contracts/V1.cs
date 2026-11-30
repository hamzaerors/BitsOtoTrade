namespace BitsOtoTrade.Contracts;

// /api/v1 sözleşmeleri. Web ve mobil aynı modelleri kullanır (K-025). Yayımlanmış alanlar değiştirilmez;
// uyumu bozan değişiklik /api/v2 ile gelir (architecture-rules). Zamanlar UTC (ISO 8601), fiyatlar ondalık.

public sealed record KurulumIstegi(string Ad, string EPosta, string Parola);

/// <summary>2FA kurulum adresi bir kez gösterilir; kullanıcı doğrulayıcı uygulamasına ekleyip ilk kodla onaylar.</summary>
public sealed record KurulumYaniti(Guid KullaniciId, string TotpKurulumAdresi);

public sealed record TotpOnayIstegi(string EPosta, string Parola, string Kod);

/// <summary>istemci: "web" (güvenli çerez) ya da "mobil" (erişim + yenileme belirteci).</summary>
public sealed record GirisIstegi(string EPosta, string Parola, string Kod, string Istemci = "web");

public sealed record YenilemeIstegi(string YenilemeBelirteci);

public sealed record KullaniciYaniti(Guid Id, string Ad, string EPosta);

public sealed record HesapYaniti(Guid Id, string Ad, string Tur, decimal YatirimTutari, DateTimeOffset Olusturma);

/// <summary>tur: "demo" ya da "gercek". Gerçek hesap 2. fazdadır; açılması kullanıcı onayı ister.</summary>
public sealed record HesapIstegi(string Ad, string Tur, decimal YatirimTutari);

public sealed record IzlemeYaniti(string Sembol, decimal? AlimOrani, DateTimeOffset Eklenme);

public sealed record IzlemeIstegi(decimal? AlimOrani);

public sealed record MumYaniti(DateTimeOffset Baslangic, decimal Acilis, decimal EnYuksek, decimal EnDusuk, decimal Kapanis, long Hacim, bool Duzeltilmis);

public sealed record CizimNoktasiYaniti(string Etiket, DateTimeOffset Zaman, decimal Fiyat);

public sealed record FormasyonYaniti(string Tur, string Yon, DateTimeOffset Tamamlanma, decimal Guven, IReadOnlyList<CizimNoktasiYaniti> Noktalar, decimal? Hedef, decimal? Gecersizlik);

public sealed record UyariBileseniYaniti(string Ad, decimal Puan, decimal EnCok, string Aciklama, bool VeriYetersiz);

public sealed record UyariYaniti(
    long Id, string Sembol, string Dilim, string Yon, DateTimeOffset MumBaslangici, DateTimeOffset GecerlilikBitisi,
    decimal Puan, string Guc, IReadOnlyList<UyariBileseniYaniti> Bilesenler, IReadOnlyList<string> Tetikler,
    decimal Giris, decimal Stop, decimal IlkHedef, bool Gecikmis);

public sealed record GenelDurumYaniti(
    string Sembol, string Dilim, string Trend, decimal Fiyat, decimal? Ema50, decimal? Ema100, decimal? Ema200,
    decimal? Rsi, string RsiBolgesi, bool? MacdSinyalUstunde, decimal? HacimKati, bool YapayVeri);

/// <summary>Servisin son işlediği mum ve gecikme; 2 mumdan (10 dk) fazla gecikmede panel uyarır.</summary>
public sealed record ServisDurumuYaniti(string Ad, DateTimeOffset? SonMum, DateTimeOffset SonCalisma, string Durum, bool Gecikmede);

public sealed record HataYaniti(string Hata);

/// <summary>SignalR hub yolu ve olay adları.</summary>
public static class CanliHub
{
    public const string Yol = "/hub/v1/canli";
    public const string YeniUyari = "YeniUyari";
}

/// <summary>Grafik için gösterge serileri; her dizi <see cref="Zamanlar"/> ile aynı uzunlukta, değer yoksa null (ısınma).</summary>
public sealed record GostergeYaniti(
    IReadOnlyList<DateTimeOffset> Zamanlar,
    IReadOnlyList<decimal?> Ema50, IReadOnlyList<decimal?> Ema100, IReadOnlyList<decimal?> Ema200,
    IReadOnlyList<decimal?> Rsi, IReadOnlyList<decimal?> Macd, IReadOnlyList<decimal?> Sinyal, IReadOnlyList<decimal?> Histogram);

/// <summary>Veri kaynağı: "yapay" ise ekranlar her yerde "yapay veri" etiketi gösterir (kırmızı çizgi 7).</summary>
public sealed record OrtamYaniti(string VeriKaynagi, bool YapayVeri);

/// <summary>Bildirim tercihleri: kanal → açık mı. Ekran her zaman açıktır. VAPID açık anahtarı tarayıcı aboneliği içindir.</summary>
public sealed record BildirimTercihleriYaniti(IReadOnlyDictionary<string, bool> Kanallar, string? VapidAcikAnahtar, bool SmsHazir);

public sealed record TercihIstegi(bool Acik);

public sealed record TarayiciAboneligiIstegi(string Adres, string P256dh, string Auth);
