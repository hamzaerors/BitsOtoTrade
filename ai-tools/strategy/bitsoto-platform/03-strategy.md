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
3. **Demo, yapay veriyle:** Sanal aracı kurum ve yapay fiyat (K-008). Yapay veride formasyonların öngörü gücü yoktur; yalnız yazılımın doğruluğu sınanır.
4. **Gerçek veriyle Demo:** Aracı kurumun veri akışı bağlanır, formasyon eşikleri ayarlanır, sonuçlar ölçülür.
5. **Canlı:** Aracı kurum adapterı ([Q-001](07-open-questions.md)); gerçek veriyle en az 20 işlem günü, sıfır koruma ihlali ve yazılım hatası yoksa küçük tutarla (K-012).

## Risk politikası

Risk kuralları strateji sinyalinden üstündür. Varsayılan değerler kullanıcı tarafından onaylandı (K-006): işlemde %70, günlük hedef +%5, koruma −%0,5, kâr kilidi %1, stop %1, en fazla 3 pozisyon, asgari güven 0,50. Kodda sabit değil, hesap başına ayar olarak durur; değiştirmek yine kullanıcı onayı ister.

Varsayılan hisse evreni BIST 100'dür (K-010). Düşük likiditeli hisselerde kayma riski Demo'da ölçülür; gerekirse hesap bazında daraltılır.

## Bilinçli olarak yapılmayanlar

- Kârı artırmak için risk kuralını gevşetmek.
- Aracı kurum seçilmeden canlı emir yolu yazmak.
- Yapay veride iyi görünen sonucu strateji başarısı diye sunmak.
