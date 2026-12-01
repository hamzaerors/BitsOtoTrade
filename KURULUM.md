# Yerel Kurulum Rehberi (Windows)

Bu rehber BitsOtoTrade'i kendi bilgisayarınızda sıfırdan kurar, testleri çalıştırır ve paneli açar. Ayrıntılı açıklamalar
`README.md` içindedir. Şu an piyasa verisi **yapaydır** (aracı kurum seçilince gerçek veri bağlanacak, Q-001); ekranda
"yapay veri" etiketi görünür. Demo sanal parayla çalışır, gerçek emir göndermez.

Parolaları ve anahtarları yalnız komut sorduğunda ya da user-secrets'a yazın; bu dosyaya, repoya ve sohbete yazmayın.

## 1. Gerekenler

- .NET 10 SDK (`dotnet --version` 10.0.x)
- PostgreSQL 17 (kurulumda `postgres` yönetici parolasını siz belirlersiniz)
- PowerShell 7 (`pwsh`), yedek betikleri için
- Git

## 2. Kodu alın

```powershell
$KOK = "C:\Özel Projeler\OtoTrade"      # kendi klasörünüz
git clone -b gelistirme https://github.com/hamzaerors/BitsOtoTrade.git $KOK
cd $KOK
dotnet build BitsOtoTrade.slnx
```

## 3. Veritabanı (bir kez)

```powershell
psql -U postgres -f src\BitsOtoTrade.Infrastructure\Veri\Kurulum\roller.sql
psql -U postgres -c "\password bitsoto_sahip"
psql -U postgres -c "\password bitsoto_uygulama"
dotnet tool restore
$env:BITSOTO_DB = "Host=localhost;Database=bitsoto;Username=bitsoto_sahip;Password=<sahip parolası>"
dotnet ef database update -p src\BitsOtoTrade.Infrastructure
```

## 4. Testler (ayrı test veritabanı)

Entegrasyon testleri test kullanıcıları ve yapay mumlar yazar; bu yüzden yalnız adında `test` geçen ayrı bir veritabanında
çalışır (`bitsoto_test`). Canlı `bitsoto` veritabanı verilirse testler başlamadan hata verir. Test veritabanını bir kez (ve
şema değiştikçe yeniden) kurun:

```powershell
$env:PGUSER = "postgres"                       # psql yönetici parolasını sorar ya da PGPASSWORD ile verin
$env:BITSOTO_SAHIP_PAROLA = "<sahip parolası>"   # yalnız bu oturum için; dosyaya yazmayın
pwsh ops\ci\test-veritabani-kur.ps1             # bitsoto_test'i sıfırdan kurar ve migration'ları uygular
Remove-Item Env:BITSOTO_SAHIP_PAROLA

$env:BITSOTO_TEST_DB = "Host=localhost;Database=bitsoto_test;Username=bitsoto_uygulama;Password=<uygulama parolası>"
$env:BITSOTO_TEST_DB_SAHIP = "Host=localhost;Database=bitsoto_test;Username=bitsoto_sahip;Password=<sahip parolası>"
dotnet test BitsOtoTrade.slnx
```

