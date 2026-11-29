---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/README.md
owner: architect
last_verified_commit: 3c8f0d4
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# BitsOtoTrade için AI Tools Kurulum Rehberi

Bu rehber, genel "AI Tools Yapısı: Kurulum Rehberi" belgesinin BitsOtoTrade'e uyarlanmış hâlidir.
Proje: Borsa İstanbul'da formasyon tabanlı, risk kurallarıyla sınırlı gün içi al-sat botu.
Ürün gereksinimleri analiz dokümanındadır; bu rehber yalnız AI ajanının projede **nasıl çalışacağını** kurar.

Yer tutucular bu projede şöyle doldurulur:

| Yer tutucu | Değer |
|---|---|
| `<PROJE>` | BitsOtoTrade |
| `<proje>` (skill öneki) | `bitsoto` |
| `<PROJE_DIR>` | `C:\Özel Projeler\BitsOtoTrade` |
| `<PROJE_AI_TOOLS_DIR>` | `C:\Özel Projeler\BitsOtoTrade\ai-tools` (ortam değişkeni: `BITSOTO_AI_TOOLS_DIR`) |
| İletişim dili | Türkçe |

## 1. Kaynak rehberden bilinçli farklar

| Konu | Kaynak rehber | BitsOtoTrade | Neden |
|---|---|---|---|
| Git kapanışı | Varsayılan "commit ve push", main'e otomatik birleştirme | Varsayılan **commit-only** (iş dalında). Merge, push, rebase yalnız kullanıcının açık onayıyla | Kullanıcı kuralı: "merge yapılmasın", geliştirme yerelde |
| Çok oturumlu çalışma (Aşama 7) | Koordinatör + yürütücü oturumlar, pano, otomasyon | Kurulmaz | Tek geliştirici, tek oturum |
| Bilgi tabanı modülleri | Mevcut koddan çıkarılır | Kod yazıldıkça açılır; başlangıçta yalnız mimari ve sözlük | Projede henüz kod yok |
| Strateji klasörü | Ürün stratejisi, GTM | Amaç, kapsam, risk politikası, canlıya geçiş ölçütü, açık sorular; GTM yok | Kişisel kullanım, pazara çıkış yok |
| Scriptler | `python3` | Windows'ta `py -3` | Çalışma ortamı Windows |
| Ek etki sınıfı | 5 sınıf | 5 sınıf + **canlı hesap kuralı**: gerçek parayla emir gönderebilen her değişiklik `deploy` gibi açık onay ister | Gerçek para riski |
| Skill kümesi | 14 skill | Çekirdek 7; `ui-ux`, `gtm`, `koordinator`, `voice-interaction`, `prompt-enhancer` yok | İhtiyaç yok; gerekirse eklenir |
| Proje sahipleri | Ekip | Tek kullanıcı: tüm "kullanıcıya kalan" kararlar sende | — |

## 2. Etki sınıfları ve onay

| Sınıf | Örnek | Onay |
|---|---|---|
| `read-only` | Soru-cevap, analiz, kod inceleme | Gerekmez |
| `artifact-write` | Plan, task, bilgi tabanı, kural dosyası | Plan onaylıysa gerekmez |
| `product-write` | `src/`, `tests/`, migration, ayar | Task onaylı olmalı |
| `runtime` | Worker/Web çalıştırma, PostgreSQL üzerinde komut | Her seferinde açık onay |
| `deploy` | Windows servisi kurma, VPS, **canlı hesabı açma veya canlı emir yolunu değiştirme** | Her seferinde açık onay |

Merge, push, rebase, yıkıcı veritabanı işlemi (DROP, TRUNCATE, migration geri alma) ve sır işlemi sınıftan bağımsız olarak ayrıca açık onay ister.

## 3. Kırmızı çizgiler (ai-tools/AGENTS.md'ye girer)

