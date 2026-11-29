# Plan Flow

## Proje

1. **Numara:** `projects/` ve `backlog/` içindeki en yüksek `PRJ-`, `DEV-`, `KB-` numarası + 1 (`project-lifecycle-rules.md`).
2. **Defter:** `projects/PRJ-<no>-<slug>/README.md`, `references/plan-format.md` şemasıyla.
3. **Hedef ve kapsam:** analiz dokümanındaki gereksinim numaralarıyla; kapsam dışı listesi açık.
4. **Stratejik hizalama:** sonuç etiketi ve koşulları; açık soruya bağlı task'lar `Conditional Go`.
5. **Bağımlılık sırası:** önce Domain ve testler, sonra Application, Infrastructure, adapterlar, Worker, Web (`architecture-rules.md`).
6. **Task listesi ve Durum Ledger:** her satır `T<nn>`, ön koşul, kabul ölçütü (komut/test), risk; son satır Git kapanışı.
7. **D Kanıt Planı:** her task için `D-Min` (zorunlu) ve varsa `D-Plus` önerisi.
8. **Dizin:** `projects/README.md` ilgili durum tablosuna satır; `backlog/TODO-DEVELOPMENT.md` görünümüne link.
9. **Onay:** kullanıcıya özet ve açık kararlar; onay gelince `T` işaretlenir, durum `ready`.

## Tekil task

1. Numara al; `backlog/tasks/ready/DEV-<no>-<slug>.md` (onaysa) ya da kullanıcıya taslak göster.
2. Üst veri (`project-lifecycle-rules.md`), `Hedef`, `Kapsam`, kabul ölçütü, bağlı gereksinim.
3. `TODO-DEVELOPMENT.md` ya da `TODO-KNOWLEDGE.md` görünümüne satır.

## Güncelleme

1. Defterde `Proje Hafızası` altına tarihli satır: ne değişti, neden, kimin kararı.
2. Kapsam büyüyorsa strateji uyumunu yeniden değerlendir ve kullanıcı onayı iste.
3. Kutular yalnız kanıtla değişir; geri alınan kanıt varsa kutu da geri alınır.
