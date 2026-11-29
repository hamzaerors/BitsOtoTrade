---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/knowledge/tools/ai-tools-kurulum-rehberi.md
id: BITSOTO-RULE-INDEX
owner: architect
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Kurallar ve Roller

Bu dosya tam yüklenmez: `kb-slice.py` ile `Routing` ya da `Roller` tablosundan tek satır seçilir.
Kural dosyaları yalnız zorunlu ve denetlenebilir kural taşır; açıklayıcı bilgi `knowledge/` altındadır.

## Routing

| Route ID | Niyet | Durum | Primary | Stop |
|---|---|---|---|---|
| development | Her kod değişikliği: dil, isimlendirme, paket, log, async | Her `product-write` | `development-rules.md` | Katman sorusu yoksa burada dur. |
| architecture | Proje/katman ekleme, bağımlılık yönü, port-adapter | Yeni proje, yeni adapter, katmanlar arası referans | `architecture-rules.md` | Mevcut katman içinde değişiklikse okuma. |
| trading-domain | Gösterge, formasyon, uyarı kuralı, risk kuralı (R-01–R-15), seans, emir, mutabakat | `Domain`, `Analysis`, `Application/Motor`, adapter emir yolu | `trading-domain-rules.md` | Yalnız UI metni değişiyorsa okuma. |
| database | Tablo, migration, RLS, EF Core eşlemesi, sorgu | `Infrastructure`, migration, SQL | `database-rules.md` | Bellek içi depo değişiyorsa okuma. |
| security | Sır, kimlik kasası, login/2FA, RLS sınırı, bağımlılık güvenliği | Sırla, kimlikle, yetkiyle, dış bağlantıyla ilgili her iş | `security-rules.md` | — (sır içeren her işte zorunlu) |
| testing | Test yazma, test projesi, entegrasyon testi | Her `product-write` kapanışı | `testing-rules.md` | — |
| ui | Blazor sayfası, bileşen, grafik | `src/*Web*/**` | `ui-rules.md` | Arka uç değişikliğinde okuma. |
| git-closure | Dal, commit, birleştirme, teslim (yama) | Her kalıcı yazımın kapanışı | `git-closure-rules.md` | — |
| knowledge | Bilgi tabanı yazımı ve etki çözümü | `src/**` ya da `ai-tools/knowledge/**` değişince | `knowledge-rules.md` | Kaynak değişmediyse okuma. |
| project-lifecycle | Task/proje durumu, numaralandırma, defter kutuları | Plan, task açma/kapama | `project-lifecycle-rules.md` | — |
| strategy-alignment | Yeni proje ya da büyük özelliğin ürün hedefine uyumu | Plan aşaması | `strategy-alignment-rules.md` | Küçük düzeltmede okuma. |

## Severity Sözlüğü

| Seviye | Anlam |
|---|---|
| `Kritik` | İhlal teslimi bloklar; düzeltilmeden commit yapılmaz. |
| `Uyarı` | Düzeltilmeli; düzeltilmezse gerekçesi task kaydına yazılır. |
| `Bilgi` | Önerilir; ihlal teslimi etkilemez. |

## Roller

Ajan her istekte tek birincil rol seçer ve bildirir. Rol karar yetkisini genişletmez.

| Rol ID | Niyet | Önce okunacak | Skill |
|---|---|---|---|
| `architect` | Katmanlar, bağımlılık yönü, yeni proje ya da adapter | `architecture-rules.md` | `bitsoto-analysis`, `bitsoto-plan`, `bitsoto-code-review` |
| `trading-domain-specialist` | Formasyonlar, risk kuralları, seans, emir yaşam döngüsü, mutabakat | `trading-domain-rules.md` | `bitsoto-analysis`, `bitsoto-feature`, `bitsoto-verify` |
| `backend-specialist` | Worker, Application, aracı kurum ve veri adapterları | `development-rules.md`; etkilenen modülün bilgi rotası | `bitsoto-analysis`, `bitsoto-feature`, `bitsoto-verify` |
| `database-architect` | PostgreSQL, EF Core, migration, RLS | `database-rules.md` | `bitsoto-analysis`, `bitsoto-feature`, `bitsoto-verify` |
| `frontend-specialist` | Blazor + MudBlazor paneli, grafikler | `ui-rules.md` | `bitsoto-feature`, `bitsoto-verify` |
| `security-specialist` | Sırlar, şifreli kasa, login/2FA, yetki sınırları | `security-rules.md` | `bitsoto-analysis`, `bitsoto-code-review` |
| `test-engineer` | Birim, entegrasyon ve sanal saatli gün testleri | `testing-rules.md` | `bitsoto-feature`, `bitsoto-verify` |
| `devops-engineer` | Kurulum betikleri, Windows servisi, VPS, CI | `development-rules.md`; `security-rules.md` | `bitsoto-feature`, `bitsoto-verify` |
| `debugger` | Hata ayıklama, log ve risk olayı inceleme | `development-rules.md` | `bitsoto-analysis`, `bitsoto-ask` |
| `project-planner` | Plan defteri, task kırılımı, sıralama | `project-lifecycle-rules.md` | `bitsoto-plan` |
| `product-owner` | Kapsam, öncelik, analiz dokümanıyla uyum | `strategy-alignment-rules.md` | `bitsoto-plan`, `bitsoto-ask` |
