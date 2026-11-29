---
name: bitsoto-feature
description: BitsOtoTrade'de kod, test, migration ve ayar değişikliği yapar; işi iş dalında commit'e kadar götürür. "Ekle, düzelt, yaz, değiştir, test ekle, migration" isteklerinde ve /gelistir, /duzelt, /test, /calistir, /servis-kur, /teslim, /birlestir komutlarında tetiklenir. Onaylı task olmadan ürün kodu yazmaz; plan gerekiyorsa bitsoto-plan'a, doğrulama makbuzu için bitsoto-verify'a, bilgi tabanı yazımı için bitsoto-kb-writer'a devreder. Merge ve push yapmaz, yalnız kullanıcı isterse.
---

# BitsOtoTrade Feature

Onaylı bir task'ı iş dalında, testleriyle birlikte commit'e kadar uygular.

## Mode Selection

| Mode | Kapsam | Command |
|---|---|---|
| `micro` | Tek dosya, davranış değişmeyen düzeltme (yazım, isim, yorum) | `flows/feature-micro-flow.md` |
| `small` | Tek task, sınırlı dosya; yeni davranış ya da hata düzeltmesi | `flows/feature-small-flow.md` |
| `full` | Birden çok proje/katman, migration, risk kuralı ya da emir yolu | `flows/feature-full-flow.md` |
| `teslim` | Bulut oturumundan kullanıcıya yama dosyası teslimi | `flows/delivery-flow.md` |
| `birlestir` | Kullanıcı isteğiyle iş dalını `main`e alma | `flows/delivery-flow.md` (§Birleştirme) |

Risk kuralı, emir yolu, RLS ya da kimlik kasası değişikliği her zaman `full` moddur.

## Zorunlu ve Koşullu Kaynaklar

- Her çalışmada: `references/preflight-checklist.md`, `rules/development-rules.md`, `rules/git-closure-rules.md`, `rules/testing-rules.md`.
- `Domain`, `Analysis`, `Application` ya da adapter emir yolu: `rules/trading-domain-rules.md`.
- `Infrastructure`, migration, SQL: `rules/database-rules.md`.
- Sır, kimlik, login, dış bağlantı: `rules/security-rules.md`.
- `Web`: `rules/ui-rules.md`.
- Yeni proje ya da proje referansı: `rules/architecture-rules.md`.

## Uygulama ve Kapanış

1. Ön kontrol (`preflight-checklist.md`): task onaylı mı, dal doğru mu, çalışma ağacı temiz mi, etki sınıfı.
2. Seçilen moddaki akış.
3. Kapanış: `dotnet build` + `dotnet test` + bilgi tabanı etkisi + `git diff --check` → commit (`commit-only`).
4. Doğrulama makbuzu için `bitsoto-verify`.

Çıktı: `Rol rehberi: <rol> | Birincil skill: bitsoto-feature | Mod: <mod> | Etki: <sınıf>`, değişen dosyalar, test özeti (toplam/geçen/başarısız/atlanan), commit SHA, kapanış durumu.

## Sınırlar

- Onaylı task olmadan `product-write` yapmaz; plan yoksa `bitsoto-plan`.
- `runtime` ve `deploy` her seferinde açık onay ister; canlı hesap kırmızı çizgi 1.
- Merge, push, rebase, yıkıcı veritabanı işlemi yalnız açık onayla.
