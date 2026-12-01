# Kurtarma Rehberi (PRJ-0004 T18)

Bu rehber BitsOtoTrade verisinin nasıl yedeklendiğini, hangi kayıpla (RPO) ve ne kadar sürede (RTO) geri dönüldüğünü ve
senaryo başına adımları anlatır. Komutlar Windows PowerShell içindir; `-PgBin` PostgreSQL'in `bin` klasörüdür. Parolalar
pgpass dosyasındadır (`%APPDATA%\postgresql\pgpass.conf`); betiklere, bu dosyaya ya da repoya yazılmaz.

## Hedefler

| Ölçüt | Hedef | Nasıl sağlanır | Ölçülen |
|---|---|---|---|
| RPO (en çok veri kaybı) | **5 dakika** | WAL arşivi (`archive_timeout` 300 sn) + haftalık temel yedek | Tatbikatta hedef andan önceki bütün kayıtlar geri geldi, sonrakiler gelmedi |
| RPO (WAL arşivi kapalıysa) | 24 saat | Gece `pg_dump` | — |
| RTO (geri dönüş süresi) | **1 saat** (kurulu makinede) | `kurtarma-tatbikati.ps1` ile prova edilmiş adımlar | Küçük veriyle 2–3 sn; gerçek veri boyutunda aylık tatbikatla ölçülecek |

Veri seçimi: kullanıcılar, hesaplar, Demo durumu, işlemler, risk olayları ve uyarılar geri dönüşü olmayan veridir. Mumlar veri
sağlayıcısından yeniden alınabilir (gerçek veri bağlanınca, PRJ-0005); yine de yedeğe dahildir.

## Neler yedeklenir

1. **Veritabanı**
   - Gece mantıksal yedek: `yedekle.ps1` (03:15, `pg_dump -Fc`, doğrulanır, son 14 yedek).
   - Zamana dönüş (önerilen): `wal-arsivi-ac.ps1` bir kez + `temel-yedek-al.ps1` haftalık (pazar 04:00; doğrulanır, son 2 temel
     yedek, onlardan eski WAL dosyaları silinir).
   - Görevler: `pwsh -File ops\yedek\gorev-kaydet.ps1 -Klasor D:\BitsOtoTrade\yedek -TemelKlasor D:\BitsOtoTrade\temel -Arsiv D:\BitsOtoTrade\wal -PgBin "C:\Program Files\PostgreSQL\17\bin"`
2. **Data Protection anahtarları** (`Guvenlik:AnahtarKlasoru`, varsayılan `%LOCALAPPDATA%\BitsOtoTrade\anahtarlar`): kullanıcıların
   2FA anahtarları bu anahtarlarla şifrelidir. Klasörün kopyası yedek diskinde tutulmalıdır. Windows'ta anahtarlar DPAPI ile **o
   Windows kullanıcısına** bağlıdır: aynı makine ve kullanıcıda geri yüklenir; başka makinede çözülemez (aşağıda "Makine kaybı").
3. **Ayarlar ve sırlar**: user-secrets (bağlantı dizeleri, VAPID, SMTP) ya da Docker'da `ops/docker/.env`. Bunlar yedek klasörüne
   değil, parola kasanıza kaydedilir. Tatil listesi repodadır (`appsettings.json`).

Yedekler aynı diskte kalmaz: en az bir kopya başka bir diskte ya da şifreli bulut klasöründe (3-2-1: 3 kopya, 2 ortam, 1 dışarıda).

## WAL arşivini açma (bir kez)

```powershell
pwsh -File ops\yedek\wal-arsivi-ac.ps1 -Arsiv D:\BitsOtoTrade\wal -PgBin "C:\Program Files\PostgreSQL\17\bin"
Restart-Service postgresql-x64-17          # archive_mode yalnız yeniden başlatmayla açılır
pwsh -File ops\yedek\temel-yedek-al.ps1 -Klasor D:\BitsOtoTrade\temel -Arsiv D:\BitsOtoTrade\wal -PgBin "C:\Program Files\PostgreSQL\17\bin"
```

