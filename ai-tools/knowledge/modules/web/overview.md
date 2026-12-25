---
module: web
source_paths:
  - src/BitsOtoTrade.Ui/**
  - src/BitsOtoTrade.Web/**
  - src/BitsOtoTrade.Contracts/**
owner: frontend-specialist
last_verified_commit: 7b35f07
last_verified_at: 2026-12-07
staleness_policy: update-when-source-path-changes
---

# Ekranlar (web)

Ekranlar Blazor WebAssembly ile yazıldı ve telefona kurulabilir web uygulaması (PWA) olarak çalışır (`src/BitsOtoTrade.Web`).
Sayfa ve bileşenler ortak `src/BitsOtoTrade.Ui` kütüphanesindedir; ileride mobil uygulama (MAUI Blazor Hybrid) aynı bileşenleri
kullanır (K-025, K-026). Ekranlar veriyi yalnız API'den alır (`src/BitsOtoTrade.Contracts/ApiIstemcisi.cs`); veritabanına ya da
motora doğrudan erişmez. Bileşen kütüphanesi MudBlazor, grafik TradingView Lightweight Charts (atıf zorunlu, `Bilesenler/Atif.razor`).
Ekran metinleri Türkçe; sayılar Türkçe biçimde, saatler İstanbul saatiyle (`Servisler/Bicim.cs`).

## Ekran haritası

```mermaid
flowchart LR
    G[Giriş /giris] -->|e-posta + parola + 2FA| P[Pano /]
    P -->|pay adı| H[Hisse /hisse/SEMBOL]
    P -->|menü| D[Demo /demo]
    P -->|menü| GT[Geriye dönük test /geri-test]
    P -->|menü| R[Uyarı başarısı /rapor]
    P -->|menü| B[Bildirim ayarları /profil]
    P -->|menü| A[Ayarlar /ayarlar]
    D -->|pay adı, tetikleyen uyarı| H
```

## Görsel dil · `Servisler/BitsTema.cs`, `wwwroot/bitsoto.css`

- Tema: sade palet (birincil #1F5AE0; artış yeşil #089981, düşüş kırmızı #E1353F; açık/koyu zemin #F4F5F7/#0E1014), Inter yazı,
  13 px taban, 6 px köşe, gölge yok; kenarlıklı üst çubuk ve sol menü. CSS `index.html` içinde `_content/BitsOtoTrade.Ui/bitsoto.css` ile yüklenir.
- Ortak bileşenler (`Bilesenler/`): `Panel` (başlık, açıklama, sağda eylemler, isteğe bağlı dolgusuz gövde), `Etiket` (notr, bilgi, basari,
  hata, uyari, al, sat), `Gosterge` (anahtar rakam: ad, değer, alt satır, renk, `Test` ile data-test).
- Sınıflar: `veri-tablo` (sıkı tablo, sağa yaslı sayılar `sag`, uzun metin `kisalt`), `tablo-kaydir`, `bo-gostergeler` (rakam şeridi),
  `bo-sekmeler` (segment seçici: rapor grupları, grafik dilimi), `bo-serit` (bilgi/uyari/hata bandı), `bo-olay` (Demo risk olayları akışı),
  `bo-ayar-satiri`, `bo-form-satir`. Sayılar `tabular-nums` ile hizalanır.

## Üst menü (her ekranda) · `AnaYerlesim.razor`

- Üst çubukta marka, hesap seçimi, tema, kullanıcı adı ve çıkış; sol menü Piyasa (Pano, Uyarı başarısı), İşlem (Demo, Geriye dönük test), Hesap (Ayarlar, Profil ve bildirimler) bölümlerinde; telefonda menü düğmesiyle açılır.
- Sol üstte BitsOtoTrade yazısı panoya döner. Çıkışta bu tarayıcının bildirim aboneliği sunucudan silinir (paylaşılan cihazda başkasının uyarısı gelmez).
- Tema düğmesi (`Servisler/TemaDurumu.cs`): sistem → açık → koyu; seçim tarayıcıda saklanır (`bitsoto.tema`), sistem modunda
  cihazın ayarı canlı izlenir; depolama kapalıysa sistem varsayılır. Grafik de temaya uyar.
- Oturum yoksa her adres giriş ekranını gösterir.

## 1. Giriş · `Sayfalar/Giris.razor` (G-17)

- E-posta, parola ve doğrulayıcı uygulamasındaki 6 haneli kod; üretimde iki adımlı doğrulama zorunlu.
- Hatalı girişte tek mesaj: hangi bilginin yanlış olduğu söylenmez.
- Aynı 2FA kodu ikinci kez kabul edilmez; dakikada 5 giriş denemesi sınırı (API tarafında).
- 2FA herkes için zorunlu değilse (yalnız geliştirme, K-035; `GET /oturum/secenekler`) ekranda uyarı görünür ve kod alanı isteğe
  bağlıdır: 2FA'yı açmamış kullanıcı yalnız parolayla, açmış kullanıcı kodla girer. Geliştirme test kullanıcısı: `test@bitsoto.local`.

## 2. Pano · `Sayfalar/Pano.razor` (G-06, G-07, N-04)

- **Servis bandı** (`Bilesenler/ServisBandi.razor`): sürekli işlemde beklenen son mumdan (seans başı ya da son mum kapanışı) bu yana 10 dakikadan fazla geçtiyse "analiz gecikmede" uyarısı; sistem alarmıyla aynı kural (`AnalizGecikmesi`; Yahoo kaynağında 15 dk düşülür, T30).
- **Yapay veri bandı**: veri kaynağı yapaysa her zaman görünür (kırmızı çizgi 7).
- **Gecikmeli veri bandı** (`gecikmeli-bandi`, başlıkta "GECİKMELİ VERİ · ~15 DK"): kaynak Yahoo Finance ise (T25, K-036). Kaynak `/api/v1/ortam`dan gelir; API bunu Worker'ın veritabanına yazdığı kayıttan okur (`VeriKaynagiBilgisi`), kendi ayarından değil.
- **Demo hesabı açma**: hesap yoksa ad ve sanal tutarla (en az 1.000 ₺) Demo hesabı açılır. Gerçek hesap ekrandan açılamaz (2. faz).
- **İzleme listesi**: pay kodu ve isteğe bağlı alım oranı (%) ile ekleme; listeden çıkarma; pay adına tıklayınca hisse sayfası.
  Her satırda son fiyat, önceki işlem gününe göre değişim (yeşil/kırmızı, işaretli) ve son uyarı (yön oku, puan, saat;
  `GET .../izleme`, hesap `Application/Analiz/FiyatOzeti.cs`).
  "Demo · sanal para" etiketi.
- **Son uyarılar** (`Bilesenler/UyariListesi.razor`): izlenen payların uyarıları: AL/SAT, pay, dilim, saat, puan ve güç, giriş,
  stop, ilk hedef, gerekçe; gecikmiş uyarı etiketli. Yeni uyarı anlık gelir (SignalR, `Servisler/CanliUyariServisi.cs`); ilk bağlantı kurulamazsa 10 sn arayla yeniden denenir; yenile düğmesi.

## 3. Hisse · `Sayfalar/Hisse.razor` (G-05, G-08)

- 5 dk / 1 saat / günlük dilim seçimi.
- **Özet satırı**: trend, son fiyat, EMA 50/100/200, RSI ve bölgesi, MACD'nin sinyale göre konumu, hacmin ortalamaya oranı.
- **Grafik** (`wwwroot/grafik.js`): mumlar, hacim, EMA 50/100/200, RSI ve MACD panelleri; formasyon işaretleri (gün içi dilimde
  son 10 gün, günlükte 365 gün, Türkçe adlarla); AL/SAT uyarı işaretleri puanlarıyla; yakınlaştırma ve kaydırma. İşaretler
  `Servisler/GrafikIsaretleri.cs` ile hazırlanır: aynı mum ve taraftaki etiketler "Boğa bayrağı · AL 72" gibi birleşir.
  "Formasyonlar" anahtarı formasyon katmanını kapatır; uyarılar kalır.
- Altında o payın seçili dilimdeki uyarı listesi. Veri yoksa açıklayıcı mesaj.

## 4. Demo · `Sayfalar/Demo.razor`, `Bilesenler/DemoOzeti.razor` (G-09–G-12, R-01–R-15, N-08)

- "Demo · sanal para" ve "yapay veri" etiketleri.
- **Yeni deneme**: sanal tutar (1.000 ₺ – 100 milyon ₺), analiz ufku (Gün içi / Haftalık / Aylık) ve strateji (Geliştirilmiş / Klasik;
  `Bilesenler/StratejiSecici.razor`, açıklama `Servisler/StratejiAdlari.cs`, PRJ-0004 T27), "BIST 100 filtresi" (varsayılan açık) ve
  "Gece taşı" (varsayılan kapalı) onay kutuları (T28; klasikte kapalı), modüller (`Bilesenler/ModulSecici.razor`, T33: rejim, trend gücü, göreceli güç, olağandışı hacim,
  zarar freni, maliyet; en az N onay) ve Başlat. Çalışan denemede seçim etiketle gösterilir. Son kullanıcıda 7 gün; sistem sahibinde sınırsız. Çalışan deneme
  varken form görünmez.
- **Özet kartları**: tutar ve başlangıç; gün kârı ve gün başı; koruma çizgisi (%3 kârda kurulur); günlük sınır (%5); toplam sınır
  (%15) ve zirve; nakit ve bugünkü alım sayısı.
- **Durum**: Çalışıyor / Gün kapandı (neden) / Bot durdu (toplam kayıp sınırı) / Bitti (neden); bitiş tarihi.
- **İşlemler**: para ekle ve çek (R-15, kâr/zarar sayılmaz); Durdur üç seçenek sunar (K-033): "yeni alımı durdur, pozisyonları koru"
  (sonra "Alımı yeniden aç"), "hepsini sat ve durdur" (pozisyonlar satılınca deneme biter), "denemeyi şimdi bitir (son fiyattan)";
  toplam kayıp sınırından sonra bilinçli yeniden başlatma (zirve sıfırlanır, alım ertesi işlem günü açılır, K-034).
- **Performans** (`Bilesenler/SermayeEgrisi.razor`, `GET .../demo/performans`): sermaye eğrisi (ilk gün başı + her gün kapanışı,
  SVG, dış kütüphane yok), toplam getiri, en büyük düşüş, kapanan işlem ve kazanma oranı, kâr faktörü, ortalama kazanç/kayıp,
  komisyon, işlem günü. "İşlemler (CSV)" ve "Olaylar (CSV)" düğmeleri dosyayı indirir (`wwwroot/indir.js`; ';' ayırıcı, Türkçe
  ondalık, UTF-8 BOM; Excel'de doğrudan açılır).
- **Günü kârla kapatma karnesi** (`Bilesenler/GunKarnesiPaneli.razor`, T33): kârlı gün oranı ve başabaş için gereken oran, kârlı/zararlı gün
  sayısı ve ortalaması, en iyi ve en kötü gün, zarar serisi, günlük getirinin t değeri.
- **Açık pozisyonlar**: pay, adet, maliyet, son fiyat, stop, kâr/zarar; altında bekleyen emirler (yön, adet, limit/piyasa, neden).
- **Hisse bazında işlemler** (`Servisler/IslemOzeti.cs`): her pay için alış/satış adedi ve komisyon dahil gerçekleşen kâr/zarar
  (ortalama maliyet yöntemi); açılınca her işlemin saati, fiyatı, komisyonu, nedeni ve tetikleyen uyarı bağlantısı.
- **Risk olayları**: gün başı, alım emri, ret (gerekçesiyle), satış emri, stop, başaşa, koruma, sınır, kısmi kâr, gün sonu,
  para hareketi, Demo başladı/bitti; renkle ayrılmış (kırmızı sınır/stop, turuncu ret/iptal, yeşil koruma/kâr). Retler anahtarla gizlenir.
- **Önceki denemeler**: tarih aralığı, başlangıç → sonuç, getiri, bitiş nedeni.
- Ekran 15 saniyede bir tazelenir.

## 4a. Geriye dönük test · `Sayfalar/GeriTest.razor`, `Servisler/IslemIsaretleri.cs`, `wwwroot/islem-grafigi.js` (G-18, PRJ-0004 T26)

- "Geriye dönük test · sanal para" ve "gecikmeli veri · Yahoo Finance" etiketleri (veri her zaman Yahoo'dan).
- **Yeni test**: paylar (varsayılan seçili hesabın izleme listesi), başlangıç/bitiş (boşsa mümkün en uzun dönem), sanal tutar, alım oranı
  (boşsa 1 ÷ pay), analiz ufku ve strateji (T27), BIST 100 filtresi ve gece taşıma (T28) ve modüller (T33); listede gösterilir. Dönem: Yahoo'nun
  son 60 işlem gününden ısınma (~33 gün) sonrası. `POST /api/v1/geri-testler`; bekleyen test varken düğme kapalı (sunucu 409).
- **Testler**: kullanıcının son 20 testi, durum (sırada, çalışıyor, tamamlandı, hata ve nedeni), silme. Bekleyen test varken liste 3 sn'de
  bir tazelenir; başlatılan test bitince sonucu kendiliğinden açılır.
- **Sonuç**: özet (net K/Z, getiri ve düşüş, işlem ve kazanan/kaybeden, kazanma oranı, kâr faktörü, komisyon); pay sekmeli 5 dakikalık
  grafik (`GET .../{id}/mumlar/{sembol}`), alışlar yeşil ▲ `AL #n fiyat` mumun altında, satışlar kırmızı ▼ `SAT #n fiyat` üstünde; numara
  tablo sırasıyla aynı, kısmi satış "(kısmi)", test sonunda açık kalan "(açık)". Zaman ekseni İstanbul saati (+3 sa kaydırma).
- **Karne ve kıyas** (T33): aynı gün karnesi; altında payları eşit ağırlıkla al-tut ve BIST 100 getirisi. Yapay veriyle çalışan testte uyarı bandı.
- **İşlem hareketleri**: gidiş-dönüş (ilk alıştan pozisyon sıfırlanana kadar) satırları: pay, alış/satış zamanı ve ortalama fiyatı, adet,
  süre, çıkış nedeni, brüt, komisyon, net; toplam satırı. Satıra tıklamak gerekirse sekmeyi değiştirir, grafiği o işleme yakınlaştırır
  (alıştan 3 sa önce – satıştan 2 sa sonra) ve alış/satış fiyatını kesikli çizgiyle gösterir; "Tüm dönem" geri döner.
- **Risk olayları ve alım retleri**: seçili payın olayları (neden işlem açılmadığı dahil).

## 5. Uyarı başarısı · `Sayfalar/Rapor.razor` (G-19, K-031)

- **1. faz başarı kapısı** (`Application/Rapor/BasariKapisi.cs`): dört ölçüt ve genel karar (geçti / kaldı / veri yetersiz):
  en az 200 sonuçlanmış 5 dk uyarı; maliyet sonrası beklenen değer > +0,10 R ve %95 alt sınır > 0 (maliyet uyarının riskine göre R'ye
  çevrilir); seçili Demo hesabın son 20 işlem günündeki en büyük düşüş < %8; kayıp sınırı ihlali 0 (%0,5 sarkma sayılmaz).

- Dönem: son 7 / 30 / 90 gün. Sonuçlanmış ve açık uyarı sayısı.
- Gruplar: hisse, zaman dilimi, tetik, puan aralığı (60–69, 70–79, 80–89, 90–100), yön.
- Sütunlar: uyarı, hedef, stop, süre doldu, isabet (hedef ÷ (hedef + stop)), ortalama getiri, beklenen değer (R); en üstte "Tümü".
- Ölçüm yöntemi ekranda yazılı; yapay veride "sonuçlar strateji başarısını göstermez" etiketi.

## 6. Bildirim ayarları · `Sayfalar/Profil.razor` (G-07)

- Uyarılar her zaman ekranda; ek kanallar isteğe bağlı ve varsayılan kapalı.
- Tarayıcı bildirimi: açınca tarayıcı izin ister, abonelik kaydedilir; sunucuda bildirim anahtarı yoksa pasif.
- E-posta aç/kapat. SMS sağlayıcı seçilene kadar pasif (Q-012).
- Demo hesabın alım-satım olayları yalnız ekranda gösterilir (G-11).
- **İki adımlı doğrulama** (K-035): durum (Açık/Kapalı). Kapalıysa parola ile "Etkinleştir" → doğrulayıcıya girilecek anahtar
  (ve telefonda doğrudan ekleme bağlantısı) → ilk kodla "Onayla". Açıksa parola + güncel kodla "Kapat"; 2FA zorunluysa (üretim)
  kapatma görünmez ve API reddeder.
- **Oturumlar**: üst menüdeki çıkış yalnız bu cihazı kapatır; "Tüm cihazlardan çıkış" bütün oturumları iptal eder ve giriş ekranına
  döner (PRJ-0004 T14).

## 7. Ayarlar · `Sayfalar/Ayarlar.razor` (P2-5, PRJ-0004 T11)

- **Uyarı filtresi** (kullanıcı başına, `GET/PUT /profil/uyari-filtresi`): en düşük puan (0–100), yalnız güçlü, zaman dilimleri
  (en az biri). Panodaki liste (veritabanında süzülür), canlı gelen uyarı ve bildirim kuyruğu aynı kuralla süzülür; hisse sayfası
  süzgeçsiz tüm uyarıları gösterir. Uyarı üretimini, Demo kararlarını ve risk kurallarını değiştirmez. Her değişiklik geçmişe yazılır
  ve ekranda "eski → yeni" olarak görünür. Panoda etkin filtre "filtre: ≥ 75 puan · yalnız güçlü" bağlantısıyla gösterilir.
- **Risk kuralları** ve **analiz parametreleri** (`GET /ayarlar/parametreler`): kural kodu, açıklama, değer; "salt okunur" etiketli,
  ekranda giriş alanı yok. Değişiklik kullanıcı onayı ve testle yapılır (kırmızı çizgi 2).

## Telefon

Bütün ekranlar telefon genişliğinde (iPhone 13) yatay taşmadan çalışır; tablolar kendi içinde kayar. Ana ekrana eklenebilir (PWA).