1. Canlı (gerçek para) hesapta emir gönderebilen kod, ayar ya da hesap açma işlemi kullanıcının açık onayı olmadan yapılmaz. Canlı mod varsayılan kapalıdır.
2. Risk kuralları (R-01–R-15) gevşetilmez, atlanmaz, devre dışı bırakılmaz. Değeri değiştiren her iş kullanıcı onayı ve testle yapılır.
3. Gerçek sır (API anahtarı, şifre, bağlantı dizesi) repoya, log'a, task dosyasına, sohbete yazılmaz. Yalnız `dotnet user-secrets`, şifreli kasa ve `ai-tools/.secrets/*.template.json`.
4. Veritabanında hesap yalıtımını (RLS) aşan erişim yapılmaz: yönetici kullanıcıyla uygulama bağlantısı, policy kaldırma, BYPASSRLS yok.
5. `main` üzerinde geliştirme yapılmaz. Merge, push, rebase, force push yalnız kullanıcının açık onayıyla.
6. Şema değişikliği yalnız EF Core migration ile; elle `ALTER TABLE` yok (RLS migration'ları içindeki SQL hariç).
7. Yapay ya da demo veri gerçek piyasa verisi gibi sunulmaz; ekranda ve raporda "yapay" etiketi kalır.
8. Kanıtsız kapanış yok: `dotnet build` ve `dotnet test` çıktısı olmadan iş tamamlandı sayılmaz.

## 4. Giriş zinciri

```text
C:\Özel Projeler\BitsOtoTrade\CLAUDE.md        → tek satır: @AGENTS.md
C:\Özel Projeler\BitsOtoTrade\AGENTS.md        → kısa kök loader
ai-tools\AGENTS.md                             → her istekte okunan çalışma kuralları
ai-tools\skills\bitsoto-<skill>\SKILL.md       → seçilen tek skill
skill'in seçtiği flow / reference              → yalnız koşulu oluşanlar
ilgili knowledge yaprağı                       → yalnız gerekirse
```

## 5. Dizin ağacı (hedef)

```text
C:\Özel Projeler\BitsOtoTrade\
├── AGENTS.md, CLAUDE.md
├── .claude\skills  → ai-tools\skills   (Windows: dizin bağlantısı, setup.ps1 kurar)
├── .agents\skills  → ai-tools\skills
├── BitsOtoTrade.slnx, src\, tests\     ürün kodu (Aşama 1'de yok, task planıyla gelir)
└── ai-tools\
    ├── AGENTS.md, README.md, .gitignore, setup.ps1
    ├── .secrets\      yalnız *.template.json
    ├── .temp\         git dışı; doğrulama makbuzları
    ├── skills\        bitsoto-ask, -analysis, -feature, -plan, -verify, -code-review, -kb-writer
    ├── registry\      registry.yaml, red-line-policy.json, retention-policy.json
    ├── rules\         INDEX.md + kural dosyaları
    ├── knowledge\     INDEX.md, glossary.md, architecture\, modules\, workflows\, gotchas\, tools\
    ├── strategy\      bitsoto-platform\01-07
    ├── projects\      PRJ-* plan defterleri
    ├── backlog\       TODO görünümleri, tasks\ready|active|blocked|done|cancelled
    ├── templates\     prd, design, code-analysis, skill sözleşmesi, release-note
    ├── scripts\       maintenance\ (validator, testler), kb\ (kb-slice, kb-impact, kb-audit)
    ├── notes\         inbox.md (kanonik değil)
    ├── git-hooks\     pre-commit
    └── ignore-patterns\
```

Windows'ta sembolik bağlantı yönetici yetkisi ister; `setup.ps1` bunun yerine dizin bağlantısı (`mklink /J`) kurar.

## 6. Roller

Ürün kodunun gerçek alanlarından çıkarıldı. Rol bir okuma rehberidir, ayrı ajan değildir.

| Rol ID | Niyet | Önce okunacak kural (Aşama 2'de yazılır) |
|---|---|---|
| `architect` | Katmanlar, bağımlılık yönü, yeni proje/adapter | `architecture-rules.md` |
| `trading-domain-specialist` | Formasyonlar, risk kuralları R-01–R-15, seans, emir yaşam döngüsü | `trading-domain-rules.md` |
| `backend-specialist` | Worker, Application, aracı kurum ve veri adapterları | `development-rules.md` |
| `database-architect` | PostgreSQL, EF Core, migration, RLS | `database-rules.md` |
| `frontend-specialist` | Blazor + MudBlazor paneli, grafikler | `ui-rules.md` |
| `security-specialist` | Sırlar, şifreli kasa, login/2FA, RLS sınırları | `security-rules.md` |
| `test-engineer` | Birim, entegrasyon, sanal saatli gün testleri | `testing-rules.md` |
| `devops-engineer` | Kurulum betikleri, Windows servisi, VPS, CI | `development-rules.md` |
| `debugger` | Hata ayıklama, log ve olay inceleme | `development-rules.md` |
| `project-planner` | Plan defteri, task kırılımı | `project-lifecycle-rules.md` |
| `product-owner` | Kapsam, öncelik, analiz dokümanıyla uyum | `strategy-alignment-rules.md` |

Kural dosyaları: ürün kodu için `development`, `architecture`, `trading-domain`, `database`, `security`, `testing`, `ui`; süreç için `git-closure`, `knowledge`, `project-lifecycle`, `strategy-alignment`. Çok ajanlı çalışma kuralları yazılmaz.

## 7. Git kapanışı (uyarlanmış)

1. Her iş kendi dalında: `is/<task-id>-<kısa-ad>`, örn. `is/DEV-0003-risk-kapisi`. `main` yalnız birleştirme hedefidir.
2. İş dalında `dotnet build`, `dotnet test`, bilgi tabanı etkisi ve `git diff --check` geçer; değişiklik commit edilir.
3. **Varsayılan kapanış: `commit-only`.** Defterde `closure=retained(onay bekliyor)` yazılır.
4. Kullanıcı "birleştir" derse: doğrulama makbuzu kontrol edilir, `git merge --ff-only` ile `main`e alınır. Push yalnız ayrıca "push" denirse.
5. Bulut oturumunda çalışan bir Claude kodu doğrudan bu klasöre yazamaz. Bu durumda iş `git format-patch` ile tek bir `.patch` dosyası olarak teslim edilir ve kullanıcı `git am` ile kendi iş dalına uygular. Her teslimde beklenen test sayısı yazılır; kullanıcı kendi çıktısıyla karşılaştırır.

## 8. Bilgi tabanı (başlangıç)

Projede henüz kod olmadığı için `knowledge/` şu dosyalarla başlar; modül klasörleri kod yazıldıkça, aynı task içinde açılır:

- `INDEX.md`: yönlendirme tablosu (Route ID, Niyet, Primary, Named conditionals, Stop)
- `glossary.md`: formasyon adları, R-kuralları, gün başı bakiye, koruma çizgisi, kâr kilidi, mutabakat, Demo/Canlı
- `architecture/overview.md`: analiz dokümanındaki mimari (çekirdek, adapterlar, Worker, Web, PostgreSQL, anahtar kasası)
- `tools/ai-tools-kurulum-rehberi.md`: bu dosya

Planlanan modüller: `domain-risk`, `patterns`, `engine`, `broker-adapters`, `persistence`, `worker`, `web`.

## 9. Strateji

`strategy/bitsoto-platform/` analiz dokümanından beslenir. Bilinmeyen bilgi uydurulmaz:

| Dosya | Kaynak |
|---|---|
| `01-purpose.md` | Analiz: Amaç ve kapsam |
| `02-vision.md` | Kullanıcıya sorulur (açık soru) |
| `03-strategy.md` | Analiz: Demo → küçük tutarla canlı yaklaşımı |
| `04-current-state.md` | Proje sıfırdan başlıyor |
| `05-capability-map.md` | Analiz: G-01–G-17 |
| `06-roadmap.md` | Task planı onaylanınca |
| `07-open-questions.md` | Analiz: Açık sorular (Q-001…) |
| `08-decision-principles.md` | "Ana para kârdan önce gelir", "emin değilsen alım yapma" gibi ilkeler |

## 10. Kalite kapıları

| Ne değişti | Koşacak denetim |
|---|---|
| `ai-tools\**` yapısı | `py -3 -B ai-tools\scripts\maintenance\validate_ai_tools.py .` |
| Bakım scriptleri | `py -3 -B -m unittest discover -s ai-tools\scripts\maintenance\tests -p "test_*.py"` |
| Yönlendirme davranışı (rol, skill, komut, onay) | `py -3 -B ai-tools\scripts\maintenance\evals\validate_behavior_fixtures.py` |
| Her istekte yüklenen dosyalar | `py -3 -B ai-tools\scripts\maintenance\context_budget.py .` (artış bilinçliyse `--update-baseline`) |
| `src\**` | `dotnet build` + `dotnet test` + `py -3 ai-tools\scripts\kb\kb-impact.py` |
| `ai-tools\knowledge\**` | `py -3 ai-tools\scripts\kb\kb-audit.py` |
| `ai-tools\scripts\kb\**` | `py -3 -B -m unittest discover -s ai-tools\scripts\kb\tests -p "test_*.py"` |
| Her commit | `ai-tools\git-hooks\pre-commit`: geçici dosya + kırmızı çizgi; `ai-tools` değiştiyse validator; bilgi tabanı ya da `src` değiştiyse kb-audit. `setup.ps1` etkinleştirir |

Ön koşul: Python 3.12 (`winget install Python.Python.3.12`), .NET 10 SDK, Git, PostgreSQL 17.

## 11. Kurulum sırası

Her aşamanın sonunda durulur, yazılanlar özetlenir ve devam için onay alınır.

| Aşama | İçerik | Durum |
|---|---|---|
| 1 | `ai-tools\` iskeleti, `README.md`, kök `AGENTS.md` + `CLAUDE.md`, `ai-tools\AGENTS.md`, `.gitignore` | Tamam |
| 2 | `rules\INDEX.md`, 11 kural dosyası, rol tablosu | Tamam |
| 3 | 7 çekirdek skill, `registry.yaml`, keşif bağlantıları (`setup.ps1`), skill sözleşmesi | Tamam |
| 4 | `knowledge\INDEX.md`, `kb-slice.py`, mimari ve sözlük, boşluk envanteri, `kb-impact.py`, `kb-audit.py` ve birim testleri | Tamam |
| 5 | `strategy\bitsoto-platform\01-08`, `backlog\`, `projects\`, plan biçimi | Tamam |
| 6 | Validator, birim testler, davranış senaryoları, bağlam bütçesi, pre-commit | Tamam |
| 7 | Çok oturumlu çalışma | Kurulmayacak (yalnız ilerleme panosu alındı: `scripts\pano\build_pano.py`, şablon `templates\progress-board\`) |

Ürün kodu (`src\`, `tests\`) bu kurulumun parçası değildir; Aşama 5'te açılan task planıyla, analiz dokümanındaki açık sorular yanıtlandıktan sonra yazılır.
