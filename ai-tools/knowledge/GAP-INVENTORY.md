---
source_paths:
  - ai-tools/knowledge/glossary.md
  - ai-tools/rules/trading-domain-rules.md
  - ai-tools/strategy/bitsoto-platform/07-open-questions.md
owner: product-owner
last_verified_commit: 7b35f07
last_verified_at: 2026-12-07
staleness_policy: update-when-source-path-changes
---

# Bilgi Boşlukları

Doğrulanmamış teknik ya da alan bilgisi. Kullanıcı kararı bekleyen sorular burada değil,
[07-open-questions.md](../strategy/bitsoto-platform/07-open-questions.md) dosyasındadır; boşluk bir karara bağlıysa ilgili `Q-` numarası yazılır.
Kapanan boşluk ilgili bilgi sayfasına taşınır ve buradan silinir.

| ID | Konu | Tür | Etkilediği | Bağlı karar | Nasıl kapanır |
|---|---|---|---|---|---|
| GAP-001 | Formasyon ve gösterge eşikleri (fitil oranı, tolerans, hacim katı, puan ağırlıkları; T31 ve T33 modülleri: rejim eşikleri, ADX, hacim katı, zarar freni sayısı, maliyet sınırı) gerçek veriyle ayarlanmadı | Gap | G-04, G-06 | K-016, K-023 | Gerçek veriyle Demo ve uyarı başarısı raporu (G-19) |
| GAP-003 | Tatil, Ramazan/Kurban bayramı ve yarım gün (arife) tarihleri (2026 ve 2027 girildi, T30; 2028 bekliyor) | Gap | G-16 | — | Her yıl Borsa İstanbul duyurusundan |
| GAP-004 | Veri kaynağının tedbir, pazar, devre kesici ve sıra durumu bilgisini verip vermediği; aracı kurumun brüt takas payında gün içi satışa izni | Doğrulama İhtiyacı | G-16, R-10 | Q-001 | Aracı kurum belgesi |
| GAP-005 | Aracı kurumun veri ve emir API davranışı (gerçek zamanlı/gecikmeli, düzeltilmiş fiyat, tedbir bilgisi, kısmi gerçekleşme, bekleyen stop, hız sınırı) | Doğrulama İhtiyacı | G-13–G-15, G-18 | Q-001 | Seçilen kurumun belgesinden |
| GAP-006 | Komisyon oranı ve kayma payı gerçek değeri | Kısmen kapandı (K-037: binde 1 + BSMV + borsa payı, 1 fiyat adımı kayma) | R-08 | Q-001 | Seçilen aracı kurumun tarifesi ve Demo ölçümü |
| GAP-007 | Mum kapanışında kontrol nedeniyle kayıp sınırı ve koruma çizgisinden sarkma miktarı | Doğrulama İhtiyacı | R-03–R-05 | — | Demo ölçümü; uçtan uca testte raporlanır |
| GAP-008 | Makine kaybında 2FA geri dönüşü: Data Protection anahtarları Windows DPAPI ile kullanıcıya/makineye bağlı; başka makinede çözülemez ve 2FA yeniden kurma aracı yok (PRJ-0004 T18) | Gap | G-17 | — | Karar: sertifikayla koruma (`ProtectKeysWithCertificate`) ya da sistem sahibi için 2FA sıfırlama aracı; ayrı onaylı iş |
