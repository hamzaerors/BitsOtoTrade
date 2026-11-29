# Analysis Debug Flow

1. **Belirti:** Beklenen ve gerçekleşen davranış; ilk görüldüğü zaman; tekrar edilebilir mi.
2. **Kanıt topla:** Test çıktısı, log, `risk_olaylari` kaydı (salt okuma sorgusu, hesap kapsamıyla), ilgili commit (`git log -- <dosya>`).
3. **Daralt:** Hata hangi katmanda (Domain, Analysis, Application, adapter, Infrastructure, Api, Worker, Web)? Tek bir testle yeniden üret; mümkünse sanal saat ve kararlı tohumla.
4. **Kök neden:** Satır düzeyinde göster. Belirtiyi değil nedeni yaz.
5. **Düzeltme önerisi:** Değişecek dosyalar, eklenecek regresyon testi, etkilenen kural. Uygulamayı `bitsoto-feature`a bırak.

## Trading

Bir işlemin ya da günün neden öyle sonuçlandığını açıklarken:

1. Günün olay sırasını çıkar: `GunBasladi` → sinyaller → ret gerekçeleri → emirler → stop/hedef/koruma → gün sonu.
2. Her alımı tetikleyen formasyonu, güven puanını ve risk kapısı kararını eşleştir.
3. Koruma çizgisinden sarkma varsa miktarını ve hangi mumda olduğunu ölç.
4. Yapay veriyle yapılan analizde sonucun strateji başarısını göstermediğini belirt (kırmızı çizgi 7).

## Stop

Kök neden kanıtla gösterildiyse dur.
