---
module: persistence
source_paths:
  - src/BitsOtoTrade.Infrastructure/Veri/**
  - src/BitsOtoTrade.Infrastructure/Depolar/**
owner: architect
last_verified_commit: b3a7b8b
last_verified_at: 2026-12-07
staleness_policy: update-when-source-path-changes
---

# persistence modülü

Veritabanı şeması, erişim kapsamı (RLS), tetikleyiciler, bölümleme ve saklama.

| Sayfa | İçerik |
|---|---|
| [overview.md](overview.md) | ER diyagramı, tablo sözlüğü, RLS politikaları, roller, bölümleme |
| [business-rules.md](business-rules.md) | Veritabanında uygulanan iş kuralları ve kaynakları |
| [er-diyagrami.mmd](er-diyagrami.mmd) | ER diyagramı (Mermaid), ayrı dosya |

## Routing

| Route ID | Niyet | Primary | Named conditionals | Stop |
|---|---|---|---|---|
| db-schema | Tablolar, sütunlar, ER diyagramı, RLS politikaları, roller, bölümleme | `overview.md` | iş-kuralları=`business-rules.md` | Tablo ya da politika bulunduysa dur. |
| db-rules | Veritabanında uygulanan kural ve kaynağı (benzersizlik, tek Demo, satır kilidi, saklama) | `business-rules.md` | - | Kural bulunduysa dur. |
