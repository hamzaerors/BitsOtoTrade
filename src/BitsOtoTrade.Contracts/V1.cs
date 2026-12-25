namespace BitsOtoTrade.Contracts;

// /api/v1 sözleşmeleri. Web ve mobil aynı modelleri kullanır (K-025). Yayımlanmış alanlar değiştirilmez;
// uyumu bozan değişiklik /api/v2 ile gelir (architecture-rules). Zamanlar UTC (ISO 8601), fiyatlar ondalık.

/// <summary>Kurulum anahtarıyla kullanıcı açar. Varsayılan sistem sahibi (Demo süre sınırı yok); false son kullanıcıdır (7 gün).</summary>
public sealed record KurulumIstegi(string Ad, string EPosta, string Parola, bool SistemSahibi = true);

/// <summary>2FA kurulum adresi bir kez gösterilir; kullanıcı doğrulayıcı uygulamasına ekleyip ilk kodla onaylar.</summary>
public sealed record KurulumYaniti(Guid KullaniciId, string TotpKurulumAdresi);

public sealed record TotpOnayIstegi(string EPosta, string Parola, string Kod);

/// <summary>istemci: "web" (güvenli çerez) ya da "mobil" (erişim + yenileme belirteci).</summary>
public sealed record GirisIstegi(string EPosta, string Parola, string Kod, string Istemci = "web");

/// <summary>Giriş ekranı seçenekleri (anonim): iki adımlı doğrulama herkes için zorunlu mu (geliştirmede değil, K-035).</summary>
public sealed record OturumSecenekleriYaniti(bool IkiAdimZorunlu);

/// <summary>Kullanıcının 2FA durumu: açık mı, herkes için zorunlu mu (zorunluyken kapatılamaz).</summary>
public sealed record IkiAdimDurumuYaniti(bool Acik, bool Zorunlu);

/// <summary>2FA etkinleştirme: doğrulayıcıya eklenecek adres ve elle girilecek anahtar (yalnız bir kez gösterilir).</summary>
public sealed record IkiAdimKurulumYaniti(string KurulumAdresi, string Anahtar);

public sealed record IkiAdimBaslatIstegi(string Parola);
public sealed record IkiAdimOnayIstegi(string Kod);
public sealed record IkiAdimKapatIstegi(string Parola, string Kod);

public sealed record YenilemeIstegi(string YenilemeBelirteci);

public sealed record KullaniciYaniti(Guid Id, string Ad, string EPosta);

public sealed record HesapYaniti(Guid Id, string Ad, string Tur, decimal YatirimTutari, DateTimeOffset Olusturma);

/// <summary>tur: "demo" ya da "gercek". Gerçek hesap 2. fazdadır; açılması kullanıcı onayı ister.</summary>
public sealed record HesapIstegi(string Ad, string Tur, decimal YatirimTutari);

/// <summary>İzleme listesi satırı. Fiyat alanları 5 dakikalık mumlardan; veri yoksa boş. Son uyarı yoksa boş.</summary>
public sealed record IzlemeYaniti(string Sembol, decimal? AlimOrani, DateTimeOffset Eklenme,
    decimal? SonFiyat = null, decimal? GunlukDegisim = null, SonUyariOzetiYaniti? SonUyari = null);

/// <summary>Kullanıcının uyarı filtresi (pano ve bildirim). Uyarı üretimini ve Demo kararlarını değiştirmez.</summary>
public sealed record UyariFiltresiYaniti(decimal EnDusukPuan, bool YalnizGuclu, IReadOnlyList<string> Dilimler, decimal UretimEsigi, decimal GucluEsigi);

public sealed record UyariFiltresiIstegi(decimal EnDusukPuan, bool YalnizGuclu, IReadOnlyList<string> Dilimler);

public sealed record AyarDegisikligiYaniti(DateTimeOffset Zaman, string? Eski, string Yeni);

/// <summary>Salt okunur parametre. Birim: "oran" (0,05 = %5), "adet", "tl", "mum", "kat", "puan".</summary>
public sealed record ParametreYaniti(string Grup, string Kural, string Ad, decimal Deger, string Birim);

/// <summary>Canlılık (süreç ayakta). Sürüm "0.4.0+commit".</summary>
public sealed record CanlilikYaniti(string Durum, string Surum, DateTimeOffset Baslangic);

/// <summary>Hazırlık: "hazir" (hepsi iyi), "uyari" (çalışır ama dikkat), "hazir-degil" (503).</summary>
public sealed record HazirlikYaniti(string Durum, string Surum, IReadOnlyList<KontrolYaniti> Kontroller);