Beklenen (PRJ-0004 T15 commit'i): **birim 360, entegrasyon 98 geçti, 0 atlandı**. Ortam değişkenleri yoksa veritabanı
testleri "Skipped" görünür; atlanan test geçmiş sayılmaz. Daha önce testleri canlı `bitsoto` veritabanında çalıştırdıysanız
oradaki test kullanıcılarını temizlemek için veritabanını silip 3. adımı yeniden yapabilirsiniz.

Aynı kontroller GitHub'da her gönderimde çalışır (`.github/workflows/ci.yml`): kırmızı çizgi taraması, ai-tools ve bilgi tabanı
denetimi, uyarısız Release derlemesi, zafiyetli paket taraması, sıfırdan test veritabanı, testler (atlanan yasak) ve kapsam özeti.

## 5. Ayarlar (user-secrets, repoda değil)

```powershell
$UYG = "Host=localhost;Database=bitsoto;Username=bitsoto_uygulama;Password=<uygulama parolası>"
dotnet user-secrets --project src\BitsOtoTrade.Worker set "ConnectionStrings:BitsOto" $UYG
dotnet user-secrets --project src\BitsOtoTrade.Api set "ConnectionStrings:BitsOto" $UYG
dotnet user-secrets --project src\BitsOtoTrade.Api set "Kurulum:Anahtar" "<rastgele, yalnız ilk kullanıcı için>"
```

Tatil ve yarım günler (arife) `src\BitsOtoTrade.Worker\appsettings.json` ve `src\BitsOtoTrade.Api\appsettings.json` içindeki
`Seans:Tatiller` ve `Seans:YarimGunler` listelerine Borsa İstanbul duyurusundan girilir (GAP-003). Boşsa her hafta içi tam gün sayılır.

## 6. Çalıştırma (üç pencere)

```powershell
dotnet run --project src\BitsOtoTrade.Worker                 # analiz, Demo, bildirim, bakım
dotnet run --project src\BitsOtoTrade.Api --launch-profile http   # http://localhost:5080
dotnet run --project src\BitsOtoTrade.Web --launch-profile http   # panel: http://localhost:5090
```

**Geliştirmede hızlı giriş (K-035):** iki adımlı doğrulama geliştirme ortamında herkes için zorunlu değil ve API açılırken bir test
kullanıcısı oluşturur: e-posta `test@bitsoto.local`, parola `ornekparola2026` (`src\BitsOtoTrade.Api\appsettings.Development.json`).
Panelde bu bilgilerle kodsuz giriş yapılır. Her kullanıcı Profil → "İki adımlı doğrulama" bölümünden 2FA'yı açıp kapatabilir; açan
kullanıcıdan girişte kod istenir. Üretimde (Development dışı) 2FA zorunludur, kapatılamaz ve test kullanıcısı ayarı reddedilir.

İlk kullanıcı (bir kez): API'ye `POST /api/v1/kurulum/kullanici` (başlık `X-Kurulum-Anahtari`) gönderin; dönen `otpauth://`
adresini doğrulayıcı uygulamasına ekleyin ve ilk kodla `POST /api/v1/kurulum/totp-onay` yapın (README, "Servisleri çalıştırma").
Aynı 2FA kodu iki kez kabul edilmez: onaydan sonra giriş için doğrulayıcının bir sonraki kodunu bekleyin.
Sonra `Kurulum:Anahtar`ı user-secrets'tan silin: `dotnet user-secrets --project src\BitsOtoTrade.Api remove "Kurulum:Anahtar"`.

## 7. Kabul kontrolü (sizin yapacaklarınız)

| # | Adım | Beklenen |
|---|---|---|
| 1 | Panelde giriş (e-posta, parola, doğrulayıcı kodu) | Pano açılır; "yapay veri" bandı görünür |
| 2 | Demo hesabı açın, izleme listesine 3–5 pay ve alım oranı ekleyin | Liste görünür; oranlar toplamı %100'ü aşamaz |
| 3 | Bir payın sayfası | Grafik, EMA/RSI/MACD, formasyon işaretleri, TradingView atfı |
| 4 | Üst menüde Demo → "Başlat" | Özet kartları; seans saatinde mumlar geldikçe olaylar ve işlemler |
| 5 | Üst menüde Uyarı başarısı | Gün sonundan sonra sonuçlanan uyarılar |
| 6 | Telefonda panel (aynı ağdan, PWA olarak eklenebilir) | Yatay taşma yok |
| 7 | Yedek: README "Bakım ve yedek" adımları, sonra `geri-yukleme-dene.ps1` | "Geri yükleme başarılı; RLS politikaları yerinde." |
| 8 | Worker'ı seans içinde durdurup başlatın | Aynı uyarı ikinci kez gelmez; Demo gün başı ve koruma çizgisi değişmez |
| 9 | Tarayıcıda `http://localhost:5080/api/v1/saglik/hazir` | `"durum":"hazir"`; veritabanı, şema ve saat kontrolleri `iyi`; sürüm `0.4.0+<commit>` |
| 10 | user-secrets'ta bağlantıyı geçici olarak `bitsoto_sahip` kullanıcısına çevirip Worker'ı başlatın | "Ayarlar hatalı, Worker başlatılmadı" ve nedeni; ayarı geri alın |

Servisler hatalı ayarla açılmaz; ekrandaki "Ayarlar hatalı" listesi neyin düzeltileceğini söyler. Worker veritabanına ulaşamazsa ya
da uygulanmamış migration varsa başlamaz (önce 3. adımdaki `dotnet ef database update`). Sorun olursa `loglar\bitsoto-worker-yyyyMMdd.log` ve `loglar\bitsoto-api-yyyyMMdd.log` (JSON satır, 90 gün) dosyalarına bakın.
