# BitsOtoTrade

Borsa İstanbul hisselerinde 5 dakika, 1 saat ve 1 gün dilimlerinde teknik analiz yapıp al/sat uyarısı veren,
grafik gösteren ve otomatik işlem kurallarını sanal parayla deneyen (Demo) uygulama. Yatırım tavsiyesi değildir.

- Analiz ve kararlar: BistBot Analiz Dokümanı (claude.ai) ve `ai-tools/strategy/bitsoto-platform/`
- Mimari ve proje kuralları: `ai-tools/rules/architecture-rules.md`
- İş planı: `ai-tools/projects/PRJ-0003-faz1-analiz-uyari-demo/README.md`

Sıfırdan kurulum ve kabul kontrolü: [KURULUM.md](KURULUM.md).

## Ekranlar

Görüntüler çalışan uygulamadan, **yapay veriyle** alındı (`ops/ekran`); sonuçlar strateji başarısını göstermez.

| Geriye dönük test | Demo başlatma |
|---|---|
| ![Geriye dönük test](docs/ekranlar/geri-test.png) | ![Demo başlatma](docs/ekranlar/demo-baslat.png) |

Diğerleri: [Demo](docs/ekranlar/demo.png) · [Pano](docs/ekranlar/pano.png) · [Hisse](docs/ekranlar/hisse.png) · [Telefonda gün karnesi](docs/ekranlar/telefon-karne.png)

## Derleme ve test (Windows PowerShell)

```powershell
cd "<repo klasörü>"
dotnet build BitsOtoTrade.slnx
dotnet test BitsOtoTrade.slnx
```

Gereken: .NET 10 SDK ve PostgreSQL 17.

## Veritabanı kurulumu (bir kez)

Şifreleri kendiniz belirleyin; repoya ve dosyalara yazmayın.

```powershell
cd "<repo klasörü>"
psql -U postgres -f src\BitsOtoTrade.Infrastructure\Veri\Kurulum\roller.sql
psql -U postgres -c "\password bitsoto_sahip"      # parolayı sorar
psql -U postgres -c "\password bitsoto_uygulama"
dotnet tool restore
$env:BITSOTO_DB = "Host=localhost;Database=bitsoto;Username=bitsoto_sahip;Password=<sahip şifresi>"
dotnet ef database update -p src\BitsOtoTrade.Infrastructure
```

Entegrasyon testleri yalnız adında `test` geçen ayrı veritabanında çalışır (canlı `bitsoto` reddedilir; tanımlı değilse bu
testler "Skipped" olarak raporlanır). Kurulum: `pwsh ops\ci\test-veritabani-kur.ps1` (ayrıntı KURULUM.md 4. adım), sonra:

```powershell
$env:BITSOTO_TEST_DB = "Host=localhost;Database=bitsoto_test;Username=bitsoto_uygulama;Password=<uygulama şifresi>"
$env:BITSOTO_TEST_DB_SAHIP = "Host=localhost;Database=bitsoto_test;Username=bitsoto_sahip;Password=<sahip şifresi>"
dotnet test BitsOtoTrade.slnx
```

## Servisleri çalıştırma (geliştirme)

Bağlantı dizesi ve kurulum anahtarı user-secrets'ta tutulur (repoda yok):

```powershell
dotnet user-secrets --project src\BitsOtoTrade.Worker set "ConnectionStrings:BitsOto" "Host=localhost;Database=bitsoto;Username=bitsoto_uygulama;Password=<uygulama şifresi>"
dotnet user-secrets --project src\BitsOtoTrade.Api set "ConnectionStrings:BitsOto" "Host=localhost;Database=bitsoto;Username=bitsoto_uygulama;Password=<uygulama şifresi>"
dotnet user-secrets --project src\BitsOtoTrade.Api set "Kurulum:Anahtar" "<yalnız ilk kullanıcıyı açmak için rastgele bir anahtar>"
dotnet run --project src\BitsOtoTrade.Worker
dotnet run --project src\BitsOtoTrade.Api
```