public sealed record KontrolYaniti(string Ad, string Durum, string Aciklama);

public sealed record SonUyariOzetiYaniti(long Id, string Yon, decimal Puan, string Guc, DateTimeOffset MumBaslangici);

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

// ---- Demo ve işlem takibi (T14–T16). Tutarlar TL, zamanlar UTC. Ekranda "Demo · sanal para" etiketi zorunlu (G-11). ----

/// <summary>
/// T27: ufuk "gunici" (varsayılan), "haftalik" ya da "aylik"; strateji "gelismis" (varsayılan) ya da "klasik".
/// T28: BIST 100 filtresi (boşsa açık) ve gece taşıma (boşsa kapalı); ikisi yalnız geliştirilmiş stratejide geçerlidir.
/// </summary>
public sealed record DemoBaslatIstegi(decimal Tutar, string? Ufuk = null, string? Strateji = null, bool? BistFiltresi = null, bool? GeceTasima = null,
    string? Moduller = null);

/// <summary>R-15: pozitif ekleme, negatif çekme; kâr/zarar sayılmaz.</summary>
public sealed record ParaHareketiIstegi(decimal Tutar);

public sealed record DemoOturumuYaniti(long Id, decimal BaslangicTutari, DateTimeOffset Baslangic, DateTimeOffset? BitisSiniri,
    DateTimeOffset? Bitis, string? BitisNedeni, decimal? SonucTutari, string Ufuk = "gunici", string Strateji = "gelismis",
    bool BistFiltresi = true, bool GeceTasima = false, string? Moduller = null);

public sealed record PozisyonYaniti(string Sembol, long Adet, decimal OrtalamaMaliyet, decimal SonFiyat, decimal Stop, decimal KarZarar,
    DateTimeOffset GirisZamani, long? UyariId);

public sealed record BekleyenEmirYaniti(string Sembol, string Yon, long Adet, decimal? LimitFiyat, DateTimeOffset Verilis, string Neden);

public sealed record DemoDurumuYaniti(
    DemoOturumuYaniti Oturum,
    bool Calisiyor,
    decimal Tutar,
    decimal Nakit,
    decimal YatirimTutari,
    decimal Zirve,
    decimal GunBasiTutari,
    decimal GunKari,
    decimal? KorumaCizgisi,
    decimal GunlukSinir,
    decimal ToplamSinir,
    bool GunKapandi,
    string? GunKapanisNedeni,
    bool Durduruldu,
    int BugunAlim,
    IReadOnlyList<PozisyonYaniti> Pozisyonlar,
    IReadOnlyList<BekleyenEmirYaniti> Bekleyenler,
    bool YapayVeri,
    bool AlimDurduruldu = false,
    bool Kapatiliyor = false);

public sealed record IslemYaniti(long Id, string Sembol, string Yon, long Adet, decimal Fiyat, decimal Komisyon, DateTimeOffset Zaman, string Neden, long? UyariId);

/// <summary>Sınır olaylarında <c>Tutar</c> tetiklendiği andaki tutar, <c>Sinir</c> aşılan çizgi (sarkma = (Sinir − Tutar) ÷ Sinir).</summary>
public sealed record RiskOlayiYaniti(long Id, DateTimeOffset Zaman, string Tur, string? Sembol, string Aciklama, decimal? Tutar = null, decimal? Sinir = null);

/// <summary>Bir Demo gününün tutar özeti.</summary>
public sealed record GunlukSonucYaniti(DateOnly Gun, decimal GunBasi, decimal Son, decimal EnYuksek, decimal EnDusuk, decimal Zirve);

// ---- Uyarı başarısı raporu (G-19) ----

/// <summary>Grup: genel, dilim, yon, puan, tetik, hisse. İsabet = hedef / (hedef + stop); beklenen değer R cinsinden.</summary>
public sealed record UyariBasariSatiriYaniti(string Grup, string Deger, int Adet, int Hedef, int Stop, int SureDoldu, decimal? Isabet,
    decimal OrtalamaGetiri, decimal BeklenenDegerR);

public sealed record UyariBasariRaporuYaniti(DateTimeOffset Baslangic, int Sonuclanan, int Acik, IReadOnlyList<UyariBasariSatiriYaniti> Satirlar, bool YapayVeri);

// ---- 1. faz başarı kapısı (K-031) ----

