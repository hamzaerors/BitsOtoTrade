---
name: bitsoto-plan
description: BitsOtoTrade için büyük ya da çok adımlı işi planlar; proje defteri (PRJ-*) ve task kayıtları (DEV-*, KB-*) üretir, uygulama yapmaz. "Planla, task'lara böl, yol haritası, sıradaki iş ne olmalı" isteklerinde ve /plan, /task komutlarında tetiklenir. Analiz dokümanındaki gereksinimlere (G-, R-, N-) bağlar ve strateji uyumunu yazar. Kodu bitsoto-feature'a, analizi bitsoto-analysis'e bırakır.
---

# BitsOtoTrade Plan

İşi onaylanabilir, kanıtla kapanabilir task'lara böler; kod yazmaz.

## Mode Selection

| Mode | Kapsam | Command |
|---|---|---|
| `proje` | Yeni proje defteri (PRJ-*), aşamalar, task listesi | `flows/plan-flow.md` |
| `task` | Tekil iş kaydı (DEV-* ya da KB-*) | `flows/plan-flow.md` (§Tekil task) |
| `guncelle` | Mevcut defterde kapsam, sıra ya da durum güncellemesi | `flows/plan-flow.md` (§Güncelleme) |

## Zorunlu ve Koşullu Kaynaklar

- Her çalışmada: `references/plan-format.md`, `rules/project-lifecycle-rules.md`.
- Yeni proje ya da büyük özellik: `rules/strategy-alignment-rules.md` ve `strategy/bitsoto-platform/`.
- Teknik kırılım belirsizse: `bitsoto-analysis` (technical) önce.

## Uygulama ve Kapanış

1. Hedefi ve bağlandığı gereksinimleri yaz.
2. Strateji uyumu: `Go` / `Conditional Go` / `No-Go`.
3. Task'lar: her biri tek oturumluk, bir role ve skill'e atanmış, `D-Min` kanıtı tanımlı.
4. Kullanıcı onayı (`T` kutusu) istenir; onaysız task `ready` olmaz.

Çıktı: `Rol rehberi: project-planner | Birincil skill: bitsoto-plan | Etki: artifact-write`, oluşturulan/güncellenen dosyalar, onay bekleyen kararlar.

## Sınırlar

- `src/`, `tests/` ve ayar dosyalarına yazmaz.
- Kullanıcı yerine `T` kutusunu işaretlemez.
- Analiz dokümanında olmayan gereksinim numarası uydurmaz; önce dokümana eklenmesini önerir.
