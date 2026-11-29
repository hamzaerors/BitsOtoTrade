---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: b54d86e
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Amaç

BitsOtoTrade, Borsa İstanbul'da grafik formasyonlarına göre gün içi al-sat yapan ve **ana parayı korumayı kârdan önce tutan** bir yazılım botudur.

- **Kim için:** Tek kullanıcı (proje sahibi), kendi aracı kurum hesabıyla. Başkasının parasını yönetmez.
- **Ne yapar:** İzlenen hisselerde formasyon arar; risk kurallarından geçen sinyalde alım yapar; pozisyonu gün içinde yönetir ve gün sonunda kapatır.
- **Nasıl başlar:** Önce Demo (sanal para); kurallar kanıtlanınca küçük tutarla Canlı.

## Başarı ölçütleri

| Ölçüt | Hedef | Kaynak |
|---|---|---|
| Ana para koruması | Hiçbir gün koruma çizgisinin altına inilmez (bir mumluk sarkma ölçülür ve raporlanır) | R-03 |
| İzlenebilirlik | Her alım, ret, stop, hedef ve hata kararının gerekçeli kaydı var | N-06 |
| Kararlılık | Demo'da en az 20 işlem günü sorunsuz çalışma | Analiz: Amaç |
| Güvenlik | Hiçbir sır repoda, log'da ya da sohbette yok | N-03 |

Kâr garantisi hedef değildir; strateji başarısı Demo'da gerçek veriyle ölçülür. Yatırım tavsiyesi değildir.
