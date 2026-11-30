# PRJ-0003 Kod İncelemesi (onay öncesi)

Tarih: 2026-11-30 · Kapsam: `origin/main..gelistirme`, ürün kodu (`src/`, `tests/`, `ops/`) · Akış: `bitsoto-code-review`
Sıra: para ve emir güvenliği → veri yalıtımı ve sırlar → doğruluk → yeniden başlatma → katman kuralları → testler.

## Bulgular ve durumları

| # | Önem | Bulgu | Durum |
|---|---|---|---|
| 1 | Kritik | Demo'da elde ya da emirde olan pay izleme listesinden çıkarılınca analiz akışı o payı bırakıyor; stop (R-10), emir iptali (R-14) ve gün sonu kapatma çalışmıyor, pozisyon gece kalıyor | Düzeltildi: çıkarma 409 ile reddedilir. Test: `Demoda_elde_ya_da_emirde_olan_pay_izleme_listesinden_cikarilamaz` |
| 2 | Uyarı | Bir Demo hesabının hatası, o mumda sıradaki hesapların işlenmesini engelliyor | Düzeltildi: hata hesap başına yakalanır, sayılır, loglanır. Test: `Bir_hesabin_hatasi_diger_hesaplarin_islenmesini_engellemez` |
| 3 | Uyarı | "Eldeki paylar" önbelleği, geri alınan kayıt durumuyla güncelleniyordu | Düzeltildi: yalnız başarılı kayıttan sonra; hatada önbellek düşer. Test: `Kayit_geri_alinirsa_izlenmeyen_eldeki_pay_sonraki_mumda_yine_islenir` |
| 4 | Uyarı | Limit fiyatı kapanışın %0,2 üstünde olabildiği için stop mesafesi %3,19'a çıkabiliyordu (R-10 en fazla %3) | Düzeltildi: stop limit fiyatından en çok %3 uzakta olacak biçimde yukarı çekilir. Test: `R10_stop_limit_fiyatindan_en_fazla_yuzde_3_uzakta` |
| 5 | Uyarı | Log dosyası yazılamazsa (kilit, disk dolu) log çağrısı istisna fırlatıp asıl işi durduruyordu | Düzeltildi: hata yutulur ve sayılır, satır konsola düşer; dosya paylaşımlı açılır. Ek: Türkçe karakterler kaçış dizisine çevrilmiyor. Test: `Log_dosyasi_yazilamazsa_istisna_firlatmaz_satir_sayilir` |
| 6 | Uyarı | Aynı 2FA kodu ~90 sn içinde ikinci kez kullanılabiliyordu (RFC 6238 §5.2) | Düzeltildi: son kabul edilen adım saklanır (`kullanicilar.son_totp_adimi`, migration `TotpTekrarKorumasi`); koşullu tek güncelleme. Test: `Ayni_2fa_kodu_ikinci_kez_kullanilamaz` |
| 7 | Bilgi | "Demo başladı/bitti" olayları `ParaHareketi`/`GunSonuKapatma` türüyle yazılıyordu | Düzeltildi: `DemoBasladi`, `DemoBitti` türleri |
| 8 | Bilgi | Para çekme yatırım tutarını eksiye indirebiliyordu | Düzeltildi: 1.000 ₺ altına inemez. Test: `R15_cekme_yatirim_tutarini_alt_sinirin_altina_indiremez` |
| 9 | Bilgi | R-04 sonrası yeniden başlatma aynı gün alım açmıyor (ertesi gün) | Açık: temkinli davranış; ekranda belirtilmesi önerilir |
| 10 | Bilgi | İzlemeden çıkarılan payın süresi dolmamış uyarısı hiç sonuçlanmayabilir | Açık |
| 11 | Bilgi | Mobil yenileme belirteci çıkışta iptal edilmiyor; çerez HTTPS'e zorlanmıyor (`SameAsRequest`); tarayıcı aboneliği adresi kısıtsız | Açık: çok kullanıcıya ve uzak sunucuya geçmeden ele alınmalı |
| 12 | Bilgi | Canlı uyarı grubu bağlantı anında kuruluyor; izleme listesi değişince sayfa yenilenmeli | Açık |
| 13 | Bilgi | Yarım gün uçtan uca testinde AL uyarısı çıkmadı; 12:00 sınırı birim testinde sınanıyor | Açık |

## Kanıt

- Her düzeltme için mutasyon kontrolü yapıldı: düzeltme geri alınınca ilgili test başarısız oldu (6/6), sonra kod yedekten geri yüklendi.
- Testler: birim 309, entegrasyon 51 geçti; 0 başarısız, 0 atlandı. `dotnet list package --vulnerable`: açık yok.
- Sorun bulunmayanlar: risk kapısı atlanmıyor; koruma çizgisi aşağı inmiyor; açığa satış yok; emir ve gerçekleşme satır kilitli tek
  işlemde yazılıyor; gerçek hesap API'den açılmıyor; yeni tabloların hepsinde ENABLE + FORCE RLS; BYPASSRLS yok; ham SQL yok
  (parametreli); kodda ve loglarda sır yok; Domain/Application'da sistem saati yok; devre dışı bırakılmış test yok.
