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

Beklenen (T28 sonrası, `gelistirme`): **birim 439, entegrasyon 111 geçti, 0 atlandı**. Ortam değişkenleri yoksa veritabanı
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
`Seans:Tatiller` ve `Seans:YarimGunler` listelerine Borsa İstanbul duyurusundan girilir (GAP-003). 2026 ve 2027 girilidir. Yıl eksikse
her hafta içi tam gün sayılır ve Worker başlarken logda hata yazar. İki dosyadaki liste aynı olmalıdır.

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

## 6a. Yahoo verisiyle çalıştırma (ücretsiz, ~15 dk gecikmeli; PRJ-0004 T25)

Aracı kurum verisi gelene kadar gerçek fiyatlarla test için Yahoo Finance kullanılabilir. Veri **gecikmelidir** (BIST için ~15 dk),
resmi bir API değildir ve yalnız test, geriye dönük test ve Demo içindir. Panoda "Gecikmeli veri" bandı görünür.

**Geriye dönük test (veritabanı gerekmez):**

```powershell
# Gerçek veriyle doğrudan test: indirir, ısınmadan sonraki ilk günden son kapanmış güne kadar test eder.
dotnet run --project src\BitsOtoTrade.Worker -- geri-test --yahoo --paylar THYAO,GARAN,ASELS,BIMAS,KCHOL --cikti "$PWD\geri-test-yahoo"
# Veriyi dosyaya indirip aynı dosyayla tekrar tekrar test etmek için:
dotnet run --project src\BitsOtoTrade.Worker -- veri-indir --paylar THYAO,GARAN,ASELS,BIMAS,KCHOL --cikti "$PWD\yahoo.csv"
dotnet run --project src\BitsOtoTrade.Worker -- geri-test --csv "$PWD\yahoo.csv" --baslangic 2026-11-26 --bitis 2026-12-07 --paylar THYAO,GARAN
```

Yollar tam verilmeli (`$PWD\...`): `dotnet run` programı proje klasöründe çalıştırır. Yahoo 5 dakikalık veriyi yalnız **son 60 gün**
için verir; göstergelerin ısınması ~33 işlem günü yediği için Yahoo ile test dönemi şimdilik son ~8 işlem günüdür. Worker Yahoo ile
çalıştıkça 5 dakikalık mumlar veritabanında birikir.

**Demo bu veriyle piyasayı ~15 dakika geriden izler** (T30): kararlar ve dolumlar verinin kendi saatine göredir. Gerçek emirde kullanılamaz.

