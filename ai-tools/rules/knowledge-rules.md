---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/README.md
id: BITSOTO-RULE-KNOWLEDGE
scope:
  - ai-tools/knowledge/**
  - src/**
applies_to:
  - knowledge
severity: Kritik
owner: architect
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Knowledge Rules

## Zorunlu Kurallar

- Koddan türetilen her bilgi dosyası şu üst veriyi taşır: `module`, `source_paths`, `owner`, `last_verified_commit`, `last_verified_at`, `staleness_policy`.
- `source_paths` etki eşleştirme sözleşmesidir: kaynak değişince etkilenen bilgi dosyası bununla bulunur.
- Metot düzeyi analizde kaynak dosya, commit, sınıf, metot imzası ve satır aralığı yazılır.
- Doğrulanmamış bilgi kesin bilgi gibi yazılmaz; `Gap`, `Açık Soru` ya da `Doğrulama İhtiyacı` olarak kaydedilir. Yer tutucu bırakılmaz.
- Kaynak kodu değiştiren aktör, etkilenen bilgi dosyalarının birincil güncelleme sahibidir. Her etkilenen dosya `updated`, kanıtlı `not-required` ya da `blocked` sonucunu alır.
- Çözülmemiş bilgi etkisiyle iş tamamlanamaz ve commit edilemez.
- Yeni modül kodu yazılırken `knowledge/modules/<modül>/` aynı task içinde açılır (en az `overview.md` ve `business-rules.md`).
- Kural (zorunlu, denetlenebilir) `rules/` altına; açıklama ve neden `knowledge/` altına yazılır; ikisi birbirini kopyalamaz.
- Ürün gereksinim numaraları (G-, R-, N-) analiz dokümanındaki anlamıyla kullanılır; yeni numara ancak analiz dokümanına eklendikten sonra kullanılır.

## Denetim

- `py -3 ai-tools/scripts/kb/kb-impact.py`: değişen kaynağın etkilediği bilgi dosyaları listelenir (Aşama 4).
- `py -3 ai-tools/scripts/kb/kb-audit.py`: üst veri, bağlantı ve tazelik denetimi (Aşama 4).
- Kod analizi INDEX'inde kapsama durumu: `covered`, `partial`, `missing`, `stale`.

## İhlal Davranışı

- Eksik üst veri, kırık bağlantı ya da çözülmemiş etki: teslim bloklanır.
