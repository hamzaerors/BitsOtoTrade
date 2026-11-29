# Analysis Technical Flow

1. **Çerçeve:** Soru, karar verilecek konu, kısıtlar (kırmızı çizgiler, `architecture-rules.md` referans izinleri).
2. **Mevcut durum:** İlgili bilgi tabanı rotası ve kod. Etkilenen projeler ve dosyalar listesi.
3. **Seçenekler:** En az iki seçenek; her biri için artı, eksi, risk, geri alınabilirlik, etkilenen gereksinim (G-/R-/N-).
4. **Öneri:** Tek seçenek ve gerekçe; hangi testle doğrulanacağı.
5. **Etki:** Bilgi tabanı ve kural dosyası etkisi; plan gerekiyorsa `bitsoto-plan` önerisi.

## Rapor Biçimi

```text
Sonuç: <tek cümle karar önerisi>
Bulgular: <madde + kanıt>
Seçenekler: <tablo>
Öneri ve doğrulama: <...>
Açık sorular: <kullanıcı kararı gerekenler>
```

## Stop

Öneri ve açık sorular yazıldıysa dur; uygulamaya geçme.
