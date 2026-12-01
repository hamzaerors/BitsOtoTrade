# PRJ-0004 Kapanış Makbuzu (T21)

Tarih: 2026-12-01 · Dal: `gelistirme` · Uzak: `origin/gelistirme` · `main`e birleştirme yapılmadı (yalnız açık onayla, kırmızı çizgi 5).

## Durum

- Bu makbuzdan önceki son commit: `db44444`; `origin/main` üzerinde `gelistirme`'de 53 commit.
- Kendi bilgisayarınızda: `git fetch origin && git checkout gelistirme && git pull`; ardından test veritabanı kurulumu (KURULUM.md 4. adım).
- Şema: 7 yeni migration (GunlukSonuclar, AbonelikKullaniciBasina, KullaniciAyarlari, UygulamaYetkileriDaralt, SemaSurumuOkuma,
  SistemSahipleri, Oturumlar). Canlı veritabanında `dotnet ef database update` gerekir; Worker eski şemayla başlamaz.

## Doğrulama (bu ortamda, PostgreSQL 16)

| Kontrol | Sonuç |
|---|---|
| Release derlemesi (uyarılar hata) | 0 uyarı, 0 hata |
| Birim testleri | 363 geçti, 0 başarısız, 0 atlandı |
| Entegrasyon testleri (`bitsoto_test`) | 101 geçti, 0 başarısız, 0 atlandı |
| Sıfırdan kurulan veritabanında entegrasyon | geçti (T15'te 98, T13'te 89 test) |
| GitHub CI (`.github/workflows/ci.yml`) | son 6 gönderimde başarılı (derle-test + docker) |
| Zafiyetli paket taraması | açık yok |
| Kırmızı çizgi taraması, ai-tools doğrulayıcı, bilgi tabanı denetimi | 0 hata, 0 uyarı |
| Kapsam (migration hariç satır) | %93,2 (T15 ölçümü) |
| Docker compose (T17) | burada derlendi ve çalıştırıldı; tarayıcıyla kurulum → giriş → Demo → çıkış |
| Kurtarma tatbikatı (T18) | ayrı kümede PITR: hedef ana 2,1 sn, arşiv sonuna 2,7 sn |

Kritik kuralların testleri mutasyonla denendi (kural bozulunca test düştü): açık risk tavanı, durdurma seçenekleri, uyarı filtresi
(bildirim ve veritabanı), oturum iptali (istek denetimi ve yenileme), sözleşme testi (istemci yolu, şema alanı), CSV koruması.

## Görevler

| Görev | Durum |
|---|---|
| T01–T08 | Kullanıcı onaylı |
| T09–T20 | Tamamlandı, doğrulandı; kullanıcı onayı bekliyor |
| T21 | Bu makbuz; kullanıcı onayı bekliyor |

## Kod incelemesinde ve doğrulamada bulunup düzeltilenler

- Varsayılan veritabanı yetkisi keşif/sayaç tablolarına yazma, ayar geçmişine silme veriyordu (T11, UygulamaYetkileriDaralt).
- Uygulama rolü migration geçmişini okuyamıyordu; hazırlık denetimi yanlış "bağlantı yok" diyordu (T12).
- Ekrandaki "analiz gecikmede" bandı seans açılışında yanlış uyarı veriyordu (T13, ortak gecikme kuralı).
- Kapsam aracı Infrastructure'ı ölçemiyordu (T15, coverlet 10.0.1).
- Ters vekil arkasında giriş hız sınırı tek IP'ye düşüyordu (T17, GuvenilenVekiller).

## Açık kalanlar

- GAP-008: başka makineye geri yüklemede 2FA anahtarları (DPAPI) çözülemez; karar sizde (sertifikayla koruma ya da 2FA sıfırlama aracı).
- Windows Görev Zamanlayıcı kaydı (`gorev-kaydet.ps1`) burada çalıştırılamadı; yalnız sözdizimi denetlendi.
- GitHub'da ilk CI çalışması doğrulandı; dal koruması (CI geçmeden birleştirme yok) GitHub ayarlarından sizin açmanız gerekir.
- PRJ-0005: mobil/web paralellik raporu, Matriks MQTT veri adaptörü, çoklu aracı kurum altyapısı (API anahtarları sonra).

## Sizin kabul kontrolünüz

KURULUM.md 7. adım (10 madde; yeni: sağlık ucu, hatalı ayarla açılmama). Ek olarak: Ayarlar ekranında uyarı filtresi, Profil'de
"Tüm cihazlardan çıkış", Demo'da performans ve CSV indirme, koyu tema, isteğe bağlı `docker compose` (README "Docker ile çalıştırma").
