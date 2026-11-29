---
source_paths:
  - ai-tools/knowledge/glossary.md
  - ai-tools/rules/trading-domain-rules.md
owner: product-owner
last_verified_commit: eadfe12
last_verified_at: 2026-11-29
staleness_policy: update-when-source-path-changes
---

# Bilgi Boşlukları

Doğrulanmamış ya da kullanıcı kararı bekleyen konular. Yanıtlanan madde ilgili sayfaya taşınır ve buradan silinir.
Kaynak: [BistBot Analiz Dokümanı](https://claude.ai/artifact/MABUA4WNUSUbJs8f1SCvTt) "Açık sorular".

| ID | Konu | Tür | Etkilediği | Durum |
|---|---|---|---|---|
| GAP-001 | Aracı kurum ve API erişimi | Açık Soru | G-10, G-08, G-11, R-03 (bekleyen stop) | Kullanıcı kararı bekliyor |
| GAP-002 | Demo için gerçek zamanlı BIST verisi kaynağı | Açık Soru | G-09, formasyon eşik ayarı | Kullanıcı kararı bekliyor |
| GAP-003 | Risk varsayılanlarının onayı (R-01–R-09), özellikle %5 hedef / %0,5 koruma oranı | Doğrulama İhtiyacı | trading-domain kuralları | Kullanıcı kararı bekliyor |
| GAP-004 | Formasyon listesi yeterli mi (G-01) | Açık Soru | Patterns | Kullanıcı kararı bekliyor |
| GAP-005 | Hisse evreni (sabit liste / BIST 30 / BIST 100) | Açık Soru | Hesap ayarları, veri hacmi | Kullanıcı kararı bekliyor |
| GAP-006 | Formasyon eşikleri (fitil oranı, tolerans, hacim katı) gerçek veriyle ayarlanmadı | Gap | Patterns | Gerçek veri gelince |
| GAP-007 | Ramazan ve Kurban bayramı ile yarım gün tarihleri | Gap | Seans takvimi (G-06) | Her yıl Borsa İstanbul duyurusundan |
| GAP-008 | Canlıya geçiş ölçütü (Demo süresi, sonuç, başlangıç tutarı) | Açık Soru | strateji, canlı hesap kuralı | Kullanıcı kararı bekliyor |
| GAP-009 | Bildirim kanalı (G-17) | Açık Soru | Worker | Kullanıcı kararı bekliyor |
| GAP-010 | Repo hangi GitHub deposuna bağlanacak (ya da hiçbiri) | Açık Soru | git-closure, teslim akışı | Kullanıcı kararı bekliyor |
