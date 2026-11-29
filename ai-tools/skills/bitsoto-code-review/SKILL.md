---
name: bitsoto-code-review
description: BitsOtoTrade'de bir diff'i, commit'i ya da dosyayı doğruluk, gerileme, güvenlik ve kural uyumu açısından inceler; bulguları önem sırasıyla raporlar, düzeltme yapmaz. "İncele, review, bu commit doğru mu, güvenli mi" isteklerinde ve /incele komutunda tetiklenir; bitsoto-verify'ın inceleme aşamasında koşullu çağrılır. Düzeltmeyi bitsoto-feature'a bırakır.
---

# BitsOtoTrade Code Review

Değişikliği kanıtla inceler; dosya değiştirmez.

## Mode Selection

| Mode | Kapsam | Command |
|---|---|---|
| `diff` | İş dalı ile `main` arasındaki fark ya da verilen commit | `flows/review-flow.md` |

## Zorunlu ve Koşullu Kaynaklar

- Her çalışmada: `ai-tools/AGENTS.md` kırmızı çizgileri.
- Değişen yola göre: `rules/INDEX.md` `Routing` tablosundan ilgili kural dosyaları.

## Uygulama ve Kapanış

1. `flows/review-flow.md` kontrol sırası.
2. Her bulgu: önem (`Kritik`/`Uyarı`/`Bilgi`), dosya:satır, sorun, somut başarısızlık senaryosu, önerilen düzeltme.
3. Bulgu yoksa "bulgu yok" ve neyin kontrol edildiği.

Çıktı: `Rol rehberi: <rol> | Birincil skill: bitsoto-code-review | Etki: read-only`, bulgu listesi (en ciddi önce).

## Sınırlar

- Dosya değiştirmez, commit atmaz.
- Zevk/biçim tercihini `Kritik` diye işaretlemez; kurala ya da somut hataya dayanmayan bulgu `Bilgi`dir.
