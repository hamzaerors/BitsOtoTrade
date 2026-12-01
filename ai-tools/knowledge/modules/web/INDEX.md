---
module: web
source_paths:
  - src/BitsOtoTrade.Ui/**
  - src/BitsOtoTrade.Web/**
  - src/BitsOtoTrade.Contracts/**
owner: frontend-specialist
last_verified_commit: 3e2a130
last_verified_at: 2026-12-01
staleness_policy: update-when-source-path-changes
---

# web modülü

Web ve telefon ekranları, işlevsel özellikleri ve ekranda uygulanan kurallar.

| Sayfa | İçerik |
|---|---|
| [overview.md](overview.md) | Ekran haritası; Giriş, Pano, Hisse, Demo, Uyarı başarısı, Bildirim ayarları ve üst menünün özellikleri |
| [business-rules.md](business-rules.md) | Ekranlarda uygulanan iş kuralları ve kaynakları |

## Routing

| Route ID | Niyet | Primary | Named conditionals | Stop |
|---|---|---|---|---|
| screens | Ekran listesi ve her ekranın işlevi | `overview.md` | iş-kuralları=`business-rules.md` | Ekran bulunduysa dur. |
| screen-rules | Ekranda uygulanan kural ve kaynağı (etiketler, sınırlar, onaylar) | `business-rules.md` | - | Kural bulunduysa dur. |
