# BitsOtoTrade Skill Yazım Sözleşmesi

Yeni skill, akış ya da komut eklerken uyulur. Yapısal değişiklik validator geçmeden commit edilmez (Aşama 6'dan itibaren).

## Skill

- Klasör `ai-tools/skills/bitsoto-<ad>/`; `SKILL.md` üst verisindeki `name` klasör adıyla aynıdır.
- `description` tek paragraf: ne yapar, hangi ifadelerde ve komutlarda tetiklenir, neyi yapmaz ve kime devreder. Ajan skill'i bu metne bakarak seçer.
- `SKILL.md` kısa yönlendiricidir (40–70 satır): `Mode Selection`, `Zorunlu ve Koşullu Kaynaklar`, `Uygulama ve Kapanış`, `Sınırlar`.
- Uzun akış `flows/<mod>-flow.md`; koşullu sözleşme ve kontrol listesi `references/`; deterministik yardımcı `scripts/` (kendi testiyle).
- Her skill önce `ai-tools/AGENTS.md` otoritesine bağlanır; hiçbir INDEX için "hepsini oku" demez.
- Kural kopyalanmaz; kural dosyasına link verilir.
- Çıktının ilk satırı: `Rol rehberi: <rol> | Birincil skill: <skill> | Etki: <sınıf>`.

## Komut

- Yeni komut `registry/registry.yaml` içinde tek birincil skill ile tanımlanır ve tam olarak bir risk sınıfına konur.
- `commands` listesindeki dosyalar komutun sahibi olan skill'in klasörü altındadır.
- Yardımcı skill `required_skills` + `activation` ile, referans `references` + `reference_activation` ile ve etkinleşme koşuluyla listelenir.
- Komut adı Türkçe, küçük harf, tireli (`servis-kur`).

## Rol

- Yeni rol için dosya açılmaz; `rules/INDEX.md` `## Roller` tablosuna tek satır ve `registry.yaml` `roles` listesine ad eklenir.

## Bağlam bütçesi

- Normal akışta okunan dosyaların toplamı küçük tutulur; her istekte okunan `ai-tools/AGENTS.md` 100 satırı geçmez.
- Yardımcı script varsa akışta script çalıştırılır, kaynağı okunmaz.

## Yeni skill eklemeden önce

- Mevcut skill'lerden birine mod olarak eklenebiliyorsa yeni skill açılmaz.
- Yalnız başka bir skill'i çağıran aracı skill, rol başına "uzman" skill, ortak `commands/` ya da `references/` klasörü açılmaz.
