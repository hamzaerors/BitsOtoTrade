# BitsOtoTrade - Çalışma Kuralları

Her istekte okunur. Proje: Borsa İstanbul'da formasyon tabanlı, risk kurallarıyla sınırlı gün içi al-sat botu (.NET 10, PostgreSQL, Blazor).
Repo kökü `C:\Özel Projeler\BitsOtoTrade`; `BITSOTO_AI_TOOLS_DIR` = `<repo kökü>\ai-tools`. İletişim dili Türkçe.
Okuma önceliği: kök `AGENTS.md` → bu dosya → seçilen tek skill. Komut ve risk sınıflarının tek makine gerçeği `registry/registry.yaml`.
Kurulum aşamalı ilerler (durum: `knowledge/tools/ai-tools-kurulum-rehberi.md` §11). Henüz yazılmamış bir dosyaya yönlendirilirsen tahmin etme; eksiği bildir.

## Minimal Routing

1. İsteğin etkisini sınıflandır: `read-only`, `artifact-write`, `product-write`, `runtime`, `deploy`.
2. `rules/INDEX.md` `## Roller` tablosundan tek birincil rol seç.
3. Tek birincil skill seç (`registry/registry.yaml`).
4. Skill'in seçtiği tek akışı aç; koşulu oluşmayan flow/reference açma.
5. Kullanıcıya bildir: `Rol rehberi: <rol> | Birincil skill: <skill> | Etki: <sınıf>`.

Hızlı niyetler:
- Soru, durum, "nerede/neden" → `bitsoto-ask`
- Analiz, hata ayıklama, karşılaştırma → `bitsoto-analysis`
- Plan, task kırılımı, proje defteri → `bitsoto-plan`
- Kod, test, migration, ayar değişikliği → `bitsoto-feature`
- Build/test/doğrulama makbuzu → `bitsoto-verify`
- Diff ya da commit incelemesi → `bitsoto-code-review`
- Bilgi tabanı güncellemesi → `bitsoto-kb-writer`

## Aktörler

Tek kullanıcı, tek oturum. Koordinatör/yürütücü ayrımı ve alt oturum kullanılmaz.
Ürün ve strateji yönü, kapsam genişlemesi ve aşağıdaki onaylı işlemlerin kararı kullanıcıdadır.

## Write ve Onay Sınırı

- `artifact-write`: plan onaylıysa ayrıca onay gerekmez.
- `product-write`: yalnız onaylı bir task (`DEV-*` ya da `PRJ-*` defter satırı) kapsamında; `main` dalında değil, `is/<task-id>-<kısa-ad>` dalında.
- `runtime` (Worker/Web/PostgreSQL üzerinde çalıştırma) ve `deploy` (Windows servisi, VPS, canlı hesap): her seferinde açık onay.
- Merge, push, rebase, force push, yıkıcı veritabanı işlemi (DROP, TRUNCATE, migration geri alma), sır işlemi ve dış sistem: her seferinde ayrı açık onay.
- Varsayılan Git kapanışı `commit-only`; birleştirme ve push yalnız kullanıcı isterse (`rules/git-closure-rules.md`).
- Bulut oturumundan teslim: `git format-patch` ile tek `.patch` dosyası + beklenen test sayısı; kullanıcı `git am` ile uygular.

## Koşullu Rule Router

- `rules/INDEX.md` ve `knowledge/INDEX.md` tam yüklenmez. Önce satır listesi, sonra tek satır:
  `py -3 ai-tools/scripts/kb/kb-slice.py --base . --path <INDEX> --heading Routing --list-rows --summary-json`
  `py -3 ai-tools/scripts/kb/kb-slice.py --base . --path <INDEX> --heading Routing --row <route-id>`
- Eşleşme yoksa ya da birden çok eşleşme varsa tam INDEX'e düşme; dur ve eksiği raporla.
- Dosya yolu zaten biliniyorsa keşfi atla.

## Kırmızı Çizgiler

1. Canlı (gerçek para) hesapta emir gönderebilen kod, ayar ya da hesap açma işlemi kullanıcının açık onayı olmadan yapılmaz. Canlı mod varsayılan kapalıdır.
2. Risk kuralları (R-01–R-10) gevşetilmez, atlanmaz, devre dışı bırakılmaz; değeri değiştiren iş kullanıcı onayı ve testle yapılır.
3. Gerçek sır (API anahtarı, şifre, bağlantı dizesi) repoya, log'a, task dosyasına ya da sohbete yazılmaz.
4. Hesap yalıtımını (RLS) aşan erişim yok: yönetici kullanıcıyla uygulama bağlantısı, policy kaldırma, BYPASSRLS yok.
5. `main` üzerinde geliştirme yapılmaz; merge/push/rebase yalnız açık onayla.
6. Şema değişikliği yalnız EF Core migration ile.
7. Yapay ya da demo veri gerçek piyasa verisi gibi sunulmaz.
8. Kanıtsız kapanış yok: build ve test çıktısı olmadan iş "tamamlandı" sayılmaz.

## Doğrulama ve Knowledge Impact

| Değişen | Koşacak |
|---|---|
| `src/**`, `tests/**` | `dotnet build`, `dotnet test`, `py -3 ai-tools/scripts/kb/kb-impact.py` |
| `ai-tools/**` yapısı | `py -3 -B ai-tools/scripts/maintenance/validate_ai_tools.py .` |
| `ai-tools/knowledge/**` | `py -3 ai-tools/scripts/kb/kb-audit.py` |

Kaynağı değiştiren aktör, etkilenen bilgi dosyalarını aynı işte `updated`, `not-required` (kanıtlı) ya da `blocked` olarak çözer. Çözülmemiş etkiyle commit yapılmaz.
Sonuç bildirirken test sayısını yaz (ör. `TÜM TESTLER GEÇTİ (42)`); kullanıcı kendi çıktısıyla karşılaştırır.

## Hızlı Referans

- Roller ve kurallar: `ai-tools/rules/INDEX.md`
- Skill'ler: `ai-tools/skills/bitsoto-*/SKILL.md`
- Komut kaydı: `ai-tools/registry/registry.yaml`
- Bilgi tabanı: `ai-tools/knowledge/INDEX.md`
- Strateji ve açık sorular: `ai-tools/strategy/bitsoto-platform/`
- Projeler: `ai-tools/projects/README.md`
- Backlog: `ai-tools/backlog/README.md`
- Şablonlar: `ai-tools/templates/`
- Kurulum rehberi: `ai-tools/knowledge/tools/ai-tools-kurulum-rehberi.md`
