---
source_paths:
  - ai-tools/knowledge/glossary.md
  - ai-tools/rules/trading-domain-rules.md
  - ai-tools/strategy/bitsoto-platform/07-open-questions.md
owner: product-owner
last_verified_commit: 145932f
last_verified_at: 2026-11-30
staleness_policy: update-when-source-path-changes
---

# Bilgi Boşlukları

Doğrulanmamış teknik ya da alan bilgisi. Kullanıcı kararı bekleyen sorular burada değil,
[07-open-questions.md](../strategy/bitsoto-platform/07-open-questions.md) dosyasındadır; boşluk bir karara bağlıysa ilgili `Q-` numarası yazılır.
Kapanan boşluk ilgili bilgi sayfasına taşınır ve buradan silinir.

| ID | Konu | Tür | Etkilediği | Bağlı karar | Nasıl kapanır |
|---|---|---|---|---|---|
| GAP-001 | Formasyon ve gösterge eşikleri (fitil oranı, tolerans, hacim katı, puan ağırlıkları) gerçek veriyle ayarlanmadı | Gap | G-04, G-06 | K-016, K-023 | Gerçek veriyle Demo ve uyarı başarısı raporu (G-19) |
| GAP-003 | Tatil, Ramazan/Kurban bayramı ve yarım gün (arife) tarihleri | Gap | G-16 | — | Her yıl Borsa İstanbul duyurusundan |
| GAP-004 | Veri kaynağının tedbir, pazar, devre kesici ve sıra durumu bilgisini verip vermediği; aracı kurumun brüt takas payında gün içi satışa izni | Doğrulama İhtiyacı | G-16, R-10 | Q-001 | Aracı kurum belgesi |
| GAP-005 | Aracı kurumun veri ve emir API davranışı (gerçek zamanlı/gecikmeli, düzeltilmiş fiyat, tedbir bilgisi, kısmi gerçekleşme, bekleyen stop, hız sınırı) | Doğrulama İhtiyacı | G-13–G-15, G-18 | Q-001 | Seçilen kurumun belgesinden |
| GAP-006 | Komisyon oranı ve kayma payı gerçek değeri | Gap | R-08 | Q-001 | Aracı kurum tarifesi ve Demo ölçümü |
| GAP-007 | Mum kapanışında kontrol nedeniyle kayıp sınırı ve koruma çizgisinden sarkma miktarı | Doğrulama İhtiyacı | R-03–R-05 | — | Demo ölçümü; uçtan uca testte raporlanır |
| GAP-008 | Makine kaybında 2FA geri dönüşü: Data Protection anahtarları Windows DPAPI ile kullanıcıya/makineye bağlı; başka makinede çözülemez ve 2FA yeniden kurma aracı yok (PRJ-0004 T18) | Gap | G-17 | — | Karar: sertifikayla koruma (`ProtectKeysWithCertificate`) ya da sistem sahibi için 2FA sıfırlama aracı; ayrı onaylı iş |
