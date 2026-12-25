---
source_paths:
  - ai-tools/rules/architecture-rules.md
  - ai-tools/rules/database-rules.md
  - ai-tools/rules/security-rules.md
  - src/BitsOtoTrade.Infrastructure/Veri/**
  - src/BitsOtoTrade.Application/Veri/**
  - src/BitsOtoTrade.Application/Islem/**
  - src/BitsOtoTrade.Domain/Islem/**
owner: architect
last_verified_commit: b249e1a
last_verified_at: 2026-12-26
staleness_policy: update-when-source-path-changes
---

# Mimari Genel Bakış

**Durum: hedef tasarım (onaylı, K-025, K-026).** Ürün kodu henüz yok; bu sayfa [BistBot Analiz Dokümanı](https://claude.ai/artifact/MABUA4WNUSUbJs8f1SCvTt)
"Önerilen mimari" bölümünü ve `rules/architecture-rules.md` kararlarını açıklar. Bağlayıcı proje adları `rules/architecture-rules.md` tablosundadır (K-026). Kod yazıldıkça `source_paths` gerçek `src/` yollarıyla güncellenir ve bu satır kaldırılır.

## Ana fikir

Çekirdek kurallar (göstergeler, formasyonlar, uyarı üretimi, risk, seans) hiçbir dış sisteme bağlı olmadan yazılır ve testlenir.
Piyasa verisi, aracı kurum, bildirim kanalları, veritabanı ve saat değiştirilebilir adaptörlerdir (N-02). Arka plan servisi
(analiz + Demo/otomatik işlem) ile web paneli ayrı programlardır; veritabanı üzerinden konuşur. Panel kapalıyken analiz sürer.

## Bileşenler

| Bileşen | Proje (taslak) | Ne yapar | Neden ayrı |
|---|---|---|---|
| Domain | `BitsOtoTrade.Domain` | Kullanıcı, hesap, izleme listesi, mum, uyarı, işlem günü, risk kuralları, emir, seans takvimi | Dış bağımlılığı yok; en çok test burada |
| Analiz | `BitsOtoTrade.Analysis` | Göstergeler (EMA, RSI, MACD, hacim, ATR), 11 formasyon dedektörü, uyarı puanlama, genel durum özeti | Strateji değişse de risk çekirdeği değişmez |
| Uygulama | `BitsOtoTrade.Application` | Analiz döngüsü, uyarı yaşam döngüsü (geçerlilik, bekleme), işlem motoru (Demo ve 2. faz), portlar, `ISaat` | Adaptörler bu arayüzleri uygular |
| Altyapı | `BitsOtoTrade.Infrastructure` | EF Core + PostgreSQL depoları, kullanıcı/hesap kapsamı (RLS), kimlik kasası | Veritabanı ayrıntısı çekirdeğe sızmaz |
| Simülasyon adaptörü | `BitsOtoTrade.Adapters.Simulation` | Sanal aracı kurum (Demo) ve testler için yapay veri | Gerçekle aynı arayüz; motor ayırt etmez |
| Veri/kurum adaptörü | `BitsOtoTrade.Adapters.<Kurum>` | Gerçek piyasa verisi; 2. fazda emir | Kurum seçilince (Q-001) |
| Bildirim adaptörleri | `BitsOtoTrade.Adapters.Notifications` | Tarayıcı bildirimi, e-posta, SMS; ortak `IBildirimKanali` | Yeni kanal mevcut kodu değiştirmeden eklenir |
| Arka plan servisi | `BitsOtoTrade.Worker` | Mum kapanışlarında analiz, uyarı, Demo/otomatik işlem; panelden gelen komutlar | Sürekli çalışır; panelden bağımsız |
| API | `BitsOtoTrade.Api` + `Contracts` | Sürümlü REST (/api/v1) ve SignalR hub; giriş ve iki adımlı doğrulama | Web ve mobil istemcilerin tek kapısı (K-025) |
| Web istemcisi | `BitsOtoTrade.Web` (Blazor WebAssembly PWA) + ortak `Ui` bileşenleri | İzleme listesi, uyarılar, grafikler, Demo, bildirim ayarları, uyarı filtresi ve salt okunur parametreler; telefona PWA olarak kurulabilir | Verileri yalnız API'den alır (tarayıcı çereziyle) |
| Mobil (ileride) | `BitsOtoTrade.Mobile` (.NET MAUI Blazor Hybrid) | Aynı `Ui` bileşenleri ve aynı API | 1. fazda yok |

Referans izinleri ve yasaklar: `rules/architecture-rules.md`.

## Bir mumun yolculuğu

1. Veri adaptörü mum paketini verir (5 dk; saatlik ve günlük mumlar bunlardan ya da kaynaktan); servis mum kapanınca işler.
   Akış son işlenen mumdan sonrasını ister (`IPiyasaVerisi.CanliMumlarAsync(…, sonra)`, `AnalizDongusu.AkisBaslangici`): akış yeniden
   kurulurken ya da servis kapalıyken kaçan mumlar önce gelir; tekrarlar toplayıcıda ayıklanır. Kapanışından 5 dakikadan geç işlenen mum
   gecikmiş sayılır: analiz edilir ama işlem kararı vermez, Demo o mumla dolum, stop ya da alım yapmaz (N-03).
   Gecikmeli kaynakta (`IPiyasaVerisi.VeriGecikmesi`; Yahoo 15 dk) sınıra kaynağın gecikmesi eklenir: Demo piyasayı bu kadar geriden izler;
   uyarı anlık sayılır ve bildirilir, mesajda verinin gecikmeli olduğu yazar (K-039, T33). Gün, son mumlar gelsin diye aynı gecikme kadar geç kapatılır (T30).
   Kaynak sıra durumunu vermiyorsa (`PayDurumu.SiraTahmini`) devre kesici mumlardan tahmin edilir; durmada alım yok, emir dolmaz.
2. Göstergeler güncellenir, formasyonlar taranır; her tespit grafik noktalarıyla kaydedilir.
3. Uyarı kuralı her hisse ve dilim için puan üretir; eşiği geçen, bekleme süresine takılmayan uyarı kaydedilir.
4. Uyarı panele (ekran) düşer; gerçek hesap uyarısı kullanıcının açtığı kanallara da gönderilir. Demo uyarıları yalnız ekranda.
5. Otomatik işlem (Demo ve 2. faz), her hesap için sabit sırayla: toplam sınır → günlük sınır → kâr koruma → stoplar → sat uyarıları → gün sonu → yeni alımlar.
6. Yeni alım yalnız 5 dakikalık AL uyarısıyla ve risk kapısından geçerse; emir önce kaydedilir, sonra gönderilir.
   Seçimli modüller (T31, `Domain/Islem/ModulAyarlari.cs`; Worker `Moduller` ayarı, hepsi kapalı gelir) alıma ek koşul getirir: BIST 100
   rejimi (`PiyasaRejimiTespiti`), saatlik trend gücü (ADX), BIST 100'e göre 20 günlük güç ve aynı saate göre olağandışı hacim
   (`ModulOlculeri`). Görüşleri koordinasyon merkezi birleştirir (T32, `Domain/Islem/KoordinasyonMerkezi.cs`): "Hepsi" (varsayılan) ya da
   "Oylama" (en az N onay); rejim oy vermez, veto eder. Merkez yalnız reddedebilir ve her görüşü alım kaydına yazar. Alım başlatmaz, stop ve risk kuralını değiştirmez; verisi yoksa alım yaptırmaz. Klasik profile uygulanmaz.
   T33 iki veto modülü ekler: zarar freni (gün içinde üst üste N zararda yeni alım yok) ve maliyet filtresi (gidiş-dönüş maliyet ÷ işlem
   riski sınırı). Modüller Demo başlatılırken ve geri testte ekrandan seçilir (`ModulKodu` metni oturumla saklanır); seçimi olmayan eski
   oturumda Worker `Moduller` ayarı geçerlidir. Sanal aracı kurum mum boyunca tabanda kilitli payda satış, tavanda kilitli payda alım doldurmaz.
7. Her karar gerekçesiyle yazılır; panel birkaç saniye içinde gösterir (N-08, N-10).

## Durum ve kalıcılık

Tüm durum PostgreSQL'dedir (şema: `src/BitsOtoTrade.Infrastructure/Veri`, mumlar ay bazında bölümlü): kullanıcılar, hesaplar, izleme listeleri, ayarlar, mumlar, formasyon eşleşmeleri, uyarılar ve
bildirim kayıtları, Demo oturumları, işlem günleri, emirler ve gerçekleşmeler, risk olayları, şifreli kimlikler; servis durumu ve izlenen paylar (tetikleyiciyle). Kullanıcıya ve
hesaba ait her tabloda RLS vardır (`rules/database-rules.md`). Servis yeniden başlarsa günü kayıtlardan kurar; kapanmış mumlarla işlem yapmaz.

## Demo ve işlem motoru (T14, T15)

- `Domain/Islem/IslemMotoru`: R-01–R-15 ve piyasa filtreleri, sabit sırayla, her kapanan 5 dakikalık mumda. Saf kod; dış bağımlılığı yok.
  Her AL uyarısı ya alım emrine ya da gerekçeli redde (`risk_olaylari`) döner. Motor emir göndermez, emir ister.
- `Application/Islem/DemoServisi`: çalışan her Demo oturumu için süre kontrolü → `IEmirDoldurucu` ile bekleyen emirlerin doldurulması →
  motor → tek veritabanı işleminde kayıt. Demo'da `IEmirDoldurucu` = `Adapters.Simulation/Islem/SanalAraciKurum` (sonraki mumda dolum,
  alışta 1 fiyat adımı kayma, komisyon + BSMV + borsa payı (R-08, K-037), fiyat adımı, sürekli işlem dışında dolum yok). 2. fazda yerine aracı kurum adaptörü gelir (kullanıcı onayıyla).
- Kalıcılık: `demo_oturumlari`, `islem_durumlari` (jsonb anlık görüntü: nakit, pozisyonlar, bekleyen emirler, gün başı, zirve, koruma,
  kilitler; R-09), `islemler`, `risk_olaylari`, `para_hareketleri`; hepsi hesap kapsamında ENABLE + FORCE RLS. Güncelleme `SELECT … FOR UPDATE`
  satır kilidiyle yapılır; API (para hareketi, yeniden başlatma) ile arka plan servisi aynı hesabı aynı anda bozamaz.
- `aktif_demolar`: tetikleyiciyle güncellenen ortak tablo; yalnız hesap kimliği, oturum kimliği ve süre sınırı. Arka plan servisi hangi
  hesapları işleyeceğini buradan öğrenir, sonra her hesabı kendi kapsamıyla açar (RLS aşılmaz).
- Paket önbelleği: aynı başlangıçlı mumlar için çalışan oturumlar ve alım oranları bir kez okunur; izlemediği ve elde tutmadığı
  paydaki mumda hesap açılmaz (50 hisse, en uzun paket 0,7 sn; N-10).
- Hata yalıtımı: bir hesabın mumu işlenemezse yalnız o hesap o mumda işlem yapmaz; diğer hesaplar işlenir. Önbellek yalnız
  başarılı kayıttan sonra güncellenir.
- Elde ya da emirde olan pay izleme listesinden çıkarılamaz (409): analiz akışı yalnız izlenen payları alır; çıkarılırsa stop,
  emir iptali ve gün sonu kapatma o payda çalışmaz.
- Stop, alım limit fiyatından en çok %3 uzakta olacak biçimde sıkıştırılır (R-10, `RiskAyarlari.StopEnCok`).
- Açık risk tavanı (K-032): açık pozisyonların adet × (maliyet − stop) ve bekleyen alımların adet × (limit − stop) toplamı yatırım
  tutarının %3'ünü aşamaz (`IslemMotoru.AcikRisk`, `RiskAyarlari.AcikRiskTavani`); sığmayan alım küçülür ya da gerekçeyle reddedilir.
- Durdurma (K-033): "yeni alımı durdur, pozisyonları koru" (`HesapDurumu.AlimDurduruldu`; stop, sat uyarısı ve gün sonu çalışır) ya da
  "hepsini sat ve durdur" (`Kapatiliyor`; her mumda kalan pozisyon satılır, bitince Demo servisi denemeyi bitirir); "denemeyi bitir" son
  fiyattan dondurur. R-04 sonrası bilinçli yeniden başlatma alımı ertesi işlem günü açar (K-034).
- Süre: son kullanıcıda 7 takvim günü, sistem sahibinde sınırsız (`kullanicilar.sistem_sahibi`, kurulumda verilir).

## Geriye dönük test (PRJ-0004 T08, G-18)

`Adapters.Simulation/GeriTest/GeriTestMotoru` canlıdakiyle aynı `AnalizDongusu`, `DemoServisi`, `IslemMotoru`, `SanalAraciKurum` ve
`UyariSonucServisi`'ni bellekteki depolarla çalıştırır: veritabanına ve ortak uyarı tablosuna geçmiş tarihli kayıt yazılmaz. Sıra durumu
testin saatine göre verilir. Sonuç dönem başına (ayrım tarihiyle örneklem içi/dışı) performans (`Application/Rapor/Performans`),
başarı kapısı (`Application/Rapor/BasariKapisi`, K-031) ve uyarı başarısıdır. Komut: Worker `geri-test`. Aynı mumlar CSV'den okununca
yapay veriyle birebir aynı işlemleri ürettiği testle doğrulandı.

**Ekrandan geri test (PRJ-0004 T26).** API geri test motoruna ve dış veri kaynağına bağlanamaz (mimari tablo), bu yüzden iş kuyruğu
deseni kullanılır: `POST /api/v1/geri-testler` isteği `geri_testler` tablosuna yazar (kullanıcı kapsamı, RLS); tetikleyici kimliği
`bekleyen_geri_testler` keşif tablosuna koyar; Worker `GeriTestArkaPlanServisi` 5 sn'de bir okur, veriyi Yahoo'dan indirir (pay başına
15 dk önbellek), `GeriTestRaporlayici` ile aynı motoru çalıştırır ve raporu (gidiş-dönüş işlemler, gerçekleşmeler, olaylar, test dönemi
5 dk mumları) jsonb olarak yazar. Veri her zaman Yahoo'dandır; Worker'ın canlı kaynağından bağımsızdır. `GeriTest:Acik=false` kapatır.

**Strateji seçimi (PRJ-0004 T27).** `Domain/Islem/StratejiAyarlari` risk ayarlarından ayrıdır ve yalnız sıkılaştırır. Analiz ufku:
gün içi; haftalık (kapanmış haftalık mumlarda EMA 10/30 yukarı) ya da aylık (EMA 6/12 yukarı, `Analysis/Uyarilar/UzunVadeTrendi`) şartı
alıma eklenir; pozisyonlar yine gün içinde kapanır. Geliştirilmiş profil (varsayılan): en az uyarı puanı 60, kapanış VWAP üstünde, ters
sat uyarısıyla çıkış kapalı, 2R'de yarı satış, 1R sonrası 3 ATR iz süren stop, %0,5 günlük hedefe ulaşınca yeni alım yok ve kâr yarıya
inerse hepsi satılır. Klasik profil T26 öncesi davranıştır. `DemoServisi` VWAP ve ATR'yi 5 dk mumlardan, haftalık/aylık trendi 420
günlük mumdan hesaplar. Analiz: `ai-tools/projects/PRJ-0004-profesyonellesme/T27-kar-marji-analizi.md`.

**T28 (K-037).** Geliştirilmiş profilde BIST 100 filtresi (varsayılan açık, `EndeksFiltresi.GunDegisimi`): `DemoServisi` AL uyarısı
olan mumda XU100'ün 5 dk ve günlük mumlarını aynı `IPiyasaVerisi`'nden okur (mum anı başına bir kez) ve motora `EndeksDurumu` verir;
veri yoksa ya da son mum 30 dk'dan eskiyse alım yok. Seçimli gece taşıma: gün sonunda pozisyonlar satılmaz (bekleyen alımlar iptal),
`Pozisyon.TasinanGun` her yeni günde artar, 10 günde satılır; çıkış 3R yarım satış ve 6 ATR iz süren stop; R-03/R-04/R-05/R-10 taşınan
pozisyona da uygulanır. R-08 maliyet: `RiskAyarlari.Komisyon` = komisyon × (1 + BSMV) + borsa payı; `SanalAraciKurum` alışta açılış + 1
fiyat adımı, satışta açılıştan doldurur. Yahoo 5 dk verisi eski başlangıçta `range=60d` ile son 60 işlem günü alınır; geri test XU100'ü
paylarla birlikte indirir.

## Uyarı başarısı (T17, G-19)

`uyarilar` tablosundaki `sonuc_*` sütunları, uyarıdan sonra fiyatın önce ilk hedefe mi stopa mı ulaştığını bir kez yazar
(`Analysis/Uyarilar/UyariSonucu`, `Application/Analiz/UyariSonucServisi`; arka plan servisi başlangıçta ve gün sonunda çalıştırır).
Rapor kullanıcının izlediği paylarla sınırlıdır (`GET /api/v1/rapor/uyari-basarisi`).

## İşletim: sürüm, sağlık, başlangıç denetimi (PRJ-0004 T12)

- **Sürüm**: tüm projeler `Directory.Build.props` içindeki tek sürümle ve derleme anındaki git commit kısaltmasıyla derlenir
  (`0.4.0+<commit>`; `Infrastructure/Isletim/Saglik.cs` `UygulamaSurumu`). API ve Worker başlarken sürümü loga yazar.
- **Sağlık uçları** (anonim; yanıtta bağlantı dizesi, sunucu adı ya da kullanıcı verisi yok):
  `GET /api/v1/saglik/canli` süreç ayakta mı (her zaman 200, sürüm ve başlangıç zamanı);
  `GET /api/v1/saglik/hazir` veritabanı bağlantısı, bekleyen migration ve saat sapmasını denetler (`HazirlikDenetimi`): hepsi iyi
  "hazir", uyarı varsa "uyari" (200), hata varsa "hazir-degil" (503). Eski `GET /api/v1/saglik` geriye uyum için durur.
- **Saat sapması**: uygulama saati veritabanının `clock_timestamp()` değeriyle karşılaştırılır (bağlantı önceden açılır, sorgu süresinin
  yarısı düşülür). 5 sn üstü uyarı, 60 sn üstü hata (`SaatSapmasi`). Gecikmiş mum kararı (5 dk) saate bağlı olduğu için önemlidir.
- **Başlangıç ayar doğrulaması** (`Infrastructure/Isletim/BaslangicDenetimi.cs`): API ve Worker hatalı ayarla açılmaz; bütün hatalar
  tek listede, değer yazılmadan söylenir. Denetlenenler: bağlantı dizesi (Worker'da ve üretimde API'de zorunlu; `bitsoto_sahip` ya da
  `postgres` kullanıcısıyla bağlantı reddedilir), bilinen veri kaynağı, tatil tarihleri `yyyy-MM-dd`, sayısal aralıklar, CORS kökenleri,
  kurulum anahtarının uzunluğu, SMTP portu ve gönderen adresi, VAPID iletişim biçimi.
- **Sistem alarmı** (`Application/Bildirim/SistemAlarmi.cs`, Worker'da dakikada bir): seansta analiz gecikirse sistem sahiplerine açtıkları
  kanallardan (e-posta, tarayıcı) "ALARM" gider; gecikme sürerse `Alarm:TekrarDakika` (60) aralığında hatırlatılır, düzelince "Düzeldi".
  Seans kapanınca alarm sessizce kapanır. Gecikme kuralı ekran bandıyla ortaktır (`Application/Analiz/AnalizGecikmesi.cs`): beklenen an,
  son mumun kapanışı ile bugünkü sürekli işlem başlangıcının geç olanıdır; 10 dakikayı (gecikmeli kaynakta + kaynağın gecikmesi, T30) aşarsa gecikme. Alarm durumu bellektedir
  (Worker yeniden başlarsa süren gecikme bir kez daha bildirilir). Worker tamamen durursa alarm gidemez; bunu ekrandaki gecikme
  bandı ve Windows hizmet kurtarma ayarı karşılar.
- **Metrikler** (PRJ-0004 T16, `Application/Isletim/Metrikler.cs`, ölçer adı `BitsOtoTrade`): `bitsoto.mum.islenen` (durum),
  `bitsoto.mum.isleme_suresi` (ms), `bitsoto.mum.gecikme` (kapanıştan işlenene sn), `bitsoto.uyari.uretilen` (dilim, güç, gecikmiş),
  `bitsoto.demo.islenen`, `bitsoto.demo.hata`, `bitsoto.demo.gerceklesme` (yön), `bitsoto.demo.risk_olayi` (tür; yalnız veritabanına
  yazılan kayıt sayılır), `bitsoto.bildirim.gonderim` (kanal, sonuç), `bitsoto.alarm.gonderilen`. Etiketlerde kişisel veri, hesap
  kimliği ya da tutar yoktur. Canlı izleme: `dotnet-counters monitor -n BitsOtoTrade.Worker --counters BitsOtoTrade`; Worker ayrıca
  `Metrik:OzetDakika` (15) aralığında loga tek satır özet yazar ("Metrik özeti").
- **Worker başlangıcı**: veritabanına ulaşamazsa ya da uygulanmamış migration varsa başlamaz (hizmet yöneticisi yeniden dener); saat
  sapması işlemi durdurmaz, loga uyarı/hata yazılır.

## Docker ile dağıtım (PRJ-0004 T17)

`ops/docker/`: tek `Dockerfile` (SDK aşaması yayımlar; son aşamalar `api`, `worker`, `goc` = EF Core migration paketi, `web` = nginx +
Blazor WASM) ve `compose.yaml`. Açılış sırası: `veritabani` (PostgreSQL 16; ilk açılışta `vt-baslat.sh` rolleri ve veritabanını
`roller.sql` ile aynı biçimde kurar) sağlıklı → `goc` migration'ları sahip kullanıcısıyla uygular ve çıkar → `api` ve `worker`
uygulama kullanıcısıyla başlar → `web` (yalnız `127.0.0.1:8080`) paneli sunar, `/api` ve `/hub` isteklerini aynı kökenden API'ye
aktarır (çerez SameSite=Strict, CORS gerekmez). Parolalar `ops/docker/.env` içindedir (repoda yalnız `.env.ornek`); veritabanı dışarı
açılmaz. API ters vekil arkasında gerçek istemci IP'sini yalnız `Guvenlik:GuvenilenVekiller` ağlarından gelen `X-Forwarded-For`
başlığının en sağ girdisinden alır; böylece giriş hız sınırı istemci başınadır (compose ağı 172.30.70.0/24). Kalıcı veri birimleri:
`vt-veri`, `api-anahtarlar` (Data Protection anahtarları; Linux'ta DPAPI yok, birim düzeyinde korunur), `loglar`. CI her gönderimde
imajları derler ve compose dosyasını doğrular.

## Yedek ve kurtarma (PRJ-0004 T18)

Rehber: `ops/yedek/KURTARMA.md`. Gece mantıksal yedek (`yedekle.ps1`, RPO 24 saat) ve önerilen zamana dönüş: WAL arşivi
(`wal-arsivi-ac.ps1`, `archive_timeout` 300 sn) + haftalık doğrulanmış temel yedek (`temel-yedek-al.ps1`) ile RPO 5 dakika; RTO hedefi
1 saat. `kurtarma-tatbikati.ps1` canlıya ve arşive dokunmadan geçici bir sunucuda istenen ana kurtarır, sayımları, RLS'i ve hedef sonrası
kayıt olmamasını denetler, süreyi ölçer. Yedekler tümüyle yönetici (`postgres`) bağlantısıyla alınır; uygulamaya RLS'yi aşan yetki
verilmez. Data Protection anahtar klasörü de yedeklenir (2FA anahtarları onunla şifrelidir); başka makineye taşımada DPAPI sınırı
GAP-008'dedir.

## Test ve sürekli entegrasyon (PRJ-0004 T15)

- Birim testleri (`tests/BitsOtoTrade.UnitTests`, bUnit dahil) veritabanısız; entegrasyon testleri (`tests/BitsOtoTrade.IntegrationTests`)
  gerçek PostgreSQL ve uygulama kullanıcısıyla (RLS etkin) çalışır. Entegrasyon testleri yalnız adında `test` geçen veritabanını
  kabul eder (`VeriTabaniOrtami.TestVeritabaniOlmali`); canlı `bitsoto` verilirse testler başlamadan durur.
- API sözleşmesi (PRJ-0004 T20, `tests/BitsOtoTrade.IntegrationTests/Sozlesme/`): OpenAPI belgesinin okunur özeti (uç, yöntem,
  parametre, gövde, yanıt kodu ve türü; şema alanları) `api-v1.sozlesme.txt` anlık görüntüsüyle karşılaştırılır; fark eklenen/çıkan
  satırlarla gösterilir, bilinçli değişiklik `BITSOTO_SOZLESME_GUNCELLE=1` ile güncellenir ve diff incelemede görünür. Ayrıca web ve
  mobilin ortak `ApiIstemcisi`'nin her metodu yansımayla çağrılır; gönderdiği yöntem ve yolun sunucuda tanımlı olduğu denetlenir.
  Bütün uçlar yanıt türünü ve hata kodlarını (`.Produces`) bildirir; mobil istemci üretimi için de kullanılabilir.
- Test veritabanı sıfırdan: `ops/ci/test-veritabani-kur.sh` (Linux/CI) ya da `ops/ci/test-veritabani-kur.ps1` (Windows); roller,
  veritabanı, şema yetkileri ve migration'lar. Sıfırdan kurulum, varsayılan yetkiye dayanan migration kalmadığını da kanıtlar.
- CI (`.github/workflows/ci.yml`, `gelistirme` ve `main` gönderimleri ile PR'lar): kırmızı çizgi taraması, ai-tools ve bilgi tabanı
  denetimi, uyarısız Release derlemesi, zafiyetli paket taraması (bulgu varsa durur), PostgreSQL 16 servis kapsayıcısında sıfırdan test
  veritabanı, testler (kalan ya da atlanan test varsa durur, `ops/ci/test-ozeti.py`), kapsam özeti (`ops/ci/kapsam-ozeti.py`;
  `kapsam.runsettings` migration ve üretilmiş kodu hariç tutar). Sır gerekmez: veritabanı kapsayıcısı geçicidir.

## Güvenlik sınırları

- Gerçek hesap (2. faz) varsayılan kapalı; açılması kullanıcı onayı ister.
- Aracı kurum, SMTP ve SMS anahtarları şifreli; şifreleme anahtarı veritabanı dışında (`rules/security-rules.md`).
- Uygulama kısıtlı veritabanı kullanıcısıyla bağlanır; yönetici kullanıcı RLS'yi aşar.
- İki adımlı doğrulama (K-035): `Guvenlik:IkiAdimZorunlu` (varsayılan true). Geliştirme ayarında false: her kullanıcı Profil'den
  açar/kapatır (`/profil/iki-adim`, `baslat` parola ister, `onayla` ilk kodu, `kapat` parola + kod; hız sınırlı), açmayan yalnız parolayla
  girer; API açılışında `Gelistirme:TestKullanicisi` ile test kullanıcısı oluşur. Development dışında false ya da test kullanıcısı ayarı
  başlangıç denetiminde reddedilir. Herkes için yeniden zorunlu yapma ertelendi (PRJ-0004 T24).
- Oturumlar (PRJ-0004 T14): her giriş `oturumlar` tablosunda bir satırdır; web çerezi, mobil erişim ve yenileme belirteci oturum
  kimliğini taşır. `Api/Guvenlik/OturumDenetimi.cs` her istekte oturumun iptal edilmediğini denetler (60 sn önbellek; çıkış aynı
  süreçte önbelleği hemen düşürür). Çıkış yalnız o oturumu, `POST /oturum/cikis?tumu=true` (Profil → "Tüm cihazlardan çıkış")
  bütün oturumları kapatır; iptal edilen oturumun eski çerezi, erişim ve yenileme belirteci 401 alır. Oturum kimliği taşımayan eski
  belirteç reddedilir. Açık SignalR bağlantısı iptalden sonra kapanana kadar sürer. Development dışında çerez yalnız HTTPS ile gider.