İlk kullanıcı: `POST /api/v1/kurulum/kullanici` (başlık `X-Kurulum-Anahtari`) bir kez çağrılır; dönen `otpauth://` adresi
doğrulayıcı uygulamasına (Google Authenticator vb.) eklenir ve ilk kodla `POST /api/v1/kurulum/totp-onay` yapılır.
Sonra kurulum anahtarını user-secrets'tan silin. API belgesi: `/openapi/v1.json`.

## Docker ile çalıştırma (alternatif)

Tek makinede PostgreSQL, migration, API, Worker ve panel (`ops/docker/`). Docker Desktop yeterli; .NET SDK gerekmez.

```powershell
Copy-Item ops\docker\.env.ornek ops\docker\.env     # parolaları ve ilk kurulum anahtarını doldurun (.env repoya girmez)
$env:KAYNAK_SURUMU = git rev-parse --short HEAD       # sürümde commit görünsün (isteğe bağlı)
docker compose -f ops\docker\compose.yaml --env-file ops\docker\.env up -d --build
```

- Panel: `http://localhost:8080` (yalnız bu bilgisayardan; başka cihaz için HTTPS sunan bir ters vekil gerekir, çünkü çerez
  Development dışında yalnız HTTPS ile gider). Sağlık: `http://localhost:8080/api/v1/saglik/hazir`.
- İlk kullanıcı: `KURULUM_ANAHTARI` doluyken `POST /api/v1/kurulum/kullanici` (README "Servisleri çalıştırma"); sonra anahtarı
  boşaltıp `docker compose ... up -d` ile yeniden başlatın.
