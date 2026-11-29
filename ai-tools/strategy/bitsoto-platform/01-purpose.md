---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: 3c8f0d4
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Amaç

BitsOtoTrade (analiz dokümanındaki adıyla BistBot), kullanıcının seçtiği Borsa İstanbul hisselerinde **5 dakikalık, saatlik ve günlük teknik analiz yapıp al/sat uyarısı veren ve hisseyi grafikte gösteren** bir web uygulamasıdır (K-014).

- **1. faz, analiz ve uyarı:** İzleme listesindeki hisselerde göstergeler ve formasyonlarla puanlı uyarı; ekran ve isteğe bağlı bildirim; grafikler; sanal parayla Demo. Gerçek emir göndermez.
- **2. faz, otomatik al-sat (1. faz başarılıysa):** Kullanıcının aracı kurumuyla, belirlediği oranlarla alım; kâr hedefi ve kayıp sınırlarıyla gün içi yönetim. Açığa satış yok.
- **Kim için:** Şimdilik tek kullanıcı (proje sahibi); mimari çok kullanıcıya genişleyebilir (K-015). Başkasının parasını yönetmez.

## Başarı ölçütleri

| Ölçüt | Hedef | Kaynak |
|---|---|---|
| Uyarı başarısı | İsabet oranı ve beklenen değer hisse, dilim, tetik ve puan bazında raporlanır; "1. faz başarılı" kararı bu rapora dayanır | G-19 |
| 2. faza geçiş | Gerçek veriyle en az 20 işlem günü Demo, sıfır kayıp sınırı ihlali, yazılım hatası yok | K-012 |
| Ana para koruması | Günlük %5 ve toplam %15 kayıp sınırı aşılmaz (mum kapanışındaki sarkma ölçülür) | R-03, R-04 |
| İzlenebilirlik | Her uyarı ve işlem kararı gerekçesiyle kayıtlı | N-08 |
| Güvenlik | Hiçbir sır repoda, log'da ya da sohbette yok | N-05 |

Kâr garantisi hedef değildir; yatırım tavsiyesi değildir.
