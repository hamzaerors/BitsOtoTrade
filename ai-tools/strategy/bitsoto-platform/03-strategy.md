---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: b54d86e
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Strateji

**Önce koruma, sonra kanıt, en son ölçek.** Bot önce kayıp sınırını garanti eder; sonra Demo'da ne yaptığını kanıtlar; ancak ölçüt karşılanınca küçük tutarla canlıya geçer.

## Yol

1. **Çekirdek ve kurallar:** Risk kuralları (R-01–R-10) ve formasyonlar (G-01) dış sisteme bağlı olmadan, testleriyle yazılır.
2. **Kalıcılık ve yeniden başlatma:** Durum veritabanında; bot çökse de gün kaldığı yerden sürer (N-01, R-10).
3. **Demo:** Sanal aracı kurum. Veri kaynağı bulunana kadar yapay fiyat; yapay veride formasyonların öngörü gücü yoktur, yalnız yazılımın doğruluğu sınanır.
4. **Gerçek veriyle Demo:** Formasyon eşikleri ayarlanır, sonuçlar ölçülür ([Q-002](07-open-questions.md)).
5. **Canlı:** Aracı kurum adapterı ([Q-001](07-open-questions.md)); canlıya geçiş ölçütü karşılanınca, küçük tutarla ([Q-009](07-open-questions.md)).

## Risk politikası

Risk kuralları strateji sinyalinden üstündür. Varsayılan değerler (işlemde %70, günlük hedef %5, koruma −%0,5, stop %1, en fazla 3 pozisyon, asgari güven 0,50) analiz dokümanındadır ve **kullanıcı onayı bekler** ([Q-003](07-open-questions.md)). Kodda sabit değil, hesap başına ayar olarak durur.

## Bilinçli olarak yapılmayanlar

- Kârı artırmak için risk kuralını gevşetmek.
- Aracı kurum seçilmeden canlı emir yolu yazmak.
- Yapay veride iyi görünen sonucu strateji başarısı diye sunmak.
