---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/rules/architecture-rules.md
id: BITSOTO-RULE-DATABASE
scope:
  - src/BitsOtoTrade.Infrastructure/**
applies_to:
  - database
  - backend
severity: Kritik
owner: database-architect
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Database Rules

## Zorunlu Kurallar

- Veritabanı PostgreSQL 17; erişim EF Core + Npgsql ile. Şema değişikliği yalnız EF Core migration ile yapılır.
- Tablo ve sütun adları snake_case'tir (`islem_gunleri`, `gun_basi_bakiye`).
- Hesaba ait her tablo `hesap_id` sütunu taşır ve aynı migration içinde Row-Level Security alır: `ENABLE` + `FORCE ROW LEVEL SECURITY` + okuma ve yazmayı kapsamla sınırlayan policy.
- Her bağlantı açılışında hesap kapsamı oturum ayarıyla verilir; kapsamsız bağlantı hiçbir satır görmez.
- Uygulama yalnız kısıtlı `bitsoto_uygulama` kullanıcısıyla bağlanır; superuser ya da BYPASSRLS yetkili kullanıcıyla bağlanmaz. Migration'ları tablo sahibi `bitsoto_sahip` uygular (`src/BitsOtoTrade.Infrastructure/Veri/Kurulum/roller.sql`).
- Para ve fiyat `numeric(20,6)`; zamanlar UTC olarak `timestamptz` (teknik analiz, K-026), ekranda İstanbul saatine çevrilir; ayarlar, uyarı bileşenleri ve formasyon noktaları `jsonb`.
- Mum tablosu ay bazında bölümlenir; bölüm `mum_bolumu_hazirla(ay)` ile açılır, saklama süresi dolunca `mum_bolumu_kaldir(ay)` ile kaldırılır.
- Ham SQL yalnız parametreli yazılır; değer string birleştirmeyle sorguya eklenmez.
- Depolar her çağrıda kısa ömürlü `DbContext` açar (fabrika üzerinden); bir `DbContext` iş parçacıkları arasında paylaşılmaz.
- Yıkıcı işlem (DROP, TRUNCATE, toplu DELETE, migration geri alma) yalnız kullanıcının açık onayıyla.

## Denetim

- Her yeni migration'da `hesap_id` sütunlu tablo için `FORCE ROW LEVEL SECURITY` ve `CREATE POLICY` aranır.
- Entegrasyon testinde: başka hesabın satırı okunamaz, değiştirilemez, onun adına yazılamaz; kapsamsız bağlantı 0 satır görür; bağlantı kullanıcısı `rolsuper`/`rolbypassrls` değildir.
- `ExecuteSqlRaw`/`FromSqlRaw` çağrılarında string birleştirme ya da `$"` enterpolasyonu aranır.

## İhlal Davranışı

- RLS'siz hesap tablosu, yönetici kullanıcıyla bağlantı, parametresiz ham SQL: teslim bloklanır.
