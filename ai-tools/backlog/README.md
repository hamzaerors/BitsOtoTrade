# Backlog

Tekil işler ve iş görünümleri. Kurallar: [project-lifecycle-rules.md](../rules/project-lifecycle-rules.md).

## Numaralar

| Dizi | İş türü | Görünüm |
|---|---|---|
| `DEV-0001` | Ürün kodu, test, migration, ayar | [TODO-DEVELOPMENT.md](TODO-DEVELOPMENT.md) |
| `KB-0001` | Bilgi tabanı, kural, strateji, ai-tools | [TODO-KNOWLEDGE.md](TODO-KNOWLEDGE.md) |

Yeni numara: `backlog/` ve `projects/` içindeki en yüksek numara + 1. Numara tekrar kullanılmaz; iptal edilen boşta kalır.

## Durum klasörleri

`tasks/ready/` → `tasks/active/` → `tasks/done/`; engelde `tasks/blocked/`, iptalde `tasks/cancelled/`.
Dosya, üst verisindeki `status` ile aynı klasörde durur. Proje kapsamındaki işin ayrıntısı proje defterindedir; burada yalnız görünüm satırı olur.

## Task dosyası şablonu

`tasks/<durum>/DEV-0001-<kisa-ad>.md`:

```markdown
---
id: DEV-0001
status: ready
priority: P2
workstream: development
area: <domain-risk | patterns | engine | broker-adapters | persistence | worker | web>
owner_agent: <rol>
author: project-planner
requirements: [G-05, R-03]
code_impact: yes
knowledge_impact: yes
created: YYYY-MM-DD HH:mm
updated: YYYY-MM-DD HH:mm
---

# <Başlık>

## Proje Hafızası
- YYYY-MM-DD HH:mm: <ne oldu, hangi commit, kimin kararı>

## Hedef
## Kapsam
## Kapsam Dışı
## Kabul ölçütü (D-Min)
- <komut ve beklenen sonuç, örn. `dotnet test` → R-03 testleri geçer>
```
