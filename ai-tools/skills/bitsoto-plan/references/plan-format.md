# Plan Biçimi (şema otoritesi)

Proje defteri `projects/PRJ-<no>-<slug>/README.md` bu bölümleri bu sırayla taşır:

```markdown
# <Proje Başlığı>

## Proje Hafızası
- ID: `PRJ-0001` | Ana Task: `DEV-0001` | Durum: `ready` | Öncelik: `P1` | Workstream: `development`
- Created / Updated: `YYYY-MM-DD HH:mm` / `YYYY-MM-DD HH:mm`. Owner: `project-planner`
- İlerleme: `Tasks: 0/5`
- <Tarihli satırlar: ne yapıldı, hangi commit, hangi karar.>

## Hedef
## Kapsam
## Kapsam Dışı
## Bağlı Gereksinimler
- G-xx, R-xx, N-xx (analiz dokümanı)
## Stratejik Hizalama
- Sonuç: `Go` | `Conditional Go` (koşullar) | `No-Go`
## Mevcut Durum
## Hedef Tasarım
## Kararlar
- K-1 (kullanıcı, YYYY-MM-DD): <karar>
## Bağımlılık Sırası
## Ajan ve Skill Atamaları
## Uygulama Task Listesi
- [ ] T01 <başlık> -> Rol: <rol> -> Skill: <skill> -> Kontrol: <doğrulama>

## Durum Ledger
| # | Alt madde | Ön koşul | Kabul kriteri / doğrulama | Risk | A | T | K | D |
|---|---|---|---|---|---|---|---|---|
| T01 | <kapsam + ana kaynak yüzeyi> | - | <komut/test/kanıt> | Düşük | [ ] | [ ] | [ ] | [ ] |
| Tnn | Git kapanışı: commit-only, teslim/onay | T01-T.. | `git status` temiz, makbuz, kullanıcı `git log` eşleşmesi | Düşük | [ ] | [ ] | [ ] | [ ] |

## D Kanıt Planı
| Task | D-Min (zorunlu) | D-Plus önerisi | D-Plus kararı |
|---|---|---|---|

## Task Detayları
## Doğrulama Kapısı
## Riskler ve Açık Sorular
```

Kutular: `A` analiz bitti (strateji sonucu dahil) · `T` kullanıcı onayladı · `K` kod/belge tamam, build geçti · `D` asgari kanıt hedef davranışı doğruladı. Kutular kanıt geldikçe işaretlenir.

`projects/README.md` durum tabloları: `In Progress`, `Ready`, `Blocked`, `Idea`, `Cancelled`, `Done`. Sütunlar: ID, Proje, Açılış, Workstream, İlerleme (`Tasks: x/y`), Öncelik, Sıra, Ana Task, Sonraki Adım, Detay.
