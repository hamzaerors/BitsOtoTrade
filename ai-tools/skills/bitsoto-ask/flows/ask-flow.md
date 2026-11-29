# Ask Flow

## Soru

1. Soru hangi alana ait? `rules/INDEX.md` `Routing` → rol; `knowledge/INDEX.md` `Routing` → bilgi rotası.
2. `kb-slice.py --list-rows` ile rota listesini al, tek satırı seç, yalnız onun `Primary` dosyasını oku.
3. Bilgi tabanı yetmezse kodda dar arama yap (sınıf ya da metot adı); bulduğun satırı yanıtta göster.
4. Bilgi tabanı ile kod çelişiyorsa kodu esas al ve çelişkiyi yanıtta "KB eskimiş olabilir: <dosya>" diye belirt.
5. Doğrulanamayan şeyi kesin söyleme: "doğrulanmadı" de.

## Durum

1. `projects/README.md` `In Progress` ve `Ready` tablolarını oku.
2. Aktif projenin defterinde `Durum Ledger` tablosunda A/T/K/D kutularını say.
3. `git branch --show-current` ve `git log --oneline -5` ile yerel durumu ekle.
4. Yanıt biçimi:
   - Aktif proje ve ilerleme (`Tasks: x/y`)
   - Şu an açık dal ve son commit
   - Sıradaki adım ve kimin kararını beklediği
   - Analiz dokümanında yanıt bekleyen açık soru sayısı

## Stop

Yanıt kanıtıyla verildiyse dur. Değişiklik önerisi ancak kullanıcı isterse ve ilgili skill'e devrederek.
