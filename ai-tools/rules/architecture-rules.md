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
| `BitsOtoTrade.Domain` | İş kuralları: kullanıcı, hesap, izleme listesi, mum, uyarı, işlem günü, pozisyon, emir; risk (R-01–R-15); seans ve piyasa kuralları | Yok (yalnız BCL) |
| `BitsOtoTrade.Analysis` | Göstergeler, formasyon dedektörleri, pivot bulucu, uyarı puanlayıcı, genel durum özeti | Domain |
| `BitsOtoTrade.Application` | Analiz döngüsü, uyarı yaşam döngüsü, işlem motoru, mum toplayıcı; portlar (arayüzler), `ISaat` | Domain, Analysis |
| `BitsOtoTrade.Infrastructure` | EF Core + PostgreSQL depoları, RLS kapsamı, sır kasası, giden bildirim kuyruğu | Application |
| `BitsOtoTrade.Adapters.Simulation` | Sanal aracı kurum, yapay veri, CSV içe aktarma | Application |
| `BitsOtoTrade.Adapters.Notifications` | Tarayıcı bildirimi, e-posta, (sonra) SMS ve mobil anlık bildirim | Application |
| `BitsOtoTrade.Adapters.<Kurum>` | Gerçek veri; 2. fazda emir | Application |
| `BitsOtoTrade.Contracts` | API istek/yanıt modelleri, tipli API istemcisi | Yok (yalnız BCL) |
| `BitsOtoTrade.Api` | Sürümlü REST (/api/v1), SignalR hub, kimlik doğrulama | Application, Infrastructure, Contracts |
| `BitsOtoTrade.Worker` | Arka plan servisi: analiz, uyarı, Demo/işlem, bildirim gönderimi, gece bakımı | Application, Infrastructure, adapterlar |
| `BitsOtoTrade.Ui` | Ortak Razor bileşenleri (web ve mobil) | Contracts |
| `BitsOtoTrade.Web` | Web istemcisi (Blazor, PWA) | Ui, Contracts |
| `BitsOtoTrade.Mobile` (1. fazdan sonra) | .NET MAUI Blazor Hybrid istemcisi | Ui, Contracts |
| `tests/BitsOtoTrade.UnitTests` | Domain, Analysis, Application testleri; Ui bileşen testleri (bUnit) | Domain, Analysis, Application, Simulation, Notifications, Ui, Contracts |
| `tests/BitsOtoTrade.IntegrationTests` | PostgreSQL, RLS, API ve uçtan uca gün testleri | Hepsi |

## Zorunlu Kurallar

- Bağımlılık yönü yalnız içe doğrudur: Domain hiçbir projeye, Application yalnız Domain ve Analysis'e başvurur. İstemciler (Ui, Web, Mobile) yalnız Contracts'a başvurur.
- Domain ve Application; EF Core, ASP.NET, HTTP istemcisi ya da aracı kurum SDK'sına başvurmaz.
- Dış dünya (veritabanı, aracı kurum, piyasa verisi, saat) Application'daki bir port arayüzüyle soyutlanır; somut sınıf adapter projesindedir.
- Demo ve Canlı aynı motoru ve aynı risk kurallarını kullanır; fark yalnız adapterdadır. Motor içinde `if (canli)` dallanması yoktur.
- İstemciler (web, mobil) yalnız API'yi çağırır; veritabanına, Application'a ya da motora doğrudan erişmez. API ayar ve komutu veritabanına yazar, Worker okur (K-025).
- API sürümlüdür (`/api/v1`); yayımlanmış bir sürümde uyumu bozan değişiklik yapılmaz, yeni sürüm açılır.
- Yeni proje eklemek ya da bu tablodaki referans izinlerini değiştirmek `architect` rolü ve kullanıcı onayı ister.

## Denetim

- `*.csproj` dosyalarındaki `ProjectReference` satırları tablodaki izinlerle karşılaştırılır.
- Domain/Application `*.csproj` içinde `Microsoft.EntityFrameworkCore`, `Microsoft.AspNetCore`, `Npgsql` paket referansı aranır.
- Motor kodunda `HesapTuru.Canli` karşılaştırması aranır.

## İhlal Davranışı

- İzinsiz proje referansı ya da Domain/Application'da altyapı paketi: teslim bloklanır.