- Veritabanı dışarı açılmaz; veri `bitsoto_vt-veri` biriminde. Yedek: `docker compose ... exec veritabani pg_dump -U postgres bitsoto`.
- Kapatma: `docker compose ... down` (veri kalır); `down -v` veriyi de siler.
- TLS denetleyen kurumsal ağda derleme: `docker build --secret id=ek_ca,src=kurum-ca.crt ...` (Dockerfile'daki not).

## Ekranlar ve hesap ayarları

- **Pano:** izleme listesi (son fiyat, günlük değişim, son uyarı), son uyarılar (kullanıcının uyarı filtresiyle).
- **Hisse:** grafik, göstergeler, formasyon katmanı aç/kapa; açık/koyu/sistem tema üst menüden.
- **Demo:** özet, performans paneli, sermaye eğrisi, CSV indirme, durdurma seçenekleri.
- **Uyarı başarısı:** isabet ve beklenen değer, başarı kapısı (K-031).
- **Ayarlar:** uyarı filtresi (en düşük puan, yalnız güçlü, dilim; değişiklik geçmişi); risk ve analiz parametreleri salt okunur.
- **Profil:** bildirim kanalları, iki adımlı doğrulamayı açma/kapama (K-035; üretimde zorunlu), tüm cihazlardan çıkış.
- **Geliştirmede giriş:** 2FA herkes için zorunlu değil; test kullanıcısı `test@bitsoto.local` / `ornekparola2026`
  (`src\BitsOtoTrade.Api\appsettings.Development.json`). Üretimde bu ayarlar reddedilir.
- **Sağlık:** `GET /api/v1/saglik/canli`, `GET /api/v1/saglik/hazir` (veritabanı, şema, saat); sürüm `0.4.0+<commit>`.

## Bildirimler (isteğe bağlı)

Uyarılar her zaman ekranda görünür. Tarayıcı bildirimi ve e-posta profil sayfasından açılır; önce sunucu tarafını ayarlayın:

```powershell
dotnet run --project src\BitsOtoTrade.Worker -- vapid-uret      # çıkan iki komutu çalıştırın (tarayıcı bildirimi anahtarı)
dotnet user-secrets --project src\BitsOtoTrade.Worker set "Smtp:Sunucu" "smtp.ornek.com"
dotnet user-secrets --project src\BitsOtoTrade.Worker set "Smtp:Kullanici" "<kullanıcı>"
dotnet user-secrets --project src\BitsOtoTrade.Worker set "Smtp:Parola" "<parola>"
dotnet user-secrets --project src\BitsOtoTrade.Worker set "Smtp:Gonderen" "bitsoto@ornek.com"
```

Tarayıcı bildirimi HTTPS ister (yerelde `localhost` istisnadır). SMS, sağlayıcı seçilince eklenecek.

## Demo (sanal para)
Demo hesapta, izleme listesine alım oranıyla eklenen paylarda otomatik işlem kuralları (R-01–R-15) sanal parayla çalışır.
Gerçek hesapta otomatik işlem 2. fazdadır ve ayrıca onay ister. Demo'da elde ya da emirde olan pay, pozisyon kapanmadan
izleme listesinden çıkarılamaz (çıkarılırsa analiz akışı o payı bırakır; stop ve gün sonu kapatma çalışmaz). Şu an veri yapaydır; ekranda "Demo · sanal para" ve "yapay veri" etiketleri görünür.

- Başlat: `POST /api/v1/hesaplar/{hesap}/demo` gövde `{"tutar": 100000}`. Son kullanıcıda 7 gün sonra durur; sistem sahibinde süre sınırı yok.
- Durum: `GET .../demo` (tutar, nakit, pozisyonlar, bekleyen emirler, gün başı, koruma çizgisi, günlük ve toplam sınır).
- Para ekle/çek (R-15): `POST .../demo/para` `{"tutar": -20000}`.
- Durdurma seçenekleri (K-033): yeni alımı durdur ve pozisyonları koru `POST .../demo/alim-durdur` (geri açma `.../alim-ac`),
  hepsini sat ve durdur `POST .../demo/hepsini-sat`, denemeyi son fiyattan bitir `POST .../demo/durdur`.
- Toplam sınırdan (R-04) sonra bilinçli yeniden başlatma: `POST .../demo/yeniden-baslat`.
- Geçmiş: `GET .../demo/oturumlar`, `.../demo/islemler`, `.../demo/olaylar` (her alım kararı ve ret gerekçesi).
- Performans: `GET .../demo/performans` (getiri, en büyük düşüş, kazanma oranı, kâr faktörü, komisyon), `.../demo/gunluk`
  (sermaye eğrisi); dışa aktarma `.../demo/disa-aktar/islemler.csv` ve `olaylar.csv` (Excel'de Türkçe açılır).
- Açık risk tavanı (K-032): açık pozisyonlar ve bekleyen alımların toplam riski yatırım tutarının %3'ünü aşamaz.

Emirler bir sonraki 5 dakikalık mumda dolar (kayma %0,1, komisyon onbinde 5, fiyat adımına yuvarlanır); sürekli işlem dışında (devre kesici, durdurma) emir dolmaz.

## Uyarı başarısı (G-19)
Arka plan servisi başlangıçta ve her gün sonunda açık uyarıları kayıtlı mumlarla sonuçlandırır: fiyat önce ilk hedefe (2R) mi stopa (−1R) mı ulaştı;
ulaşmadıysa süre dolunca (5 dk: gün sonu, 1 saat: 40 mum, günlük: 20 mum) son kapanıştan. Aynı mumda ikisine de değilirse stop sayılır.
Rapor: panelde "Uyarı başarısı" (`GET /api/v1/rapor/uyari-basarisi?gun=30`); hisse, dilim, tetik, puan aralığı ve yön bazında isabet, ortalama getiri, beklenen değer.
Yapay veriyle üretilen sonuçlar strateji başarısını göstermez.

## Geriye dönük test (G-18)
Canlıdakiyle aynı analiz ve işlem motoruyla geçmiş veride gün gün oynatma; veritabanı kullanmaz, sonuç klasöre yazılır
(`rapor.md`: dönem başına performans, başarı kapısı K-031, uyarı başarısı, kayıp sınırı olayları; `islemler.csv`).

```powershell
dotnet run --project src\BitsOtoTrade.Worker -- geri-test --paylar THYAO,GARAN --baslangic 2026-09-01 --bitis 2026-11-27 `
    --ayrim 2026-11-01 --tutar 100000 --csv gecmis.csv --cikti geri-test-sonuc
```

- `--ayrim`: bu tarihten önceki dönem örneklem içi (ayar), sonrası örneklem dışı (doğrulama); iki dönem ayrı raporlanır.
- `--csv`: CSV içe aktarma biçimi (bkz. `CsvIceAktarici`); ısınma için başlangıçtan önce en az 250 işlem günü günlük ve ~33 işlem günü
  5 dakikalık mum içermeli. CSV'de pazar ve tedbir bilgisi olmadığı için Yıldız Pazar ve tedbirsiz varsayılır (raporda yazar).
- `--csv` verilmezse yapay veri kullanılır: yalnız yazılım denemesidir, strateji başarısını göstermez.

## Bakım ve yedek
- **Log:** Worker ve API, yapılandırılmış logu (JSON satır) günlük dosyaya yazar: `loglar/bitsoto-<servis>-yyyyMMdd.log`, 90 gün saklanır
  (`Gunluk:Klasor`, `Gunluk:SaklamaGun`).
- **Mum saklama:** Worker her gece 02:30'da (`Bakim:Saat`) 24 aydan (`Bakim:BesDakikalikSaklamaAy`) eski 5 dakikalık mumları siler.
  Saatlik ve günlük mumlar, uyarılar, işlemler ve risk olayları silinmez. 24 ay kullanıcı kararıdır (K-030).
- **Gece yedeği:** Tablolar FORCE RLS altında olduğu için yedek uygulama kullanıcısıyla değil, PostgreSQL yöneticisiyle (`postgres`)
  Windows Görev Zamanlayıcı'dan alınır. Uygulamaya RLS'yi aşan yetki verilmez.
  1. Parolayı pgpass dosyasına yazın (repoya değil): `%APPDATA%\postgresql\pgpass.conf` içine `localhost:5432:*:postgres:<parola>`.
  2. Yönetici PowerShell'de bir kez: `pwsh -File ops\yedek\gorev-kaydet.ps1 -Klasor "C:\BitsOtoTrade\yedek" -PgBin "C:\Program Files\PostgreSQL\17\bin"`
     (her gece 03:15, `pg_dump -Fc`, yedek doğrulanır, en yeni 14 yedek kalır, `yedek.log`).
  3. Geri yüklemeyi deneyin (canlı veritabanına yazmaz; ayrı deneme veritabanı açar, sayar, siler):
     `pwsh -File ops\yedek\geri-yukleme-dene.ps1 -Yedek "C:\BitsOtoTrade\yedek\<dosya>.dump" -PgBin "C:\Program Files\PostgreSQL\17\bin"`
  Başka bir sunucuya geri yüklerken önce `src/BitsOtoTrade.Infrastructure/Veri/Kurulum/roller.sql` ile roller kurulur.
- **Zamana dönüş ve kurtarma:** WAL arşivi + haftalık temel yedekle en çok 5 dakikalık veri kaybı; adımlar, RPO/RTO hedefleri,
  aylık kurtarma tatbikatı ve senaryolar `ops/yedek/KURTARMA.md` içindedir. Data Protection anahtar klasörünü de yedekleyin
  (2FA anahtarları onunla şifrelidir).

## Projeler

| Proje | Görev |
|---|---|
| `src/BitsOtoTrade.Domain` | İş kuralları |
| `src/BitsOtoTrade.Analysis` | Göstergeler, formasyonlar, uyarı puanı |
| `src/BitsOtoTrade.Application` | Analiz döngüsü, işlem motoru, portlar |
| `src/BitsOtoTrade.Infrastructure` | PostgreSQL, RLS, sır kasası |
| `src/BitsOtoTrade.Adapters.*` | Simülasyon, bildirim, aracı kurum |
| `src/BitsOtoTrade.Contracts` | API sözleşmeleri |
| `src/BitsOtoTrade.Api` | REST `/api/v1` ve SignalR; web ve mobilin tek kapısı |
| `src/BitsOtoTrade.Worker` | Arka plan servisi |
| `src/BitsOtoTrade.Ui`, `src/BitsOtoTrade.Web` | Ortak bileşenler ve web istemcisi |
| `tests/` | Birim ve entegrasyon testleri |
