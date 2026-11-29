---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: b54d86e
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Yetenek Haritası

Analiz dokümanındaki gereksinimlerin tek satırlık özeti. Ayrıntı ve gerekçe analiz dokümanındadır; task'lar bu numaralara bağlanır.
Durum: `planlandı` · `yapılıyor` · `tamam` · `bekliyor (Q-xxx)`.

## İşlevsel (G)

| No | Yetenek | Öncelik | Durum |
|---|---|---|---|
| G-01 | 11 formasyon (K-009). Al: çekiç, yutan boğa, sabah yıldızı, ikili dip, direnç kırılımı, ters omuz-baş-omuz, boğa bayrağı, yükselen üçgen kırılımı. Sat (yalnız kapatma): yutan ayı, ikili tepe, akşam yıldızı | Zorunlu | planlandı |
| G-02 | Her formasyon tespiti grafik noktalarıyla kaydedilir | Zorunlu | planlandı |
| G-03 | Alım emri tetikleyen formasyonun kimliğini taşır | Zorunlu | planlandı |
| G-04 | 5 dakikalık mum; karar mum kapanınca | Zorunlu | planlandı |
| G-05 | Seans 10:00–18:00, 17:30 yeni alım sonu, 17:50 kapatma, gece pozisyon yok | Zorunlu | planlandı |
| G-06 | Tatil ve yarım gün takvimi | Zorunlu | planlandı |
| G-07 | Emir göndermeden önce kayıt; benzersiz istemci emir kimliği | Zorunlu | planlandı |
| G-08 | Kısmi gerçekleşme ve emir reddi | Zorunlu | planlandı |
| G-09 | Demo hesap: sanal aracı kurum | Zorunlu | planlandı |
| G-10 | Canlı hesap: gerçek aracı kurum API'si, aynı motor | Zorunlu (kurum seçilince) | bekliyor (Q-001) |
| G-11 | Açılışta mutabakat; farkta yeni alım kilidi | Zorunlu | planlandı |
| G-12 | Çok hesap, birbirinden yalıtılmış; biri hata verirse yalnız o durur | Zorunlu | planlandı |
| G-13 | Web paneli: hesaplar, durum, pozisyonlar, işlemler, formasyon grafiği, istatistik, risk olayları | Zorunlu | planlandı |
| G-14 | Panelden hesap açma, ayar, durdurma, kilit kaldırma | Zorunlu | planlandı |
| G-15 | Login ve iki adımlı doğrulama | Zorunlu (internete açılmadan önce) | planlandı |
| G-16 | Geçmiş veriyle geriye dönük test | İstenen | planlandı (gerçek veri aşaması, K-008) |
| G-17 | Bildirim: e-posta (K-011) | İstenen | planlandı |

## Risk (R)

| No | Kural | Durum |
|---|---|---|
| R-01 | İşleme ayrılan sermaye sınırı | planlandı (K-006) |
| R-02 | Günlük hedef; ulaşılınca gün biter | planlandı (K-006) |
| R-03 | Ana para koruma çizgisi | planlandı (K-006) |
| R-04 | Tüm pozisyonlar stop olsa bile R-03 aşılmayacak büyüklük | planlandı |
| R-05 | Kâr kilidi; çizgi yalnız yukarı | planlandı (K-006) |
| R-06 | Zarar durdur; aynı gün tekrar giriş yok | planlandı (K-006) |
| R-07 | Azami açık pozisyon | planlandı (K-006) |
| R-08 | Asgari formasyon güveni | planlandı (K-006) |
| R-09 | Komisyon ve kayma payı | bekliyor (Q-001) |
| R-10 | Yeniden başlatmada gün durumu korunur | planlandı |

Varsayılan değerler K-006 ile onaylandı; R-09 gerçek komisyon oranı aracı kurum belgesini bekler.

## İşlevsel olmayan (N)

| No | Alan | Gereksinim | Durum |
|---|---|---|---|
| N-01 | Güvenilirlik | Yeniden başlatmada kaldığı yerden; geçmiş mumla işlem yok | planlandı |
| N-02 | Güvenilirlik | Bağlantı koparsa yeni alım durur, yeniden bağlanılır | planlandı |
| N-03 | Güvenlik | Sırlar şifreli; anahtar veritabanı dışında; log'da sır yok | planlandı |
| N-04 | Güvenlik | Veritabanı seviyesinde hesap yalıtımı | planlandı |
| N-05 | Güvenlik | Panel girişi; dışa açılacaksa HTTPS + 2FA | planlandı |
| N-06 | İzlenebilirlik | Her karar gerekçesiyle kayıtlı | planlandı |
| N-07 | İzlenebilirlik | Yapılandırılmış log, 90 gün | planlandı |
| N-08 | Performans | Bir mum paketi tüm hesaplar için < 5 sn | planlandı |
| N-09 | Test edilebilirlik | Saat ve veri dışarıdan; bir gün saniyeler içinde test | planlandı |
| N-10 | Kalite | CI; her risk kuralı testle korunur | planlandı |
| N-11 | Ortam | Geliştirme Windows'ta `C:\Özel Projeler\BitsOtoTrade`; botun çalışacağı yer Q-006 | planlandı |
