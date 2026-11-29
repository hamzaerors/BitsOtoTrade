# KB Write Flow

## Yaz

1. Modül klasörü: `knowledge/modules/<modül>/` (planlananlar: `domain-risk`, `patterns`, `engine`, `broker-adapters`, `persistence`, `worker`, `web`).
2. En az `INDEX.md`, `overview.md` (amaç ve sınır), `business-rules.md` (R-/G- bağlantılı iş kuralları); gerekirse `entities.md`, `flows.md`, `tests.md`, `gotchas.md`.
3. Her iddia kaynağa bağlı: `src/...:satır` ya da test adı. Kod ile analiz dokümanı ayrışıyorsa ikisini de yaz ve `Açık Soru` aç.
4. Üst veri: `last_verified_commit` = okunan kaynağın commit'i (`git rev-parse --short HEAD`).
5. `knowledge/INDEX.md` rotası; `kb-audit.py`.

## Etki

1. `py -3 ai-tools/scripts/kb/kb-impact.py` → etkilenen dosyalar.
2. Her biri için değişen kaynağı oku; sonuç:
   - `updated`: sayfa yeni davranışa göre düzeltildi, üst veri yenilendi.
   - `not-required`: değişiklik sayfadaki hiçbir iddiayı etkilemiyor; kanıtı (hangi satırlara bakıldı) yaz.
   - `blocked`: karar ya da bilgi eksik; nedenini ve kimi beklediğini yaz.
3. Sonuç listesini feature kapanışına ver.
