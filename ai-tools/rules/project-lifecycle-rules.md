---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/README.md
id: BITSOTO-RULE-PROJECT-LIFECYCLE
scope:
  - ai-tools/projects/**
  - ai-tools/backlog/**
applies_to:
  - planning
severity: Kritik
owner: project-planner
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Project Lifecycle Rules

## Zorunlu Kurallar

- İki numara dizisi vardır: `DEV-0001` (ürün kodu) ve `KB-0001` (bilgi tabanı). Projeler `PRJ-0001`. Diziler birbirinden bağımsızdır.
- Yeni numara yerel `main`deki en yüksek değerden bir fazladır (uzak depo kullanılırsa önce `git fetch`); numara tekrar kullanılmaz, iptal edilen numara boşta kalır.
- Durumlar: `ready`, `active`, `blocked`, `done`, `cancelled`. Başlayan iş ilk kalıcı kayıtta `active` olur; engelde `blocked`, kullanıcı iptalinde `cancelled`, kanıtlı kapanışta `done`. `cancelled`, `done` sayılmaz.
- Proje dışı tekil işin dosyası durum klasörleri arasında taşınır (`backlog/tasks/<durum>/`); proje kapsamındaki işin ayrıntısı proje defterinde durur.
- Defter kutuları kanıt geldikçe işaretlenir, sonda topluca kapatılmaz: `A` analiz, `T` kullanıcı onayı, `K` kod + build, `D` asgari kanıt (test çıktısı).
- `T` kutusu yalnız kullanıcının açık onayıyla işaretlenir.
- Her task bir gereksinime bağlanır (G-, R-, N- numarası) ve tek oturumda bitecek büyüklükte tutulur.
- Her defterin son satırı Git kapanış task'idir (`git-closure-rules.md`).
- Proje kapanırken proje `README.md`, `projects/README.md` dizini ve `TODO` görünümü aynı commit'te eşleşir.

## Denetim

- Task dosyası üst verisinde `id`, `status`, `priority`, `owner_agent`, `code_impact`, `knowledge_impact`, `created`, `updated` dolu.
- Dosyanın bulunduğu klasör `status` alanıyla aynı.
- `D` işaretli satırın kanıt sütununda komut ve sonucu yazılı.

## İhlal Davranışı

- Kanıtsız `D`, onaysız `T`, klasör/durum uyuşmazlığı: teslim bloklanır.
