---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/knowledge/tools/ai-tools-kurulum-rehberi.md
id: BITSOTO-RULE-GIT-CLOSURE
scope:
  - '**'
applies_to:
  - all
severity: Kritik
owner: devops-engineer
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Git Closure Rules

Kalıcı yazımın Git akışının tek sahibi bu dosyadır. Kaynak rehberden farkı: varsayılan kapanış `commit-only`; birleştirme ve push kullanıcı kararıdır.

## Zorunlu Kurallar

- Her iş kendi dalında yapılır: `is/<task-id>-<kısa-ad>` (örn. `is/DEV-0003-risk-kapisi`). `main` yalnız birleştirme hedefidir; üzerinde geliştirme yapılmaz.
- Dal, güncel yerel `main`den açılır. Başlamadan `git status` temiz olmalıdır; başkasının commit edilmemiş değişikliğine dokunulmaz.
- Commit öncesi: `dotnet build`, `dotnet test`, bilgi tabanı etkisi ve `git diff --check` geçer.
- Commit mesajı Türkçe, ilk satır ≤ 72 karakter ve task kimliğiyle başlar: `DEV-0003: Risk kapısı ve R-01 sermaye kuralı`.
- Varsayılan kapanış `commit-only`: iş dalında commit edilir, defter satırına `closure=retained(birleştirme onayı bekliyor)` yazılır.
- Kullanıcı "birleştir" derse: `git switch main` + `git merge --ff-only <dal>`. Fast-forward olmuyorsa durulur ve kullanıcıya sorulur.
- Push yalnız kullanıcı ayrıca "push" derse. Rebase, force push, `reset --hard`, `checkout -- .` ve geçmiş yeniden yazma yalnız açık onayla.
- Bulut oturumundan teslim: değişiklik commit'leri `git format-patch <taban>..HEAD --stdout > <ad>.patch` ile tek dosyada verilir; teslim mesajında taban commit, beklenen `git log` ilk satırı ve beklenen test sayısı yazılır.
- Yama kullanıcıda `git am` ile uygulanır; `git am` hata verirse `git am --abort` ile geri alınır, elle düzeltme yapılmaz.

## Denetim

- `git branch --show-current` `main` değilse geliştirme yapılabilir.
- Kapanışta `git status --short` boş; commit mesajı task kimliğiyle başlıyor.
- Teslimden sonra kullanıcıdan `git log --oneline -3` ve test özeti istenir; beklenenle karşılaştırılır.

## İhlal Davranışı

- `main` üzerinde commit, onaysız merge/push/rebase: teslim bloklanır ve kullanıcıya bildirilir.
