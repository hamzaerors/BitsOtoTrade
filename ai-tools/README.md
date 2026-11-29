# BitsOtoTrade ai-tools

`ai-tools/`, AI ajanının bu projede nasıl çalışacağını belirleyen her şeyin tek fiziksel alanıdır:
kurallar, roller, skill'ler, komut kaydı, bilgi tabanı, strateji, plan ve iş takibi, şablonlar ve
bunları denetleyen scriptler. Ürün kodu (`src/`, `tests/`) ya da çalışma zamanı ayarı değildir.

Kurulum rehberi ve aşama durumu: [knowledge/tools/ai-tools-kurulum-rehberi.md](knowledge/tools/ai-tools-kurulum-rehberi.md)

## Tek Otoriteler

| Soru | Tek otorite |
|---|---|
| Her istekte hangi kurallarla çalışılır, istek nasıl yönlendirilir? | `AGENTS.md` |
| Hangi slash komutu hangi skill'e, hangi risk sınıfına ait? | `registry/registry.yaml` |
| Bir iş nasıl yapılır (adımlar, kapanış)? | `skills/bitsoto-<skill>/SKILL.md` ve onun `flows/` dosyaları |
| Hangi kurala uymak zorunlu, hangi rol önce neyi okur? | `rules/INDEX.md` |
| Kod, modül ya da süreç hakkında doğrulanmış bilgi | `knowledge/INDEX.md` üzerinden ilgili yaprak |
| Ürün nereye gidiyor, bu iş ona uyuyor mu? | `strategy/bitsoto-platform/` |
| Büyük işin planı ve defteri | `projects/PRJ-*/README.md` |
| Tekil iş ve durumu | `backlog/tasks/<durum>/` ve `backlog/TODO-*.md` |
| Genel ilerleme görünümü | `py -3 ai-tools/scripts/pano/build_pano.py` → `.temp/pano/index.html` (defterlerden üretilir, elle düzenlenmez) |
| Ürün gereksinimleri (G-, R-, N- numaraları) | BistBot Analiz Dokümanı; özeti `strategy/bitsoto-platform/05-capability-map.md` |

## Nereye Ne Yazılır

| Bilgi türü | Hedef |
|---|---|
| Her istekte geçerli kısa kural, kırmızı çizgi | `AGENTS.md` (100 satırı geçmez) |
| Rol odağı ve önce okunacak kural | `rules/INDEX.md` `## Roller` tablosuna tek satır |
| Zorunlu, denetlenebilir ürün kodu kuralı | `rules/<alan>-rules.md` |
| Uzun skill akışı | `skills/bitsoto-<skill>/flows/<mod>-flow.md` |
| Skill'e özgü koşullu sözleşme ya da kontrol listesi | `skills/bitsoto-<skill>/references/` |
| Slash niyeti ve risk sınıfı | `registry/registry.yaml` |
| Açıklayıcı mimari bilgi | `knowledge/architecture/` |
| Modül davranışı, iş kuralı, veri modeli | `knowledge/modules/<modül>/` |
| Tuzak ve yerel ortam sorunu | `knowledge/gotchas/` |
| Ürün yönü, açık stratejik soru | `strategy/bitsoto-platform/` (`07-open-questions.md`) |
| Büyük plan | `projects/PRJ-*/README.md` |
| Tekil iş | `backlog/tasks/ready/DEV-*.md` ya da `KB-*.md` |
| Ham not, fikir | `notes/inbox.md` (kanonik değil) |
| Sır şablonu | `.secrets/*.template.json` (gerçek değer asla) |
