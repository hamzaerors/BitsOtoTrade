---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: 3c8f0d4
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Strateji

**Önce doğru uyarı, sonra kanıt, en son otomatik işlem.** Uygulama önce göstergeleri ve formasyonları testle doğru hesaplar; sonra gerçek veriyle uyarıların başarısını ölçer; Demo'da kayıp sınırlarının tuttuğunu kanıtlar; ancak bunlar karşılanınca aracı kurumla otomatik işleme geçer.

## Yol

1. **Çekirdek:** Mum modeli, üç zaman dilimi, göstergeler (EMA 50/100/200, RSI, MACD, hacim, ATR) ve 11 formasyon; dış sisteme bağlı olmadan, bilinen değerlerle testli (G-02–G-04).
2. **Uyarı motoru:** Puanlı uyarı kuralı, geçerlilik, tekrar engeli, genel durum özeti (G-05, G-06; K-023).
3. **Kalıcılık ve panel:** Kullanıcı, hesap, izleme listesi; uyarılar ve grafikler panelde (G-01, G-08; N-01, N-06).
4. **Bildirim:** Ekran her zaman; tarayıcı bildirimi, e-posta, SMS isteğe bağlı (G-07, K-017).
5. **Demo ve risk motoru:** Sanal parayla, R-01–R-15 kurallarıyla; hisse bazında işlem takibi (G-09–G-12).
6. **Gerçek veri:** Veri adaptörü aracı kurum belgesine bağlı ([Q-001](07-open-questions.md)); yapay veri yalnız yazılım testinde (K-016). Uyarı başarısı raporu (G-19).
7. **2. faz:** Aracı kurum emir adaptörü, mutabakat; en az 20 işlem günü gerçek veriyle Demo, sıfır ihlal ve kullanıcı onayıyla (K-012).

## Risk politikası

Risk kuralları uyarı sinyalinden üstündür ve otomatik işlemde (Demo ve 2. faz) geçerlidir. Temel, kullanıcının yatırım için ayırdığı tutardır (K-018, K-019):
günlük kayıp sınırı %5 (gün başına göre), toplam %15 (ulaşılan en yüksek tutara göre), kâr hedefi %3–5 ve %3'ten itibaren kâr koruma çizgisi (K-020),
ATR'ye dayalı stop, işlem başı risk %1, en fazla 4 pozisyon, günde en fazla 10 alım, limit alım emri (K-023). Yalnız eldeki hisse satılır (K-021).
Değerler kodda sabit değil, ayar olarak durur; değiştirmek kullanıcı onayı ister.

Hisse evreni kullanıcının izleme listesidir (en fazla 50). Düşük likidite, tedbirli hisse ve tavana yakın fiyat filtreleri otomatik alımı engeller; uyarı etiketle gösterilir.

## Bilinçli olarak yapılmayanlar

- Kârı artırmak için risk kuralını gevşetmek.
- Aracı kurum seçilmeden canlı emir yolu yazmak.
- Yapay veride iyi görünen sonucu uyarı ya da strateji başarısı diye sunmak.
