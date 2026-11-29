---
source_paths:
  - ai-tools/knowledge/glossary.md
  - ai-tools/rules/trading-domain-rules.md
  - ai-tools/strategy/bitsoto-platform/07-open-questions.md
owner: product-owner
last_verified_commit: b54d86e
last_verified_at: 2026-11-29
staleness_policy: update-when-source-path-changes
---

# Bilgi Boşlukları

Doğrulanmamış teknik ya da alan bilgisi. Kullanıcı kararı bekleyen sorular burada değil,
[07-open-questions.md](../strategy/bitsoto-platform/07-open-questions.md) dosyasındadır; boşluk bir karara bağlıysa ilgili `Q-` numarası yazılır.
Kapanan boşluk ilgili bilgi sayfasına taşınır ve buradan silinir.

| ID | Konu | Tür | Etkilediği | Bağlı karar | Nasıl kapanır |
|---|---|---|---|---|---|
| GAP-001 | Formasyon eşikleri (fitil oranı, tolerans, hacim katı; bayrak, üçgen, omuz-baş-omuz geometrisi) gerçek veriyle ayarlanmadı | Gap | Patterns, G-01 | K-008, K-009 | Gerçek veriyle Demo ölçümü (yol haritası 8) |
| GAP-002 | Ramazan ve Kurban bayramı ile yarım gün (arife) tarihleri | Gap | Seans takvimi, G-06 | — | Her yıl Borsa İstanbul duyurusundan doğrulanır |
| GAP-003 | Aracı kurumun emir/pozisyon API davranışı (kısmi gerçekleşme bildirimi, bekleyen stop, hız sınırı) | Doğrulama İhtiyacı | G-08, G-11, R-03 | Q-001 | Seçilen kurumun belgesinden |
| GAP-004 | Mum kapanışında kontrol nedeniyle koruma çizgisinden sarkma miktarı | Doğrulama İhtiyacı | R-03 | — | Demo ölçümü; uçtan uca testte raporlanır |
| GAP-005 | Komisyon oranı ve kayma payı gerçek değeri; BIST 100'ün düşük likiditeli hisselerinde kayma | Gap | R-09 | Q-001, K-010 | Aracı kurum tarifesi ve Demo ölçümü |
