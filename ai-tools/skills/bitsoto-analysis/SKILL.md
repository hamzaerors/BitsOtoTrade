---
name: bitsoto-analysis
description: BitsOtoTrade için değişiklik yapmadan teknik analiz, hata ayıklama, risk/strateji değerlendirmesi ve seçenek karşılaştırması yapar. "Neden böyle oldu, bu hata nereden, şu iki yaklaşımı karşılaştır, bu formasyon neden işlem açtı, aracı kurum seçenekleri" isteklerinde ve /analiz, /hata komutlarında tetiklenir. Rapor yazar ama ürün kodunu değiştirmez; düzeltmeyi bitsoto-feature'a, plana dönüşecek işi bitsoto-plan'a devreder.
---

# BitsOtoTrade Analysis

Kanıta dayalı analiz raporu üretir; düzeltme yapmaz.

## Mode Selection

| Mode | Kapsam | Command |
|---|---|---|
| `technical` | Mimari, tasarım, seçenek karşılaştırması, etki analizi | `flows/analysis-technical-flow.md` |
| `debug` | Hata, beklenmeyen davranış, test kırılması, risk olayı incelemesi | `flows/analysis-debug-flow.md` |
| `trading` | Formasyon/risk kuralı davranışı, işlem sonucu, gün sonucu yorumu | `flows/analysis-debug-flow.md` (§Trading) |

## Zorunlu ve Koşullu Kaynaklar

- Her çalışmada: ilgili kural dosyası (`rules/INDEX.md` rol satırının "Önce okunacak" sütunu).
- Risk ya da formasyon konusu: `rules/trading-domain-rules.md`.
- Veritabanı ya da RLS konusu: `rules/database-rules.md`.
- Dış sistem (aracı kurum, veri sağlayıcı) karşılaştırması: yalnız belgelenmiş, açılmış kaynaktan bilgi; tahmin "doğrulanmadı" etiketiyle.

## Uygulama ve Kapanış

1. Soruyu ve başarı ölçütünü tek cümleyle yaz.
2. Akışı izle; her bulguya kanıt ekle (dosya:satır, test çıktısı, log satırı, olay kaydı).
3. Rapor: sonuç (ilk cümle) → bulgular → seçenekler ve öneri → açık sorular.
4. Rapor uzunsa `.temp/analysis/<slug>.md` dosyasına yaz, yanıtta özetle.

Çıktı: `Rol rehberi: <rol> | Birincil skill: bitsoto-analysis | Etki: read-only`.

## Sınırlar

- Ürün kodunu, testleri, ayarı değiştirmez; düzeltme → `bitsoto-feature`.
- Veritabanında yalnız okuma sorgusu; yazma, migration, TRUNCATE yok.
- Worker/Web çalıştırmak `runtime` etkisidir: kullanıcı onayı olmadan yapılmaz.
