---
name: bitsoto-ask
description: BitsOtoTrade hakkında değişiklik yapmadan soru yanıtlar ve durum özeti verir. "Nerede, neden, nasıl çalışıyor, durum ne, hangi task'tayız" gibi sorularda ve /sor, /durum komutlarında tetiklenir. Önce bilgi tabanı ve plan kayıtlarına, yetmezse koda bakar. Dosya yazmaz; analiz gerekiyorsa bitsoto-analysis'e, değişiklik gerekiyorsa bitsoto-feature'a devreder.
---

# BitsOtoTrade Ask

Değişiklik yapmadan, kanıta dayalı kısa yanıt verir.

## Mode Selection

| Mode | Kapsam | Command |
|---|---|---|
| `soru` | Kod, kural, mimari ya da süreç sorusu | `flows/ask-flow.md` |
| `durum` | Proje/task durumu, sıradaki adım, açık sorular | `flows/ask-flow.md` (§Durum) |

## Zorunlu ve Koşullu Kaynaklar

- Her çalışmada: `ai-tools/AGENTS.md` kırmızı çizgileri.
- Kod ya da modül sorusu: `knowledge/INDEX.md` üzerinden tek rota (`kb-slice.py`).
- Durum sorusu: `projects/README.md`, ilgili `PRJ-*/README.md` defteri, `backlog/TODO-*.md`.
- Ürün kapsamı sorusu: `strategy/bitsoto-platform/` ve analiz dokümanı.

## Uygulama ve Kapanış

1. Soruyu tek cümleyle yeniden ifade et; kapsam belirsizse tek soru sor.
2. Kaynağı en dar yerden aç: bilgi tabanı rotası → defter → kod.
3. Yanıtı ilk cümlede ver; ardından kanıt (dosya yolu ve satır, ya da defter satırı).
4. Bilgi tabanında bulunamayan ama koddan doğrulanan bilgiyi `notes/inbox.md`ye "KB boşluğu" olarak önermek için kullanıcıya söyle; kendin yazma.

Çıktı: `Rol rehberi: <rol> | Birincil skill: bitsoto-ask | Etki: read-only`, yanıt, kanıt listesi.

## Sınırlar

- Dosya yazmaz, komut çalıştırmaz (`git log`, `git status`, okuma komutları hariç).
- Derin inceleme, hata ayıklama, karşılaştırma → `bitsoto-analysis`.
- Değişiklik isteği → `bitsoto-feature`; plan isteği → `bitsoto-plan`.
