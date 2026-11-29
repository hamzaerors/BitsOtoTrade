# Feature Micro Flow

Davranışı değiştirmeyen tek dosyalık düzeltme (yazım, isim, yorum, biçim).

1. Ön kontrolün 3, 4 ve 6. maddeleri.
2. Değişikliği yap.
3. `dotnet build` (kod dosyasıysa) ve ilgili testler.
4. `git diff --check`; commit: `<task-id ya da MICRO>: <özet>`.

Davranış değişiyorsa ya da ikinci dosya gerekiyorsa `small` moduna geç.
