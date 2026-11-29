---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/strategy/bitsoto-platform/01-purpose.md
id: BITSOTO-RULE-STRATEGY-ALIGNMENT
scope:
  - ai-tools/projects/**
applies_to:
  - planning
  - product
severity: Uyarı
owner: product-owner
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Strategy Alignment Rules

## Zorunlu Kurallar

- Yeni proje ve büyük özellik planı, analiz dokümanı ve `strategy/bitsoto-platform/` ile karşılaştırılır; sonuç plana `Go`, `Conditional Go` (koşullarıyla) ya da `No-Go` olarak yazılır. `Kritik`
- Uyum ölçütleri: (1) analizdeki bir gereksinime (G-, R-, N-) bağlanıyor mu; (2) kapsam dışı listesinde mi (açığa satış, kaldıraç, VIOP, gece pozisyonu, ML sinyali, mobil uygulama); (3) ana parayı koruma ilkesini zayıflatıyor mu.
- Kapsam dışı bir iş `No-Go` olur; kullanıcı kapsamı değiştirirse önce analiz dokümanı güncellenir.
- Analizdeki "Açık sorular"dan birine bağlı iş, soru yanıtlanana kadar `Conditional Go` kalır ve koşul yazılır.
- Canlı hesaba ilişkin iş, Demo'da canlıya geçiş ölçütü karşılanmadan `No-Go`dur.

## Denetim

- Plan defterinde `## Stratejik Hizalama` bölümü dolu ve sonuç etiketi var.
- Plan, bağlandığı gereksinim numaralarını listeliyor.

## İhlal Davranışı

- Hizalama sonucu olmayan büyük plan: `T` (onay) kutusu işaretlenmez.