/// <summary>Durum: "gecti", "kaldi", "veri-yetersiz".</summary>
public sealed record KapiKriteriYaniti(string Kod, string Ad, string Deger, string Esik, string Durum);

public sealed record BasariKapisiYaniti(string Genel, IReadOnlyList<KapiKriteriYaniti> Kriterler, int DemoGunSayisi, bool YapayVeri);

// ---- Demo performansı (P3-1) ----

public sealed record PerformansYaniti(decimal BaslangicTutari, decimal SonTutar, decimal ToplamGetiri, decimal EnBuyukDusus, int IslemSayisi,
    decimal? KazanmaOrani, decimal? KarFaktoru, decimal OrtalamaKazanc, decimal OrtalamaKayip, decimal ToplamKomisyon, int GunSayisi, GunKarnesiYaniti? Karne = null);

/// <summary>"Günü kârla kapatma" karnesi (T33). Oranlar 0–1; T: günlük getirinin t değeri (3'ün altı şanstan ayırt edilemez).</summary>
public sealed record GunKarnesiYaniti(int KarliGun, int ZararliGun, int IslemsizGun, decimal? KarliOran, decimal? BasabasOrani,
    decimal OrtalamaKarliGun, decimal OrtalamaZararliGun, decimal EnIyiGun, decimal EnKotuGun, int EnUzunZararSerisi, decimal? T);

// ---- Ekrandan geriye dönük test (PRJ-0004 T26). Veri Yahoo'dan gecikmeli; sanal para. Ekranda "geriye dönük test" etiketi zorunlu. ----

/// <summary>Tarihler boşsa verinin izin verdiği en uzun dönem. Alım oranı boşsa 1 ÷ pay sayısı.</summary>
/// <summary>
/// T27: ufuk "gunici" (varsayılan), "haftalik" ya da "aylik"; strateji "gelismis" (varsayılan) ya da "klasik".
/// T28: BIST 100 filtresi (boşsa açık) ve gece taşıma (boşsa kapalı); ikisi yalnız geliştirilmiş stratejide geçerlidir.
/// T33: modüller, örnek <c>rejim;adx=20;goreceli;hacim=2;fren=3;maliyet=0.25;onay=2</c>; boş metin hepsi kapalı.
/// </summary>
public sealed record GeriTestIstegi(IReadOnlyList<string> Paylar, DateOnly? Baslangic, DateOnly? Bitis, decimal Tutar, decimal? AlimOrani = null,
    string? Ufuk = null, string? Strateji = null, bool? BistFiltresi = null, bool? GeceTasima = null, string? Moduller = null);

/// <summary>Durum: "bekliyor", "calisiyor", "tamamlandi", "hata". Tamamlanınca tarihler testin fiilen kapsadığı dönemdir.</summary>
public sealed record GeriTestOzetiYaniti(long Id, string Durum, IReadOnlyList<string> Paylar, DateOnly? Baslangic, DateOnly? Bitis, decimal Tutar,
    decimal AlimOrani, DateTimeOffset Olusturma, DateTimeOffset Guncelleme, string? Hata, string Ufuk = "gunici", string Strateji = "gelismis",
    bool BistFiltresi = true, bool GeceTasima = false, string? Moduller = null);

/// <summary>Gidiş-dönüş işlem: ilk alıştan pozisyon sıfırlanana kadar; fiyatlar adet ağırlıklı ortalama, net = brüt − komisyon.</summary>
public sealed record GidisDonusYaniti(string Sembol, DateTimeOffset Alis, decimal AlisFiyati, DateTimeOffset Satis, decimal SatisFiyati, long Adet,
    decimal Brut, decimal Komisyon, decimal Net, string CikisNedeni, int SatisSayisi, long? UyariId);

/// <summary>Tamamlanmış testin sonucu. Mumlar pay başına ayrı uçtan alınır.</summary>
public sealed record GeriTestYaniti(
    GeriTestOzetiYaniti Ozet,
    string VeriKaynagi,
    DateOnly Baslangic,
    DateOnly Bitis,
    int IslemGunu,
    int UyariSayisi,
    PerformansYaniti Performans,
    IReadOnlyList<GidisDonusYaniti> Islemler,
    IReadOnlyList<IslemYaniti> Gerceklesmeler,
    IReadOnlyList<RiskOlayiYaniti> Olaylar,
    string? StratejiOzeti = null,
    decimal? AlTutGetirisi = null,
    decimal? EndeksGetirisi = null);
