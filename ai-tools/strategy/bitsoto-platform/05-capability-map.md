---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: 3c8f0d4
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Yetenek Haritası

Analiz dokümanındaki gereksinimlerin tek satırlık özeti; numaralar dokümanla aynıdır. Ayrıntı ve gerekçe analiz dokümanındadır; task'lar bu numaralara bağlanır.
Durum: `planlandı` · `yapılıyor` · `tamam` · `bekliyor (Q-xxx)`.

## İşlevsel (G)

| No | Yetenek | Faz | Durum |
|---|---|---|---|
| G-01 | İzleme listesi kullanıcıca belirlenir (en fazla 50 hisse) | 1 | planlandı |
| G-02 | Üç zaman dilimi: 5 dk, 1 saat, 1 gün; karar mum kapanınca | 1 | planlandı |
| G-03 | Göstergeler: EMA 50/100/200 (günlük ve periyot bazlı, ayar), RSI 14 (70/30), MACD 12-26-9, hacim | 1 | planlandı |
| G-04 | 11 formasyon. Al: çekiç, yutan boğa, sabah yıldızı, ikili dip, direnç kırılımı, ters omuz-baş-omuz, boğa bayrağı, yükselen üçgen kırılımı. Sat: yutan ayı, ikili tepe, akşam yıldızı | 1 | planlandı |
| G-05 | Hissenin genel teknik durum özeti | 1 | planlandı |
| G-06 | Puanlı al/sat uyarısı; hisse, dilim, yön, gerekçe, zamanla kaydedilir | 1 | planlandı |
| G-07 | Uyarı ekranda; tarayıcı bildirimi, e-posta, SMS profilden isteğe bağlı | 1 | planlandı (SMS: bekliyor Q-012) |
| G-08 | Grafik: mumlar, göstergeler, formasyon noktaları, uyarı işaretleri | 1 | planlandı |
| G-09 | Demo: kullanıcı sanal tutar girer; otomatik işlem kuralları sanal parayla, gerçek veriyle | 1 | planlandı |
| G-10 | Demo süresi son kullanıcıya en fazla 7 gün; sistem sahibine sınır yok | 1 | planlandı |
| G-11 | Demo ve gerçek ayrı, etiketli; aynı anda çalışabilir; Demo uyarıları yalnız ekranda | 1 | planlandı |
| G-12 | Hisse bazında işlem takibi | 1 (Demo), 2 | planlandı |
| G-13 | Aracı kurum bağlantısı ve otomatik emir; Demo ile aynı motor | 2 | bekliyor (Q-001) |
| G-14 | Emir öncesi kayıt, benzersiz istemci emir kimliği; kısmi gerçekleşme ve red | 2 | bekliyor (Q-001) |
| G-15 | Açılışta mutabakat; farkta yeni alım kilidi | 2 | bekliyor (Q-001) |
| G-16 | Seans, tatil takvimi, fiyat limitleri, tedbirli hisse ve likidite filtreleri | 1 (Demo), 2 | planlandı |
| G-17 | Giriş ve iki adımlı doğrulama | İnternete açılmadan önce | planlandı |
| G-18 | Geçmiş veriyle geriye dönük test | İstenen | bekliyor (Q-001) |
| G-19 | Uyarı başarısı raporu (isabet, ortalama getiri, beklenen değer) | 1 | planlandı |

## Risk (R)

Otomatik işlemde geçerlidir (Demo ve 2. faz). Değerler ayardır.

| No | Kural | Değer | Durum |
|---|---|---|---|
| R-01 | Yatırım tutarı | Kullanıcı belirler | planlandı |
| R-02 | Hisse bazında alım oranı | Kullanıcı belirler | planlandı |
| R-03 | Günlük kayıp sınırı | Gün başı tutarın %5'i | planlandı |
| R-04 | Toplam kayıp sınırı | Zirvenin %15'i; satılır, bot durur | planlandı |
| R-05 | Kâr koruma | %3 eşik, zirve − 1 puan | planlandı |
| R-06 | Kâr hedefi | %3–5; %5'te yarısı satılır | planlandı |
| R-07 | Yön | Yalnız alım; açığa satış yok | planlandı |
| R-08 | Komisyon ve kayma | Binde 1 komisyon + %5 BSMV + yüz binde 2,5 borsa payı; alışta 1 fiyat adımı kayma (K-037); aracı kurum tarifesiyle güncellenir | planlandı (tarife Q-001) |
| R-09 | Yeniden başlatmada durum korunur | — | planlandı |
| R-10 | Pozisyon stopu | Giriş − 1,5 × ATR(14, 5 dk); %1–%3; başaşa çekme | planlandı |
| R-11 | Pozisyon büyüklüğü | İşlem başı risk %1; alım oranıyla küçüğü | planlandı |
| R-12 | Yoğunlaşma | En fazla 4 pozisyon | planlandı |
| R-13 | İşlem sıklığı | Günde en fazla 10 alım | planlandı |
| R-14 | Emir tipi | Limit alım, son fiyat + en fazla %0,2; 2 mum sonra iptal | planlandı |
| R-15 | Para ekleme/çekme | Zirve ve gün başı aynı miktarda düzeltilir | planlandı |

## İşlevsel olmayan (N)

| No | Alan | Gereksinim | Durum |
|---|---|---|---|
| N-01 | Mimari | SOLID; kullanıcı, hesap, izleme listesi, ayar, Demo ayrı kavramlar | planlandı |
| N-02 | Genişletilebilirlik | Veri kaynağı, aracı kurum, bildirim kanalı, gösterge, formasyon değiştirilebilir | planlandı |
| N-03 | Güvenilirlik | Yeniden başlatmada kaldığı yerden; geçmiş mumla işlem yok | planlandı |
| N-04 | Güvenilirlik | Bağlantı koparsa yeni uyarı/alım durur, yeniden bağlanılır | planlandı |
| N-05 | Güvenlik | Sırlar şifreli; anahtar veritabanı dışında; log'da sır yok | planlandı |
| N-06 | Güvenlik | Veritabanı seviyesinde kullanıcı/hesap yalıtımı | planlandı |
| N-07 | Bildirim | Tekrar engeli; SMS maliyeti sınırlı | planlandı |
| N-08 | İzlenebilirlik | Her uyarı ve işlem kararı gerekçesiyle kayıtlı | planlandı |
| N-09 | İzlenebilirlik | Yapılandırılmış log, en az 90 gün | planlandı |
| N-10 | Performans | Bir mum paketi kapanıştan sonra 5 sn içinde analiz | planlandı |
| N-11 | Test edilebilirlik | Saat ve veri dışarıdan; bir gün saniyeler içinde test | planlandı |
| N-13 | Çok istemci | Tüm işlevler sürümlü HTTP API ve gerçek zamanlı hub üzerinden; web ve mobil aynı API (K-025) | planlandı |
| N-12 | Ortam | Geliştirme `C:\Özel Projeler\BitsOtoTrade`; çalışma yeri sonra (Q-006) | planlandı |
