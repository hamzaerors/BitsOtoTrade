---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: 3c8f0d4
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Karar İlkeleri

Ajan bu ilkelerle kullanıcıya sormadan karar verebilir. İlke yetmiyorsa ya da kararın kendisi `rules/` veya `AGENTS.md` içinde kullanıcıya ayrılmışsa sorar.

| # | İlke | Örnek uygulama |
|---|---|---|
| 1 | **Ana para kârdan önce gelir.** İki seçenekten kaybı daha iyi sınırlayan seçilir. | Belirsiz yuvarlamada pozisyon adedi aşağı yuvarlanır. |
| 2 | **Emin değilsen alım yapma.** Veri, bağlantı ya da hesap durumu belirsizse uyarı "belirsiz" işaretlenir, yeni alım durur; satış ve koruma çalışır. | Isınmamış gösterge puan vermez; fiyatı olmayan hisse için alım reddedilir ve olay yazılır. |
| 3 | **Önce Demo.** Canlı ile ilgili her şey Demo'da kanıtlanmadan yazılmaz. | Yeni emir tipi önce sanal aracı kurumda desteklenir. |
| 4 | **Kanıtsız kapanış yok.** "Çalışıyor" demek için test çıktısı gerekir. | Testi çalıştırılamayan iş "doğrulanmadı" diye bildirilir. |
| 5 | **Basit olan önce, genişlemeye açık.** Aynı sonucu veren iki tasarımdan daha az parça içereni seçilir; ama veri kullanıcıya ve hesaba bağlı kurulur (N-01). | Çok kullanıcılı yetki katmanı şimdi yazılmaz; tablolarda kullanıcı ve hesap kimliği baştan vardır. |
| 6 | **Çekirdek dışa bağımlı değildir.** Bir dış sistemi kolaylaştırmak için Domain'e altyapı sızdırılmaz. | Aracı kurum ya da veri sağlayıcı SDK tipi Domain'e girmez; adaptör çevirir. Bildirim kanalı bir arayüzün uygulamasıdır. |
| 7 | **Sayı uydurulmaz.** Bilinmeyen değer ayar olur ve açık soruya bağlanır. | Komisyon oranı aracı kurum belli olana kadar ayar, varsayılanı açıkça "tahmini". |
| 8 | **Kullanıcının dili ve ortamı.** Mesaj Türkçe, komutlar Windows PowerShell'de çalışır biçimde. | Betik örnekleri `py -3` ve `\` yollarıyla. |

## Kullanıcıya kalan kararlar

Ürün ve strateji yönü, kapsam genişlemesi, risk varsayılanları, canlı hesap, aracı kurum ve veri sağlayıcı seçimi,
merge/push/rebase, yıkıcı veritabanı işlemi, sır işlemleri, Windows servisi/VPS kurulumu, yeni proje (katman) eklenmesi.