**Seçimli modüller** (T31, hepsi kapalı gelir). Geriye dönük testte tek tek açıp modülsüz sonuçla karşılaştırın:
`--rejim 1` (BIST 100 sert düşüşteyse alım yok), `--adx 20` (saatlik trend yukarı ve yeterince güçlü), `--goreceli 1` (pay 20 günde
BIST 100'den iyi), `--hacim 2` (hacim aynı saatin olağan düzeyinin 2 katı). Birden çok modül açıkken `--onay hepsi` (varsayılan)
hepsinin onayını, `--onay 2` en az ikisininkini ister; rejim oy vermez, sert düşüşte her zaman durdurur. `--fren 3` gün içinde üst üste 3 zararda yeni
alımı keser, `--maliyet 0,25` maliyeti riskinin dörtte birini aşan işlemi reddeder (T33; ikisi de veto). Sonucu iki ayrı hisse grubunda da iyileştiren modülü Demo'da
yeni deneme formundan açın (T33). Seçimi olmayan eski oturumlar için Worker `appsettings.json` içindeki `Moduller` bölümünde ilgili değeri `true` yapıp (oylama için `Koordinasyon`: `Oylama`, `EnAzOnay`) Worker'ı yeniden başlatın. Geriye dönük test ekranında da aynı seçim vardır.

**Modülleri topluca karşılaştırma** (T33): önce veri indirilir, sonra on varyant iki ayrı 16'lı hisse grubunda denenir. Her deneme
`denemeler.csv` dosyasına eklenir; bu dosyayı silmeyin, çok deneme yapınca şansla iyi görünen sonucu ayırt etmeye yarar.

```powershell
dotnet run --project src\BitsOtoTrade.Worker -- veri-indir --cikti yahoo.csv --paylar GARAN,THYAO,ASELS,ENERY,SKBNK,EDATA,AKBNK,BIMAS,KCHOL,EREGL,TUPRS,SISE,YKBNK,SAHOL,PGSUS,FROTO,TCELL,TOASO,ARCLK,PETKM,KOZAL,HEKTS,SASA,ISCTR,VAKBN,HALKB,TAVHL,MGROS,ULKER,DOHOL,ENKAI,OYAKC,XU100
dotnet run --project src\BitsOtoTrade.Worker -- karsilastir --csv yahoo.csv --baslangic <ilk gün> --bitis <son gün>
```

İlk gün, indirilen 5 dakikalık verinin başından en az 33 işlem günü sonra olmalı (göstergeler ısınsın). Rapor `karsilastirma.md`:
aday olmak için iki grupta da kâr, modülsüz tabandan iyi sonuç ve günlük getiride t ≥ 3 gerekir.

**Canlı (gecikmeli) çalıştırma: ayrı veritabanı gerekir.** Yapay ve gerçek mumlar karışmasın diye Worker, yapay veri bulunan
veritabanında Yahoo ile **başlamaz** (kırmızı çizgi 7). Mevcut `bitsoto` veritabanınız yapay veri içerir; Yahoo için ikinci bir
veritabanı açın (bir kez):

```powershell
psql -U postgres -c "CREATE DATABASE bitsoto_yahoo OWNER bitsoto_sahip ENCODING 'UTF8'"
psql -U postgres -c "GRANT CONNECT ON DATABASE bitsoto_yahoo TO bitsoto_uygulama"
psql -U postgres -d bitsoto_yahoo -c "ALTER SCHEMA public OWNER TO bitsoto_sahip; REVOKE CREATE ON SCHEMA public FROM PUBLIC; ALTER DEFAULT PRIVILEGES FOR ROLE bitsoto_sahip IN SCHEMA public GRANT USAGE, SELECT ON SEQUENCES TO bitsoto_uygulama;"
$env:BITSOTO_DB = "Host=localhost;Database=bitsoto_yahoo;Username=bitsoto_sahip;Password=<sahip parolası>"
dotnet ef database update -p src\BitsOtoTrade.Infrastructure
```

Sonra API ve Worker'ın bağlantı dizesinde (user-secrets, 5. bölüm) `Database=bitsoto` yerine `Database=bitsoto_yahoo` yazın ve
Worker'ın kaynağını değiştirin:

```powershell
dotnet user-secrets --project src\BitsOtoTrade.Worker set "Veri:Kaynak" "yahoo"
```

Geri dönmek için `Veri:Kaynak`ı silin (`remove "Veri:Kaynak"`) ve bağlantı dizesini `bitsoto`ya çevirin. API etiketi kendi ayarından
değil Worker'ın veritabanına yazdığı kaynaktan okur. Otomatik alım yalnız `Veri:Yahoo:Pazarlar` listesindeki paylarda yapılır
(Worker `appsettings.json`: BIST 30'dan 16 pay, Yıldız Pazar). Yahoo pazar ve tedbir bilgisi vermez; listede olmayan payda uyarı
üretilir ama Demo alım yapmaz. Tedbirli payı listeye eklemeyin.


## 6b. Ekrandan geriye dönük test (PRJ-0004 T26)

Menüde **İşlem → Geriye dönük test**: payları (varsayılan seçili hesabın izleme listesi), isteğe bağlı tarihleri, sanal tutarı ve alım
oranını girip **Testi çalıştır**. İstek veritabanına yazılır; Worker testi alıp Yahoo'dan veriyi indirir, canlıdakiyle aynı motor ve
kurallarla çalıştırır ve sonucu kaydeder (birkaç saniye; 3 pay ~10 sn). Ekran sonucu kendiliğinden açar:

- özet (net K/Z, getiri, işlem, kazanma oranı, kâr faktörü, komisyon),
- pay sekmeli 5 dakikalık grafik: alışlar yeşil ▲ `AL #n fiyat`, satışlar kırmızı ▼ `SAT #n fiyat` (kısmi satış ve açık kalan pozisyon ayrıca yazılır),
- işlem hareketleri tablosu: satıra tıklayınca grafik o işleme yakınlaşır, alış ve satış fiyatı kesikli çizgiyle gösterilir,
- risk olayları ve alım retleri (neden işlem açılmadığı).

Notlar: Worker'ın Yahoo'ya erişebilmesi gerekir (canlı veri kaynağı `yapay` olsa bile test verisi Yahoo'dandır). Tarih boşsa mümkün
olan en uzun dönem test edilir (Yahoo 5 dk verisi son 60 işlem günü, ilk ~33 işlem günü ısınma; test ≈ 27 işlem günü). Kullanıcı başına aynı anda bir test çalışır; en
yeni 20 test saklanır. Testler kullanıcıya özeldir (RLS). Kapatmak için Worker ayarı `GeriTest:Acik=false`.

## 6c. Analiz ufku ve strateji (PRJ-0004 T27)

Demo başlatırken ve ekrandan geri testte iki seçim yapılır (Demo'da oturum boyunca değişmez):

- **Analiz ufku:** *Gün içi* (5 dk sinyal; 1 saat ve günlük trend SAT değilse alım), *Haftalık* (ek olarak kapanmış haftalık mumlarda
  trend yukarı olmalı) ya da *Aylık* (kapanmış aylık mumlarda trend yukarı). Pozisyonlar her ufukta gün içinde kapanır.
- **Strateji:** *Geliştirilmiş* (varsayılan: SAT uyarısı tek başına çıkış yaptırmaz, 2R'de yarım satış, 3 ATR iz süren stop, VWAP üstü
  alım, günlük %0,5 hedefte yeni alım durur ve kâr yarısına düşerse gün kapanır) ya da *Klasik* (T27 öncesi).

Risk kuralları (R-01–R-15) her seçimde aynıdır. Gerekçe ve ölçümler: `ai-tools/projects/PRJ-0004-profesyonellesme/T27-kar-marji-analizi.md`.
Komut satırında aynı seçenekler: `geri-test ... --strateji varsayilan|klasik --ufuk gunici|haftalik|aylik` ve ayrıntı için
`--ters her|guclu|kapali --hedef 2 --iz 3 --gunhedef 0,005 --vwap 1 --puan 60 --sonalim 16:00` (`yok` kapatır).
Göç: `dotnet ef database update -p src\BitsOtoTrade.Infrastructure` (StratejiSecimi).

**T28 eklemeleri (K-037).** Geliştirilmiş stratejide iki onay kutusu: *BIST 100 filtresi* (varsayılan açık: endeks bugün önceki
kapanışının altındaysa yeni alım yok; endeks verisi okunamazsa alım yok) ve *Gece taşı* (varsayılan kapalı: pozisyonlar gün sonunda
satılmaz, en çok 10 işlem günü taşınır; 3R'de yarım satış, 6 ATR iz süren stop; açılış boşluğunda stop açılıştan dolar). Maliyet
(R-08): binde 1 komisyon + %5 BSMV + yüz binde 2,5 borsa payı, alışta 1 fiyat adımı kayma; Ayarlar ekranında görünür. Komut satırı:
`--endeks kapali|degisim|momentum|gunluk|ikisi --gece 1 --tasima hepsi|kar --tasimagun 10`. Geri test BIST 100 verisini (XU100)
paylarla birlikte Yahoo'dan indirir. Göç: `dotnet ef database update -p src\BitsOtoTrade.Infrastructure` (BistFiltresiGeceTasima).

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
