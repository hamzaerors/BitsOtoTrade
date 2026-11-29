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

| ID | Soru | Neyi engelliyor | Analiz bölümü |
|---|---|---|---|
| Q-001 | Hangi aracı kurum; bireysel API erişimi var mı (emir, pozisyon sorgu, istemci emir kimliği, bekleyen stop, komisyon)? | G-10, R-09, canlı aşama | Veri kaynakları ve aracı kurum |
| Q-002 | Demo için gerçek zamanlı BIST verisi kaynağı var mı, yoksa ilk aşamada yapay veri yeterli mi? | Formasyon eşik ayarı, G-16 | Veri kaynakları |
| Q-003 | Risk varsayılanları (R-01–R-08) onaylı mı? Özellikle %5 hedef ile %0,5 koruma arasındaki 10 kat fark bilinçli mi? | Varsayılan değerler (kural yazımı değil) | Risk ve para yönetimi |
| Q-004 | Yedi formasyon yeterli mi; eklenecek ya da çıkarılacak var mı? | G-01 | İşlevsel gereksinimler |
| Q-005 | Hisse evreni: sabit liste mi, BIST 30 mu, BIST 100 mü? | Varsayılan hesap ayarı, veri hacmi | Açık sorular |
| Q-006 | Çalışma ortamı: bot yalnız kendi Windows bilgisayarında mı çalışacak, yoksa başta VPS mi? (Geliştirme klasörü kararlaştırıldı: K-002) | Worker kurulum aşaması | Açık sorular |
| Q-007 | Repo GitHub'da bir depoya bağlanacak mı; bağlanacaksa hangisine? | Teslim akışı (şimdilik yama dosyası) | Açık sorular |
| Q-008 | Bildirim kanalı: Telegram, e-posta ya da yok? | G-17 | Açık sorular |
| Q-009 | Canlıya geçiş ölçütü: Demo'da kaç gün, hangi sonuç, hangi başlangıç tutarı? | Canlı aşama | Açık sorular |
| Q-010 | Uzun vadeli vizyon: hep tek kullanıcı mı; ileride başkalarına açılacak mı? | `02-vision.md` | — |

## Kararlar

| ID | Tarih | Karar | Kaynak |
|---|---|---|---|
| K-001 | 2026-11-29 | Teknoloji: .NET (Core) ile devam; güncel sürüm .NET 10. Veritabanı PostgreSQL 17, panel Blazor | Kullanıcı, analiz dokümanı |
| K-002 | 2026-11-29 | Tüm geliştirme `C:\Özel Projeler\BitsOtoTrade` klasöründe | Kullanıcı |
| K-003 | 2026-11-29 | Geliştirme yerelde; merge ve push yalnız kullanıcının açık isteğiyle. Varsayılan kapanış commit-only | Kullanıcı |
| K-004 | 2026-11-29 | ai-tools yapısı "AI Tools Kurulum Rehberi"ne göre, BitsOtoTrade'e uyarlanarak kurulur; Aşama 7 (çok oturum) kurulmaz | Kullanıcı |
| K-005 | 2026-11-29 | Önceki Bitsbot kodu kullanılmaz; proje sıfırdan | Kullanıcı ("tüm yapılanları unut") |
