---
source_paths:
  - ai-tools/knowledge/glossary.md
  - ai-tools/rules/trading-domain-rules.md
  - ai-tools/strategy/bitsoto-platform/07-open-questions.md
owner: product-owner
last_verified_commit: 3c8f0d4
last_verified_at: 2026-11-29
staleness_policy: update-when-source-path-changes
---

# Bilgi Boşlukları

Doğrulanmamış teknik ya da alan bilgisi. Kullanıcı kararı bekleyen sorular burada değil,
[07-open-questions.md](../strategy/bitsoto-platform/07-open-questions.md) dosyasındadır; boşluk bir karara bağlıysa ilgili `Q-` numarası yazılır.
Kapanan boşluk ilgili bilgi sayfasına taşınır ve buradan silinir.

| ID | Konu | Tür | Etkilediği | Bağlı karar | Nasıl kapanır |
|---|---|---|---|---|---|
| GAP-001 | Formasyon ve gösterge eşikleri (fitil oranı, tolerans, hacim katı, puan ağırlıkları) gerçek veriyle ayarlanmadı | Gap | G-04, G-06 | K-016, K-023 | Gerçek veriyle Demo ve uyarı başarısı raporu (G-19) |
| GAP-002 | Seans saatleri (açılış/kapanış seansı, sürekli işlem) ve pay fiyat limitleri | Doğrulama İhtiyacı | G-16 | — | Borsa İstanbul resmi kaynağı (PRJ-0002 T07) |
| GAP-003 | Tatil, Ramazan/Kurban bayramı ve yarım gün (arife) tarihleri | Gap | G-16 | — | Her yıl Borsa İstanbul duyurusundan |
| GAP-004 | Fiyat adımı tablosu ve tedbir türleri (brüt takas, tek fiyat, kredili işlem yasağı) | Doğrulama İhtiyacı | G-16, R-14 | — | Borsa İstanbul resmi kaynağı |
| GAP-005 | Aracı kurumun veri ve emir API davranışı (gerçek zamanlı/gecikmeli, düzeltilmiş fiyat, tedbir bilgisi, kısmi gerçekleşme, bekleyen stop, hız sınırı) | Doğrulama İhtiyacı | G-13–G-15, G-18 | Q-001 | Seçilen kurumun belgesinden |
| GAP-006 | Komisyon oranı ve kayma payı gerçek değeri | Gap | R-08 | Q-001 | Aracı kurum tarifesi ve Demo ölçümü |
| GAP-007 | Mum kapanışında kontrol nedeniyle kayıp sınırı ve koruma çizgisinden sarkma miktarı | Doğrulama İhtiyacı | R-03–R-05 | — | Demo ölçümü; uçtan uca testte raporlanır |
