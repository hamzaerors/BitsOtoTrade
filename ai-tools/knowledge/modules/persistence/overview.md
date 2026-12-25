---
module: persistence
source_paths:
  - src/BitsOtoTrade.Infrastructure/Veri/**
  - src/BitsOtoTrade.Infrastructure/Depolar/**
owner: architect
last_verified_commit: 7b35f07
last_verified_at: 2026-12-07
staleness_policy: update-when-source-path-changes
---

# Veritabanı Şeması (persistence)

PostgreSQL 17 (testlerde 16). Şema yalnız EF Core migration'larıyla değişir (`src/BitsOtoTrade.Infrastructure/Veri/Gocler/`,
10 migration: … → TotpTekrarKorumasi → AbonelikKullaniciBasina → GunlukSonuclar).
Model: `src/BitsOtoTrade.Infrastructure/Veri/BitsOtoDbContext.cs`; kayıt sınıfları: `Veri/Kayitlar/Kayitlar.cs`.
Bu sayfa 2026-12-01'de çalışan veritabanından (`pg_class`, `pg_policies`, `information_schema`) okunarak doğrulandı.

Kurallar: adlar snake_case (`BitsOtoDbContext.YilanBicimi`), zamanlar UTC `timestamptz`, para ve fiyat `numeric(20,6)`.

## ER diyagramı

Düz çizgi yabancı anahtar (FK), kesikli çizgi tetikleyiciyle ya da FK'sız bağlantı. Ayrı dosya: [er-diyagrami.mmd](er-diyagrami.mmd).

```mermaid
erDiagram
    kullanicilar ||--o{ hesaplar : "sahibi"
    kullanicilar ||--o{ bildirim_tercihleri : "kanal tercihi"
    kullanicilar ||--o{ tarayici_abonelikleri : "push aboneliği"
    kullanicilar ||--o{ bildirim_kuyrugu : "alıcı"
    kullanicilar ||--o{ oturumlar : "giriş"
    kullanicilar ||--o{ kullanici_ayarlari : "ayar"
    kullanicilar ||--o{ geri_testler : "geri test"
    kullanicilar ||--o{ kullanici_ayar_gecmisi : "ayar değişikliği"
    uyarilar ||--o{ bildirim_kuyrugu : "gönderilen uyarı"
    hesaplar ||--o{ izleme_listesi : "izlenen paylar"
    hesaplar ||--o{ ayarlar : "ayar"
    hesaplar ||--o{ ayar_gecmisi : "ayar değişikliği"
    hesaplar ||--o{ demo_oturumlari : "Demo denemesi"
    hesaplar ||--o| islem_durumlari : "anlık durum"
    demo_oturumlari ||--o{ islemler : "gerçekleşme"
    demo_oturumlari ||--o{ risk_olaylari : "karar ve olay"
    demo_oturumlari ||--o{ para_hareketleri : "ekleme/çekme"
    hesaplar ||--o{ gunluk_sonuclar : "gün özeti"
    demo_oturumlari ||--o| islem_durumlari : "son durum"
    uyarilar |o..o{ islemler : "tetikleyen uyarı (FK yok)"
    izleme_listesi }o..|| izlenen_paylar : "tetikleyici sayar"
    izleme_listesi }o..|| bildirim_abonelikleri : "tetikleyici sayar"
    demo_oturumlari }o..o| aktif_demolar : "tetikleyici (çalışan)"

    kullanicilar {
        uuid id PK
        varchar ad
        varchar e_posta UK
        text parola_ozeti "PBKDF2 özeti"
        text totp_sifreli "Data Protection ile şifreli"
        bool totp_onayli
        bigint son_totp_adimi "kod tekrarı engeli"
        bool sistem_sahibi "Demo süre sınırı yok"
        timestamptz olusturma
    }
    hesaplar {
        uuid id PK
        uuid kullanici_id FK
        varchar ad
        smallint tur "1 Demo, 2 Gerçek"
        numeric yatirim_tutari
        timestamptz olusturma
    }
    izleme_listesi {
        uuid hesap_id PK,FK
        varchar sembol PK
        numeric alim_orani "R-02, 0-1"
        timestamptz eklenme
    }
    ayarlar {
        uuid hesap_id PK,FK
        varchar anahtar PK
        jsonb deger
        timestamptz guncelleme
    }
    ayar_gecmisi {
        bigint id PK
        uuid hesap_id FK
        varchar anahtar
        jsonb eski_deger
        jsonb yeni_deger
        timestamptz zaman
    }
    oturumlar {
        uuid id PK
        uuid kullanici_id FK
        varchar istemci
        timestamptz olusturma
        timestamptz son_yenileme
        timestamptz iptal
    }
    geri_testler {
        bigint id PK
        uuid kullanici_id FK
        smallint durum
        varchar paylar
        date baslangic
        date bitis
        smallint analiz_ufku "0 gün içi, 1 haftalık, 2 aylık"
        smallint strateji_profili "0 gelişmiş, 1 klasik"
        boolean bist_filtresi
        boolean gece_tasima
        varchar moduller "null: seçim yok"
        jsonb sonuc
    }
    kullanici_ayarlari {
        uuid kullanici_id PK,FK
        varchar anahtar PK
        jsonb deger
        timestamptz guncelleme
    }
    kullanici_ayar_gecmisi {
        bigint id PK
        uuid kullanici_id FK
        varchar anahtar
        jsonb eski_deger
        jsonb yeni_deger
        timestamptz zaman
    }
    demo_oturumlari {
        bigint id PK
        uuid hesap_id FK "çalışan en çok 1"
        numeric baslangic_tutari
        timestamptz baslangic
        timestamptz bitis_siniri "7 gün; sahipte boş"
        timestamptz bitis "boş = çalışıyor"
        varchar bitis_nedeni
        numeric sonuc_tutari
        smallint analiz_ufku
        smallint strateji_profili
        boolean bist_filtresi
        boolean gece_tasima
        varchar moduller "null: seçim yok"
    }
    islem_durumlari {
        uuid hesap_id PK,FK
        bigint oturum_id FK
        jsonb durum "nakit, pozisyonlar, emirler, gün başı, zirve, koruma"
        timestamptz guncelleme
    }
    islemler {
        bigint id PK
        uuid hesap_id FK
        bigint oturum_id FK
        uuid emir_kimligi
        varchar sembol
        smallint yon "0 Al, 1 Sat"
        bigint adet
        numeric fiyat
        numeric komisyon
        timestamptz zaman
        varchar neden
        bigint uyari_id
    }
    risk_olaylari {
        bigint id PK
        uuid hesap_id FK
        bigint oturum_id FK
        timestamptz zaman
        smallint tur
        varchar sembol
        varchar aciklama
        numeric tutar "sınır olayında"
        numeric sinir "aşılan çizgi"
    }
    para_hareketleri {
        bigint id PK
        uuid hesap_id FK
        bigint oturum_id FK
        numeric tutar "+ ekleme, - çekme"
        timestamptz zaman
    }
    bildirim_tercihleri {
        uuid kullanici_id PK,FK
        varchar kanal PK
        bool acik
    }
    tarayici_abonelikleri {
        bigint id PK
        uuid kullanici_id FK
        varchar adres "kullanıcı başına benzersiz"
        varchar p256dh
        varchar auth
        timestamptz olusturma
    }
    bildirim_kuyrugu {
        bigint id PK
        uuid kullanici_id FK
        bigint uyari_id FK
        varchar kanal
        smallint durum "0 bekliyor, 1 gönderildi, 2 başarısız, 3 atlandı"
        int deneme
        varchar son_hata
        timestamptz olusturma
        timestamptz guncelleme
    }
    mumlar {
        varchar sembol PK
        smallint dilim PK "0 5dk, 1 1s, 2 1g"
        timestamptz baslangic PK "ay bazında bölüm"
        numeric acilis
        numeric en_yuksek
        numeric en_dusuk
        numeric kapanis
        bigint hacim
        bool duzeltilmis
    }
    paylar {
        varchar sembol PK
        smallint pazar
        int tedbirler "bayrak"
        timestamptz guncelleme
    }
    formasyon_tespitleri {
        bigint id PK
        varchar sembol
        smallint dilim
        smallint tur
        timestamptz tamamlanma
        numeric guven
        jsonb noktalar
        numeric hedef
        numeric gecersizlik
        numeric kirilan_seviye
    }
    uyarilar {
        bigint id PK
        varchar sembol
        smallint dilim
        smallint yon
        timestamptz mum_baslangici
        timestamptz gecerlilik_bitisi
        numeric puan
        smallint guc
        jsonb bilesenler
        jsonb tetikler
        numeric giris
        numeric stop
        numeric ilk_hedef
        bool gecikmis
        timestamptz olusturma
        smallint sonuc_tur "G-19: 1 hedef, 2 stop, 3 süre"
        timestamptz sonuc_zamani
        numeric sonuc_getiri
        numeric sonuc_r
    }
    gunluk_sonuclar {
        uuid hesap_id PK,FK
        date gun PK
        bigint oturum_id FK
        numeric gun_basi
        numeric son
        numeric en_yuksek
        numeric en_dusuk
        numeric zirve
    }
    servis_durumu {
        varchar ad PK
        timestamptz son_mum
        timestamptz son_calisma
        varchar durum
    }
    izlenen_paylar {
        varchar sembol PK
        int sayi
    }
    bildirim_abonelikleri {
        varchar sembol PK
        uuid kullanici_id PK
        int sayi
    }
    aktif_demolar {
        uuid hesap_id PK
        bigint oturum_id
        timestamptz bitis_siniri
        smallint analiz_ufku
        smallint strateji_profili
        boolean bist_filtresi
        boolean gece_tasima
        varchar moduller "null: seçim yok"
    }
```

## Tablolar

### Kullanıcıya ait (kullanıcı kapsamı, RLS)

| Tablo | Anahtar | Ne tutar |
|---|---|---|
| `kullanicilar` | `id` (uuid); `e_posta` benzersiz | Ad, e-posta, parola özeti (PBKDF2), 2FA anahtarı (Data Protection ile şifreli, anahtar veritabanı dışında), 2FA onayı, son kabul edilen 2FA adımı (kod tekrarı engeli), sistem sahibi bayrağı |
| `bildirim_tercihleri` | (`kullanici_id`, `kanal`) | Kanal açık mı: `tarayici`, `eposta`, `sms` (varsayılan kapalı) |
| `tarayici_abonelikleri` | `id`; (`kullanici_id`, `adres`) benzersiz | Web Push aboneliği (adres, p256dh, auth). Aynı tarayıcıyı farklı kullanıcılar kaydedebilir; anahtarlar kayıtta doğrulanır |
| `bildirim_kuyrugu` | `id`; (`uyari_id`, `kullanici_id`, `kanal`) benzersiz | Giden bildirim kuyruğu: durum (0 bekliyor, 1 gönderildi, 2 başarısız, 3 atlandı), deneme sayısı, son hata |

### Kullanıcıya ait ayar (kullanıcı kapsamı, RLS)

| Tablo | Anahtar | Ne tutar |
|---|---|---|
| `oturumlar` | `id` (uuid) | Her giriş bir oturum: istemci (web/mobil), oluşturma, son yenileme, iptal zamanı. Çerez ve belirteçler bu kimliği taşır; iptal edilmiş oturum kabul edilmez. 30 günden eski satırlar yeni girişte silinir (PRJ-0004 T14) |
| `kullanici_ayarlari`, `kullanici_ayar_gecmisi` | (`kullanici_id`, `anahtar`); `id` | Hesaptan bağımsız kullanıcı ayarı (jsonb; şimdilik `uyari-filtresi`) ve değişiklik geçmişi (`Depolar/KullaniciAyarDeposu.cs`) |
| `geri_testler` | `id`; `ux_geri_testler_bekleyen` (`kullanici_id`, yalnız durum 0/1) | Ekrandan başlatılan geriye dönük test (PRJ-0004 T26): analiz ufku ve strateji profili (T27), BIST 100 filtresi ve gece taşıma (T28), modül seçimi (T33), durum (0 bekliyor, 1 çalışıyor, 2 tamamlandı, 3 hata), paylar, dönem, tutar, alım oranı, hata metni, sonuç raporu (jsonb, `Application/Rapor/GeriTestRaporu`). Kullanıcı başına tek bekleyen test; en yeni 20 test saklanır (`Depolar/GeriTestDeposu.cs`) |

### Hesaba ait (hesap kapsamı, RLS)

| Tablo | Anahtar | Ne tutar |
|---|---|---|
| `hesaplar` | `id` (uuid) | Kullanıcının hesabı: tür (1 Demo, 2 Gerçek; gerçek hesap API'den açılmaz), yatırım tutarı |
| `izleme_listesi` | (`hesap_id`, `sembol`) | İzlenen pay ve alım oranı (R-02; 0–1, toplam ≤ 1) |
| `ayarlar`, `ayar_gecmisi` | (`hesap_id`, `anahtar`); `id` | Hesap ayarı (jsonb) ve değişiklik geçmişi |
| `demo_oturumlari` | `id`; çalışan oturum hesap başına tek (kısmi benzersiz indeks `bitis IS NULL`) | Demo denemesi: başlangıç tutarı, başlangıç, bitiş sınırı (7 gün; sahipte boş), bitiş, bitiş nedeni, sonuç tutarı, analiz ufku ve strateji profili (PRJ-0004 T27; varsayılan 0 = gün içi, gelişmiş), BIST 100 filtresi (varsayılan açık) ve gece taşıma (T28), modül seçimi (T33) |
| `islem_durumlari` | `hesap_id` | Hesabın işlem durumu anlık görüntüsü (jsonb): nakit, yatırım tutarı, zirve, gün, gün başı, gün içi zirve kâr, koruma çizgisi, kısmi satış, gün kapandı/neden, durduruldu, bugünkü alım, bugün stop olanlar, pozisyonlar, bekleyen emirler (R-09) |
| `islemler` | `id` | Gerçekleşen alım/satış: emir kimliği, pay, yön (0 Al, 1 Sat), adet, fiyat, komisyon, zaman, neden, tetikleyen uyarı (`uyari_id`, FK yok) |
| `risk_olaylari` | `id` | Her karar ve olay gerekçesiyle (N-08); `tur` için aşağıdaki tabloya bakın. Sınır olaylarında `tutar` (tetiklenme anı) ve `sinir` (aşılan çizgi): sarkma ölçümü (GAP-007) |
| `para_hareketleri` | `id` | Para ekleme (+) ve çekme (−), R-15 |
| `gunluk_sonuclar` | (`hesap_id`, `gun`) | Demo gününün tutar özeti: gün başı, son, gün içi en yüksek ve en düşük (mum kapanışlarında), zirve; her işlemde güncellenir (başarı kapısı ve performans) |

`risk_olaylari.tur`: 0 AlimReddedildi, 1 AlimEmri, 2 SatisEmri, 3 StopTetiklendi, 4 StopBasabasa, 5 GunlukSinir, 6 ToplamSinir,
7 KorumaKuruldu, 8 KorumaYukseldi, 9 KorumaTetiklendi, 10 KismiKarAlma, 11 GunSonuKapatma, 12 EmirIptal, 13 GunBasladi,
14 ParaHareketi, 15 YenidenBaslatildi, 16 DemoBasladi, 17 DemoBitti, 18 AlimDurduruldu, 19 AlimAcildi, 20 KapatmaIstendi
(`src/BitsOtoTrade.Domain/Islem/IslemModeli.cs`).

### Ortak piyasa ve servis verisi (hesaba bağlı değil, RLS yok)

| Tablo | Anahtar | Ne tutar |
|---|---|---|
| `mumlar` | (`sembol`, `dilim`, `baslangic`); ay bazında bölümlü (`mumlar_YYYY_MM`) | Mum: dilim 0 5 dk, 1 saat, 2 gün; açılış, en yüksek, en düşük, kapanış, hacim (lot), düzeltilmiş mi |
| `paylar` | `sembol` | Pazar (0 Yıldız, 1 Ana, 2 Alt, 3 Yakın İzleme, 4 Piyasa Öncesi) ve tedbir bayrakları |
| `formasyon_tespitleri` | `id`; (`sembol`, `dilim`, `tur`, `tamamlanma`) benzersiz | Formasyon: tür (0 Çekiç … 10 Yükselen Üçgen), güven, grafik noktaları (jsonb), hedef, geçersizlik, kırılan seviye |
| `uyarilar` | `id`; (`sembol`, `dilim`, `yon`, `mum_baslangici`) benzersiz | Uyarı: puan, güç (0 orta, 1 güçlü), bileşenler ve tetikler (jsonb), giriş, stop, ilk hedef, gecikmiş; G-19 sonucu (1 hedef, 2 stop, 3 süre doldu), zamanı, getirisi, R katı |
| `servis_durumu` | `ad` | Arka plan servislerinin son mum, son çalışma ve durum metni (`analiz`, `demo`, `bakim`); `veri-kaynagi` satırında durum = piyasa verisinin kaynağı (`yapay`/`yahoo`). Worker farklı kaynakla başlamaz; kayıt yoksa ve mum varsa mumlar yapay sayılır (T25) |

### Tetikleyiciyle güncellenen ortak tablolar (yalnız kimlik/sayı; hesap ayrıntısı yok)

| Tablo | Kaynak tetikleyici | Kim okur |
|---|---|---|
| `izlenen_paylar` (`sembol`, `sayi`) | `izleme_sayaci` (izleme_listesi ekle/sil/güncelle) | Arka plan servisi: hangi paylar analiz edilecek |
| `bildirim_abonelikleri` (`sembol`, `kullanici_id`, `sayi`) | `bildirim_aboneligi_sayaci` (izleme_listesi) | Bildirim servisi: uyarıyı kimlere gönderecek |
| `aktif_demolar` (`hesap_id`, `oturum_id`, `bitis_siniri`, `analiz_ufku`, `strateji_profili`, `bist_filtresi`, `gece_tasima`, `moduller`) | `aktif_demo_izle` (demo_oturumlari) | Arka plan servisi: hangi Demo hesapları işlenecek |
| `bekleyen_geri_testler` (`id`, `kullanici_id`) | `bekleyen_geri_test_izle` (geri_testler; durum 0/1 iken satır var) | Worker `GeriTestArkaPlanServisi`: hangi testler çalıştırılacak (T26) |
| `sistem_sahipleri` (`kullanici_id`) | `sistem_sahibi_izle` (kullanicilar ekle/güncelle) | Sistem alarmı: kime haber verilecek (PRJ-0004 T13). Mevcut sahipler ilk girişlerinde kaydolur (girişte 2FA adımı satırı günceller) |

Ayrıca `uyarilar` ekleme tetikleyicisi `uyari_bildir`, `pg_notify('yeni_uyari', id)` ile API'nin canlı yayınını uyandırır.

## Erişim kapsamı (RLS)

Her bağlantı açılışında kapsam oturum ayarı olarak yazılır (`Veri/KapsamKesicisi.cs`, parametreli): `app.hesap_kapsami` (hesap kimlikleri),
`app.kullanici_kapsami`, `app.giris_kapsami` (yalnız girişte e-posta). Politikalar bu değerleri `hesap_kapsami()`, `kullanici_kapsami()`,
`giris_kapsami()` fonksiyonlarıyla okur. Kullanıcıya ve hesaba ait 18 tabloda ENABLE + FORCE RLS var (tablo sahibi dahil). `AyarApiTestleri.Hesap_ve_kullanici_tablolarinin_hepsinde_rls_zorunlu`
`hesap_id` ya da `kullanici_id` sütunu olan her tabloyu denetler; tek istisna aşağıdaki keşif tablolarıdır (yalnız okunur).

| Politika | Tablolar | Koşul |
|---|---|---|
| `hesap_kapsami` | izleme_listesi, ayarlar, ayar_gecmisi, demo_oturumlari, islem_durumlari, islemler, risk_olaylari, para_hareketleri, gunluk_sonuclar | `hesap_id = ANY (hesap_kapsami())` |
| `hesap_kapsami` | hesaplar | `id = ANY (hesap_kapsami()) OR kullanici_id = kullanici_kapsami()` |
| `kullanici_kapsami` | bildirim_tercihleri, tarayici_abonelikleri, bildirim_kuyrugu, kullanici_ayarlari, kullanici_ayar_gecmisi, oturumlar, geri_testler | `kullanici_id = kullanici_kapsami()` |
| `kullanici_kapsami` | kullanicilar | `id = kullanici_kapsami() OR e_posta = giris_kapsami()` |

Roller (`Veri/Kurulum/roller.sql`): `bitsoto_sahip` tabloların sahibi, migration uygular; `bitsoto_uygulama` API, Worker ve testlerin
bağlandığı kısıtlı kullanıcı. İkisi de süper kullanıcı değil, ikisinde de BYPASSRLS yok. Tablolara varsayılan yetki verilmez; her
migration kendi tablosuna yetkiyi açıkça verir (en az yetki, `UygulamaYetkileriDaralt`): keşif ve sayaç tabloları (`izlenen_paylar`,
`bildirim_abonelikleri`, `aktif_demolar`, `sistem_sahipleri`, `bekleyen_geri_testler`) uygulamaya yalnız okunur, yalnız `SECURITY DEFINER` tetikleyiciler yazar; ayar geçmişleri
(`ayar_gecmisi`, `kullanici_ayar_gecmisi`) yalnız eklenir ve okunur (değiştirilemez, silinemez). Migration geçmişi (`__ef_gecmisi`)
uygulamaya yalnız okunur: hazırlık denetimi bekleyen migration'ı görür (`SemaSurumuOkuma`); migration'ı yalnız sahip uygular. Tam yedek RLS'yi aşan `postgres` yöneticisiyle
uygulama dışında alınır (`ops/yedek/`).

## Bölümleme ve saklama

- `mumlar` ay bazında bölümlenir; yazmadan önce `mum_bolumu_hazirla(ay)` bölümü açar (`Depolar/MumDeposu.cs`), `mum_bolumu_kaldir(ay)` kaldırır.
- Gece bakımı 24 aydan eski 5 dakikalık mumları siler (K-030); saatlik ve günlük mumlar, uyarılar, işlemler ve risk olayları silinmez
  (`Application/Bakim/BakimServisi.cs`, `MumDeposu.EskiBesDakikalikMumlariSilAsync`).
