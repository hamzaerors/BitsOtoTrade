---
source_paths:
  - ai-tools/rules/knowledge-rules.md
owner: architect
last_verified_commit: f753dc9
last_verified_at: 2026-11-29
staleness_policy: update-when-source-path-changes
---

# Bilgi Tabanı

Bu dosya tam yüklenmez; `kb-slice.py` ile önce satır listesi, sonra tek satır seçilir.
Projede henüz ürün kodu yok: modül rotaları kod yazıldıkça, aynı task içinde eklenir
(planlanan modüller: `domain-risk`, `patterns`, `engine`, `broker-adapters`, `persistence`, `worker`, `web`).

## Routing

| Route ID | Niyet | Primary | Named conditionals | Stop |
|---|---|---|---|---|
| architecture-overview | Bileşenler, katmanlar, veri akışı, hangi proje neyi yapar | `architecture/overview.md` | referans-izinleri=`../rules/architecture-rules.md` | Proje referans kuralı sorulmuyorsa primary'de dur. |
| glossary | Bir alan teriminin anlamı (koruma çizgisi, mutabakat, R-01…) | `glossary.md` | - | Terim bulunduysa dur. |
| bist-market-rules | BIST seans saatleri, fiyat marjı, fiyat adımı, devre kesici, pazar işlem esasları (resmi kaynaktan) | `domain/bist-piyasa-kurallari.md` | - | Değer bulunduysa dur. |
| persistence | Veritabanı tabloları, ilişkiler (ER), RLS kapsamı, tetikleyiciler, bölümleme, saklama | `modules/persistence/overview.md` | iş-kuralları=`modules/persistence/business-rules.md` | Tablo ya da politika bulunduysa dur. |
| web-screens | Hangi ekranlar var, her ekranın işlevi, ekranda uygulanan kurallar | `modules/web/overview.md` | iş-kuralları=`modules/web/business-rules.md` | Ekran bulunduysa dur. |
| gaps | Bilinen bilgi boşlukları, kullanıcı kararı bekleyen konular | `GAP-INVENTORY.md` | - | Boşluk listesi yeterliyse dur. |
| ai-tools-setup | ai-tools yapısı, kurulum aşamaları, kaynak rehberden farklar | `tools/ai-tools-kurulum-rehberi.md` | - | Aşama durumu sorulduysa §11'de dur. |