Arşiv klasörü dolarsa PostgreSQL WAL dosyalarını silemez ve disk dolabilir: arşiv diskini haftalık temel yedek temizliği sınırlar;
yine de boş alanı izleyin (5 dakikada bir 16 MB'a kadar dosya).

## Aylık kurtarma tatbikatı

Canlı sunucuya ve arşive yazmaz; ayrı bir geçici sunucuyu 5499 portunda açar, kurtarır, doğrular (satır sayıları, RLS, hedef andan
sonra kayıt olmaması) ve siler. Çıktıdaki süre RTO ölçümüdür; sonucu ve tarihi not edin.

```powershell
pwsh -File ops\yedek\kurtarma-tatbikati.ps1 -TemelYedek D:\BitsOtoTrade\temel\temel-<tarih> -Arsiv D:\BitsOtoTrade\wal `
     -Hedef "2026-12-01 14:30:00+03" -PgBin "C:\Program Files\PostgreSQL\17\bin"
```

Beklenen son satır: `Kurtarma tatbikatı başarılı; RLS politikaları yerinde.` Gece `pg_dump` yedeği için ayrıca:
`pwsh -File ops\yedek\geri-yukleme-dene.ps1 -Yedek <dosya>.dump -PgBin ...`

## Senaryolar

Her senaryoda önce **Worker'ı ve API'yi durdurun** (yeni yazma olmasın), sonra kurtarın, sonra başlatın. Worker açılışta veritabanı
ve şema denetimi yapar; sorun varsa başlamaz (KURULUM.md 7. adım).

### 1. Yanlışlıkla silinen ya da bozulan veri (makine sağlam)

1. Olayın zamanını belirleyin (loglar: `loglar\bitsoto-*.log`, risk olayları).
2. Tatbikat betiğiyle olaydan hemen önceki ana kurtarmayı deneyin ve sayıları kontrol edin.
3. Kalıcı geri dönüş: PostgreSQL hizmetini durdurun, veri klasörünü yeniden adlandırın (silmeyin), temel yedeği veri klasörüne
   kopyalayın, `postgresql.auto.conf`'a `restore_command` ve `recovery_target_time` ekleyip `recovery.signal` oluşturun (tatbikat
   betiğinin yazdığı ayarların aynısı; `port` ve `archive_mode` satırları hariç), hizmeti başlatın. Kurtarma bitince Worker ve API'yi
   başlatın. Bu adım geri alınamaz olduğundan kullanıcı onayıyla yapılır.

### 2. Disk arızası ya da makine kaybı

1. Yeni makinede PostgreSQL'i kurun; `roller.sql` ile rolleri oluşturun (KURULUM.md 3. adım), parolaları kasadan girin.
2. Veritabanını geri yükleyin: temel yedek + WAL (senaryo 1, 3. adım) ya da son gece yedeği
   (`pg_restore -U postgres -d bitsoto <dosya>.dump`).
3. Data Protection anahtar klasörünü aynı yola kopyalayın. **Başka makinede DPAPI anahtarları çözemez**: bu durumda kullanıcılar
   2FA ile giriş yapamaz. Şu an 2FA'yı yeniden kurma aracı yoktur (açık iş: ayrı onaylı görev). Öneri: anahtarları DPAPI yerine
   parola kasasında saklanan bir sertifikayla korumak (`ProtectKeysWithCertificate`) makineden bağımsız geri dönüşü sağlar
   (karar sizin).
4. Ayarları (user-secrets) kasadan geri girin, `.\KURULUM.md` 7. adımdaki kabul kontrollerini yapın.

### 3. Hatalı migration

Migration'dan önce temel yedek alın (`temel-yedek-al.ps1`). Sorun olursa senaryo 1 ile migration öncesi ana dönün. `dotnet ef
database update <önceki>` ile geri alma yıkıcı olabilir (sütun/tablo silinir); yalnız onayla.

### 4. Docker kurulumu

Veritabanı `bitsoto_vt-veri` birimindedir. Gece yedeği: `docker compose -f ops/docker/compose.yaml --env-file ops/docker/.env exec -T
veritabani pg_dump -U postgres -Fc bitsoto > bitsoto-<tarih>.dump`. Geri yükleme: boş birimle `up`, sonra `exec -T veritabani
pg_restore -U postgres -d bitsoto --clean < dosya.dump`. Data Protection anahtarları `bitsoto_api-anahtarlar` birimindedir
(Linux'ta şifresiz; birimi yedekleyin ve erişimi sınırlayın). WAL arşivi Docker kurulumunda açık değildir (RPO 24 saat).

## Sonuç kaydı

| Tarih | Tatbikat | Hedef an | Süre | Sonuç |
|---|---|---|---|---|
| 2026-12-01 | PITR (geçici küme, Linux, PostgreSQL 16) | yedek sonrası 5. ve 6. kayıt arası | 2,1 sn | Başarılı: 5/8 uyarı geri geldi, hedef sonrası kayıt yok, RLS yerinde |
| 2026-12-01 | Arşivin sonuna kadar | — | 2,7 sn | Başarılı: 8/8 uyarı |
