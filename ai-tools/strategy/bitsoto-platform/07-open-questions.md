---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: b54d86e
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Açık Sorular ve Kararlar

Kullanıcı kararı bekleyen soruların tek kaynağı bu dosyadır. Yanıtlanan soru "Kararlar" tablosuna taşınır; ilgili strateji, kural ve bilgi dosyaları aynı işte güncellenir.

## Açık sorular

| ID | Soru | Neyi engelliyor | Durum |
|---|---|---|---|
| Q-001 | Aracı kurumun adı ve API belgesi (emir, pozisyon sorgu, istemci emir kimliği, bekleyen stop, komisyon, gerçek zamanlı veri) | G-10, R-09, yol haritası 8–9 | Kısmen yanıtlandı (2026-11-29): kurum ve API belli; ad ve belge bekleniyor |
| Q-006 | Bot (Worker) seans boyunca nerede çalışacak: kendi bilgisayar mı, VPS mi? | Yol haritası 6 (Worker kurulumu) | Ertelendi (kullanıcı, 2026-11-29); kod iki ortamda da çalışacak biçimde yazılır |
| Q-011 | Ürün olarak başkalarına sunulacaksa yasal çerçeve (SPK, aracı kurum sözleşmeleri, kişisel veri) ve çok kullanıcılı güvenlik gereksinimleri neler? | Yalnız "ürün" aşaması; ilk sürümü engellemez | Yeni (K-013'ten doğdu) |

## Kararlar

| ID | Tarih | Karar | Kaynak |
|---|---|---|---|
| K-001 | 2026-11-29 | Teknoloji: .NET (Core) ile devam; güncel sürüm .NET 10. Veritabanı PostgreSQL 17, panel Blazor | Kullanıcı, analiz dokümanı |
| K-002 | 2026-11-29 | Tüm geliştirme `C:\Özel Projeler\BitsOtoTrade` klasöründe | Kullanıcı |
| K-003 | 2026-11-29 | Geliştirme yerelde; merge ve push yalnız kullanıcının açık isteğiyle. Varsayılan kapanış commit-only | Kullanıcı |
| K-004 | 2026-11-29 | ai-tools yapısı "AI Tools Kurulum Rehberi"ne göre, BitsOtoTrade'e uyarlanarak kurulur; Aşama 7 (çok oturum) kurulmaz | Kullanıcı |
| K-005 | 2026-11-29 | Önceki Bitsbot kodu kullanılmaz; proje sıfırdan | Kullanıcı ("tüm yapılanları unut") |
| K-006 | 2026-11-29 | Q-003: Risk varsayılanları olduğu gibi onaylandı: işlemde %70, günlük hedef +%5, koruma −%0,5, kâr kilidi %1 (zirveden en fazla %1 geri verme), stop %1, en fazla 3 pozisyon, asgari güven 0,50. Hedef/koruma arasındaki 10 kat fark bilinçli. Değerler yine hesap başına ayar olarak durur | Kullanıcı |
| K-007 | 2026-11-29 | Q-007: Kod şimdilik yalnız yerelde. Teslim `.patch` + `git am` ile sürer; GitHub'a gönderimi kullanıcı daha sonra kendisi yapacak | Kullanıcı |
| K-008 | 2026-11-29 | Q-002: Demo önce yapay veriyle (yol haritası 1–7); gerçek veri 8. aşamada bağlanır | Kullanıcı |
| K-009 | 2026-11-29 | Q-004: Formasyon listesi 11: al yönlü çekiç, yutan boğa, sabah yıldızı, ikili dip, direnç kırılımı, ters omuz-baş-omuz, boğa bayrağı, yükselen üçgen kırılımı; sat yönlü (yalnız kapatma) yutan ayı, ikili tepe, akşam yıldızı | Kullanıcı |
| K-010 | 2026-11-29 | Q-005: Varsayılan hisse evreni BIST 100 (hesap başına değiştirilebilir). Düşük likiditeli hisselerde kayma riski ölçülür | Kullanıcı |
| K-011 | 2026-11-29 | Q-008: Bildirim kanalı e-posta (SMTP); SMTP kimliği şifreli kasada | Kullanıcı |
| K-012 | 2026-11-29 | Q-009: Canlıya geçiş ölçütü: gerçek veriyle en az 20 işlem günü Demo, sıfır koruma çizgisi ihlali, yazılım hatası yok; kâr şartı yok. Başlangıç tutarı canlı aşamada belirlenir | Kullanıcı |
| K-013 | 2026-11-29 | Q-010: Uzun vadede ürün hedefi var. İlk sürüm tek kullanıcı; mimari çok hesaplı kalır. Ürünleşme öncesi yasal ve güvenlik analizi (Q-011) | Kullanıcı |
