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

# Veritabanı İş Kuralları

| Kural | Nerede uygulanır | Kaynak |
|---|---|---|
| Kullanıcıya ve hesaba ait her tabloda ENABLE + FORCE RLS; BYPASSRLS yok (kırmızı çizgi 4) | Migration SQL'i, `roller.sql` | N-06 |
| Uygulama rolü en az yetkiyle çalışır: keşif/sayaç tablolarına yazamaz, ayar geçmişini değiştiremez ve silemez; yeni tablo varsayılan yetki almaz | `UygulamaYetkileriDaralt` migration'ı, `roller.sql` | N-06, PRJ-0004 T11 |
| Ayar değişikliği eski ve yeni değerle geçmişe yazılır; aynı değer yeniden yazılmaz | `AyarDeposu`, `KullaniciAyarDeposu` | N-08 |
| Kapsam her bağlantı açılışında parametreyle yazılır; havuzdan gelen bağlantıda önceki kapsam kalmaz | `Veri/KapsamKesicisi.cs` | N-06 |
| Kullanıcılar arası veri (izlenen paylar, bildirim alıcıları, çalışan Demo'lar, sistem sahipleri, bekleyen geri testler) yalnız tetikleyicinin yazdığı ortak tablolardan okunur; bu tablolarda tutar, işlem ya da kişisel bilgi yok | `izleme_sayaci`, `bildirim_aboneligi_sayaci`, `aktif_demo_izle`, `sistem_sahibi_izle`, `bekleyen_geri_test_izle` | N-06 |
| Kullanıcı başına tek bekleyen ya da çalışan geri test; en yeni 20 test saklanır; çalışan test silinmez | `ux_geri_testler_bekleyen` (kısmi benzersiz), `GeriTestDeposu.EkleAsync`/`SilAsync` | PRJ-0004 T26 |
| Hesapta aynı anda tek çalışan Demo oturumu | `ix_demo_oturumlari_calisan` (kısmi benzersiz) | G-10 |
| Demo durumu satır kilidiyle okunur, değiştirilir ve gerçekleşme/olay/para hareketiyle tek işlemde yazılır; hata olursa hiçbir şey yazılmaz | `Depolar/IslemDeposu.GuncelleAsync` (`SELECT … FOR UPDATE`) | R-09 |
| Aynı uyarı (pay, dilim, yön, mum) bir kez kaydedilir | `ix_uyarilar_sembol_dilim_yon_mum_baslangici` | G-06, N-07 |
| Uyarı sonucu (G-19) bir kez yazılır, sonradan değişmez | `UyariSonucDeposu.YazAsync` (`sonuc_tur IS NULL` koşulu) | G-19 |
| Bir uyarı bir kullanıcıya bir kanaldan bir kez gönderilir | `ix_bildirim_kuyrugu_uyari_id_kullanici_id_kanal` | G-07, N-07 |
| Tarayıcı aboneliği kullanıcı başına benzersiz; p256dh geçerli P-256 anahtarı ve auth 16 bayt değilse kaydedilmez | `ix_tarayici_abonelikleri_kullanici_id_adres`, `Application/Bildirim/AbonelikDogrulama.cs` | G-07 |
| Aynı 2FA kodu iki kez kabul edilmez | `KimlikDeposu.TotpAdiminiKullanAsync` (koşullu güncelleme) | G-17 |
| Hesap silinirse hesaba ait tüm kayıtlar silinir (CASCADE); kullanıcı, hesabı varken silinemez (RESTRICT) | FK tanımları | N-01 |
| 5 dakikalık mumlar 24 ay saklanır; diğer kayıtlar silinmez | `BakimServisi` | K-030, N-08 |
| Demo oturumu ve geri test seçilen analiz ufkunu ve strateji profilini saklar; `aktif_demo_izle` bunları keşif tablosuna kopyalar, arka plan servisi her hesabı kendi stratejisiyle işler. İz süren stop için en yüksek kapanış, hedef satışı yapıldı bayrağı ve günlük hedef durumu `islem_durumlari.durum` içinde saklanır | `20261207211312_StratejiSecimi`, `IslemDeposu` | PRJ-0004 T27 |
| BIST 100 filtresi ve gece taşıma seçimi oturumda ve geri testte saklanır, tetikleyiciyle keşif tablosuna kopyalanır (göçte mevcut satırlar filtre açık, gece taşıma kapalı); taşınan pozisyonun gece sayısı `islem_durumlari.durum` içinde (`tasinanGun`) | `20261207215337_BistFiltresiGeceTasima`, `IslemDeposu` | PRJ-0004 T28, K-037 |
| Ekrandan seçilen modüller oturumda ve geri testte metin olarak saklanır (`moduller`, `ModulKodu`), tetikleyiciyle keşif tablosuna kopyalanır; null seçim yok demektir (Worker ayarı), çözülemeyen metin tüm modüller kapalı sayılır. Üst üste zarar sayısı `islem_durumlari.durum` içinde (`bugunArdisikZarar`) | `20261225233000_ModulSecimi`, `IslemDeposu` | PRJ-0004 T33 |

## Bilinen notlar

- `islemler.uyari_id` yabancı anahtar değildir: uyarılar ortak tablodadır ve işlem kaydı uyarıdan bağımsız saklanır. Tetikleyen
  uyarıyı göstermek için yalnız kimlik tutulur.
- `islem_durumlari.durum` jsonb biçimi `Depolar/IslemDeposu.cs` içindeki `DurumBelgesi` ile yazılır; yeni alan eklemek geriye uyumludur
  (eksik alan varsayılanı alır).
- `uyarilar` ve `formasyon_tespitleri` saklama süresi tanımlı değil; büyüme izlenmeli (henüz karar yok).
