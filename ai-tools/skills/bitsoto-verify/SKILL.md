---
name: bitsoto-verify
description: BitsOtoTrade'deki mevcut değişikliği build, test ve kontrol listeleriyle doğrular; doğrulama makbuzu yazar ve "teslim edilebilir / edilemez" kararı verir. "Doğrula, testleri çalıştır, hazır mı, teslime uygun mu" isteklerinde ve /dogrula komutunda tetiklenir. Kod düzeltmez (bitsoto-feature'a döner); diff incelemesini koşullu olarak bitsoto-code-review ile yapar.
---

# BitsOtoTrade Verify

Değişikliği kanıtla doğrular, makbuz yazar; düzeltme yapmaz.

## Mode Selection

| Mode | Kapsam | Command |
|---|---|---|
| `dogrula` | İş dalındaki değişikliğin build, test, kural ve bilgi tabanı kontrolü | `flows/verify-flow.md` |

## Zorunlu ve Koşullu Kaynaklar

- Her çalışmada: `references/verify-receipt.md`, `rules/testing-rules.md`.
- Diff kod içeriyorsa: `bitsoto-code-review` (inceleme aşaması).
- Risk kuralı, emir yolu, RLS ya da kasa değiştiyse: ilgili kural dosyasının `Denetim` bölümü madde madde.

## Uygulama ve Kapanış

1. `flows/verify-flow.md` adımları; her komutun çıkış kodu ve özeti kaydedilir.
2. Makbuz `.temp/feature-plans/<slug>/verify-receipt.json`.
3. Karar: `teslim-edilebilir` ya da `teslim-edilemez` + nedenleri.

Çıktı: `Rol rehberi: test-engineer | Birincil skill: bitsoto-verify | Etki: artifact-write`, test özeti (toplam/geçen/başarısız/atlanan), karar, makbuz yolu.

## Sınırlar

- Kodu ya da testi değiştirmez; bulguyu `bitsoto-feature`a bırakır.
- Başarısız ya da gerekçesiz atlanan test varken `teslim-edilebilir` demez.
