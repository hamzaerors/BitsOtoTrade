---
source_paths:
  - ai-tools/AGENTS.md
  - BitsOtoTrade.slnx
id: BITSOTO-RULE-ARCHITECTURE
scope:
  - src/**/*.csproj
  - BitsOtoTrade.slnx
applies_to:
  - architecture
  - backend
severity: Kritik
owner: architect
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Architecture Rules

Hedef çözüm yapısı (proje adları bu kurallarla bağlayıcıdır; yeni proje bu tabloya önce eklenir):

| Proje | Sorumluluk | Referans verebileceği projeler |
|---|---|---|
| `BitsOtoTrade.Domain` | İş kuralları: risk, gün, emir, hesap, seans, formasyon kaydı | Yok (yalnız BCL) |
| `BitsOtoTrade.Patterns` | Formasyon dedektörleri | Domain |
| `BitsOtoTrade.Application` | Motor, portlar (arayüzler), `ISaat` | Domain, Patterns |
| `BitsOtoTrade.Infrastructure` | EF Core + PostgreSQL depoları, RLS kapsamı, şifreli kimlik kasası | Application |
| `BitsOtoTrade.Adapters.Simulation` | Sanal aracı kurum, yapay piyasa verisi | Application |
| `BitsOtoTrade.Adapters.<Kurum>` | Gerçek aracı kurum ve veri adapterı | Application |
| `BitsOtoTrade.Worker` | Arka plan motoru, yönetim komutları | Application, Infrastructure, adapterlar |
| `BitsOtoTrade.Web` | Blazor paneli (okur, ayar yazar) | Application, Infrastructure, adapterlar |
| `tests/BitsOtoTrade.UnitTests` | Domain, Patterns, Application testleri | Domain, Patterns, Application, Simulation |
| `tests/BitsOtoTrade.IntegrationTests` | PostgreSQL ve uçtan uca gün testleri | Hepsi |

## Zorunlu Kurallar

- Bağımlılık yönü yalnız içe doğrudur: Domain hiçbir projeye, Application yalnız Domain ve Patterns'a başvurur.
- Domain ve Application; EF Core, ASP.NET, HTTP istemcisi ya da aracı kurum SDK'sına başvurmaz.
- Dış dünya (veritabanı, aracı kurum, piyasa verisi, saat) Application'daki bir port arayüzüyle soyutlanır; somut sınıf adapter projesindedir.
- Demo ve Canlı aynı motoru ve aynı risk kurallarını kullanır; fark yalnız adapterdadır. Motor içinde `if (canli)` dallanması yoktur.
- Web, motoru doğrudan çağırmaz; ayar ve komutu veritabanına yazar, Worker okur.
- Yeni proje eklemek ya da bu tablodaki referans izinlerini değiştirmek `architect` rolü ve kullanıcı onayı ister.

## Denetim

- `*.csproj` dosyalarındaki `ProjectReference` satırları tablodaki izinlerle karşılaştırılır.
- Domain/Application `*.csproj` içinde `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`, `Npgsql` paket referansı aranır.
- Motor kodunda `HesapTuru.Canli` karşılaştırması aranır.

## İhlal Davranışı

- İzinsiz proje referansı ya da Domain/Application'da altyapı paketi: teslim bloklanır.
