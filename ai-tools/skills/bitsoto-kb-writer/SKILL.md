---
name: bitsoto-kb-writer
description: BitsOtoTrade bilgi tabanını (ai-tools/knowledge) kaynak kanıtıyla yazar ve günceller; kod değişikliğinin bilgi etkisini çözer. "Bilgi tabanını güncelle, modül sayfası yaz, bu sınıfı belgele, KB boşluğu" isteklerinde ve /kb komutunda tetiklenir; bitsoto-feature kapanışında bilgi etkisi varsa koşullu çağrılır. Ürün kodunu değiştirmez; kural yazımını rules/ dosyalarına, plan işini bitsoto-plan'a bırakır.
---

# BitsOtoTrade KB Writer

Bilgi tabanını kaynakla doğrulanmış biçimde yazar; ürün kodunu değiştirmez.

## Mode Selection

| Mode | Kapsam | Command |
|---|---|---|
| `yaz` | Yeni modül sayfası ya da yaprak | `flows/kb-write-flow.md` |
| `etki` | Kod değişikliğinden etkilenen sayfaları çöz | `flows/kb-write-flow.md` (§Etki) |

## Zorunlu ve Koşullu Kaynaklar

- Her çalışmada: `rules/knowledge-rules.md`.
- Yeni rota: `knowledge/INDEX.md` `Routing` tablosu.

## Uygulama ve Kapanış

1. Kaynağı oku; yazdığın her bilgi için dosya ve satır kanıtı.
2. Üst veri eksiksiz (`module`, `source_paths`, `owner`, `last_verified_commit`, `last_verified_at`, `staleness_policy`).
3. INDEX rotası ekle ya da güncelle (`Route ID`, `Niyet`, `Primary`, `Named conditionals`, `Stop`).
4. `py -3 ai-tools/scripts/kb/kb-audit.py` temiz.

Çıktı: `Rol rehberi: <rol> | Birincil skill: bitsoto-kb-writer | Etki: artifact-write`, yazılan dosyalar, her etkilenen dosyanın sonucu (`updated`/`not-required`/`blocked`).

## Sınırlar

- `src/`, `tests/` değiştirmez.
- Doğrulanmamış bilgiyi kesin yazmaz; `Gap`/`Açık Soru` olarak kaydeder.
