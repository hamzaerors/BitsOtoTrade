# Review Flow

Kontrol sırası (en pahalı hata önce):

1. **Para ve emir güvenliği:** risk kapısı atlanıyor mu, koruma çizgisi aşağı iniyor mu, emir kayıttan önce mi gönderiliyor, aynı istemci emir kimliği tekrar kullanılabilir mi, canlı yol Demo bayrağı olmadan açılabiliyor mu.
2. **Veri yalıtımı ve sırlar:** yeni tabloda RLS, kapsamsız bağlantı, ham SQL birleştirme, log/hata mesajında sır.
3. **Doğruluk:** sınır değerleri (10:15, 17:30, 17:45; puan eşiği 59/60; kayıp sınırı %5 ve %15; sıfır adet; kısmi gerçekleşme), `decimal` yuvarlama, null, eşzamanlılık (paylaşılan `DbContext`), iptal belirteci.
4. **Yeniden başlatma:** durum kalıcı mı, geçmiş mumla işlem yapılabilir mi.
5. **Katman kuralları:** izinsiz proje referansı, Domain'de `DateTime.Now`.
6. **Testler:** yeni davranışın olumlu ve olumsuz testi var mı; test gerçekten başarısız olabilir mi; atlanan/silinen test.
7. **Bilgi tabanı:** etkilenen sayfa güncellendi mi.

Bulgu yazarken somut senaryo ver: "17:30:00 mumunda `YeniGirisYapilabilir` true döner, çünkü `<` yerine `<=`".
