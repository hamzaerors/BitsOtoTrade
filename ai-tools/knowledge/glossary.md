---
source_paths:
  - ai-tools/rules/trading-domain-rules.md
owner: trading-domain-specialist
last_verified_commit: 7b35f07
last_verified_at: 2026-12-07
staleness_policy: update-when-source-path-changes
---

# Sözlük

Terimler [BistBot Analiz Dokümanı](https://claude.ai/artifact/MABUA4WNUSUbJs8f1SCvTt) ve `rules/trading-domain-rules.md` ile aynı anlamda kullanılır.

| Terim | Anlam |
|---|---|
| BIST | Borsa İstanbul. Saatler İstanbul yerel saatidir. |
| Seans | Açılış 09:40–10:00, sürekli işlem 10:00–18:00, kapanış 18:00–18:10 (yarım gün: sürekli işlem 12:30'a kadar). İlk 15 dk otomatik alım yok, son alım 17:30, kapatma 17:45 (G-16). |
| Fiyat marjı | Baz fiyattan günlük en çok değişim: fiilen tüm pazarlarda ±%10 (prosedür Tablo-4: Yıldız ±%20, Ana ±%15). |
| Devre kesici | Pay ya da endeks belirli oranda oynayınca sıranın geçici olarak tek fiyat emir toplamaya alınması ya da durdurulması. |
| İzleme listesi | Kullanıcının analiz edilmesini seçtiği hisseler; en fazla 50 (G-01). |
| Zaman dilimi | 5 dakika (giriş zamanı), 1 saat (ara yön), 1 gün (ana trend) (G-02). |
| Mum | Bir zaman dilimindeki açılış, en yüksek, en düşük, kapanış ve hacim. |
| Mum paketi | Aynı zamana ait, izlenen tüm hisselerin mumları. Motor paket paket işler (N-10). |
| Düzeltilmiş fiyat | Sermaye artırımı ve temettü etkisi geriye dönük düzeltilmiş fiyat; göstergeler bununla hesaplanır. |
| EMA | Üssel hareketli ortalama; 50/100/200, günlük ve her dilimde periyot bazlı (G-03). |
| RSI | Göreli güç endeksi; varsayılan 14, 70 aşırı alım, 30 aşırı satım. |
| MACD | 12 ve 26 EMA farkı, 9'luk sinyal çizgisi ve histogram. |
| ATR | Ortalama gerçek aralık; stop mesafesi bununla hesaplanır (R-10). |
| Isınma | Bir göstergenin anlamlı olması için gereken mum sayısına ulaşılmadan önceki dönem; bu sürede bileşen puan vermez. |
| Formasyon | Mum dizisindeki tanınmış desen (G-04). Al: çekiç, yutan boğa, sabah yıldızı, ikili dip, direnç kırılımı, ters omuz-baş-omuz, boğa bayrağı, yükselen üçgen kırılımı. Sat: yutan ayı, ikili tepe, akşam yıldızı. |
| Pivot (dönüm noktası) | Sağındaki ve solundaki k mumdan yüksek (tepe) ya da düşük (dip) mum; k = 3 (5 dk, 1 saat), 5 (1 gün). Sağdaki k mum kapanınca kesinleşir. |
| Pazar filtresi | Otomatik alım yalnız Yıldız ve Ana Pazar paylarında; Alt Pazar, YİP, PÖİP'te yalnız uyarı (K-024). |
| Güven puanı | Formasyon dedektörünün 0–1 arası kalite değeri: geometri %50, hacim %25, bağlam %25; tetik için en az 0,50. |
| Uyarı | Puanı eşiği (varsayılan 60) geçen al/sat sinyali; 60–74 orta, 75+ güçlü (G-06). |
| Tetik | Uyarının zorunlu bileşeni: formasyon, MACD kesişimi ya da EMA 50'ye hacimli kapanış. |
| Uyarı geçerliliği | 5 dk: 3 mum, 1 saat: 2 mum, 1 gün: 1 işlem günü. |
| Bekleme süresi | Aynı hisse, dilim ve yönde yeni uyarı için beklenen süre (30 dk / 3 saat / 1 gün). |
| Uyarı başarısı | Uyarıdan sonra fiyatın önce ilk hedefe (riskin 2 katı) mı stopa mı ulaştığı (G-19). |
| Bildirim kanalı | Ekran (her zaman), tarayıcı bildirimi, e-posta, SMS (G-07). |
| Yatırım tutarı | Kullanıcının bot için ayırdığı para; tüm risk kurallarının temeli (R-01). |
| Alım oranı | Hisse bazında, yatırım tutarının yüzdesi olarak alım büyüklüğü (R-02). |
| Gün başı tutarı | Sürekli işlem açılışındaki yatırım tutarı değeri; günlük sınırın temeli. Yeniden başlatmada sıfırlanmaz (R-09). |
| Zirve | Yatırım tutarının ulaştığı en yüksek değer; toplam sınırın temeli. Para hareketinde düzeltilir (R-15). |
| Günlük kayıp sınırı | Gün başı tutarın %5'i; ulaşılınca her şey satılır, gün biter (R-03). |
| Toplam kayıp sınırı | Zirvenin %15'i; ulaşılınca satılır, bot durur (R-04). |
| Kâr koruma çizgisi | Gün içi kâr %3'e ulaşınca %3'e çekilen, sonra zirvenin 1 puan altını izleyen, asla inmeyen çizgi (R-05). |
| Kısmi kâr alma | Günlük kâr %5'e ulaşınca açık pozisyonların yarısının satılması (R-06). |
| Stop (zarar durdur) | Giriş − 1,5 × ATR; en az %1, en fazla %3. Kâr riskin 1 katına ulaşınca başaşa çekilir (R-10). |
| İşlem başı risk | Bir pozisyon stop olursa kaybedilecek tutar; yatırım tutarının %1'i (R-11). |
| Risk kapısı | Bir alımın tüm risk kurallarından geçip geçmediğine karar veren ve ret gerekçesi döndüren bileşen. |
| Tedbirli hisse | Brüt takas, tek fiyat, kredili işlem yasağı gibi tedbir uygulanan hisse; otomatik alım yok. |
| Likidite filtresi | 20 günlük ortalama işlem tutarı 25 milyon ₺ altındaki hissede otomatik alım yok. |
| Fiyat adımı | BIST'te fiyat aralığına göre geçerli en küçük fiyat değişimi; emir fiyatı buna yuvarlanır. |
| Demo | Gerçek veriyle, sanal parayla otomatik işlem denemesi; son kullanıcıya en fazla 7 gün (G-09, G-10). |
| Sanal aracı kurum | Demo emirlerini sonraki mumun açılışından gerçekleştiren yazılım: alışta 1 fiyat adımı kayma, komisyon + BSMV + borsa payı (R-08). |
| Gece taşıma | Kullanıcının seçtiği, pozisyonun gün sonunda satılmayıp ertesi güne kaldığı strateji seçeneği (en çok 10 işlem günü; K-037). |
| BIST 100 filtresi | Endeks bugün önceki kapanışının altındaysa yeni alım yapılmaması (geliştirilmiş strateji, varsayılan açık; K-037). |
| Günü kârla kapatma karnesi | Kârlı gün oranı, başabaş için gereken oran, ortalama ve uç günler ve günlük getirinin t değeri (T33). |
| Zarar freni | Gün içinde üst üste N işlem zararla kapanınca o gün yeni alım yapılmaması (seçimli modül, T33). |
| Gerçek hesap | 2. fazda aracı kurum ve gerçek parayla çalışan hesap. Varsayılan kapalı; kırmızı çizgi 1. |
| İstemci emir kimliği | Emir gönderilmeden üretilip kaydedilen benzersiz kimlik; aynı emrin iki kez gerçekleşmesini önler (G-14). |
| Mutabakat | Açılışta kayıtlardaki pozisyonlarla aracı kurumdakilerin karşılaştırılması; farkta yeni alım kilitlenir (G-15). |
| Yapay veri | Tohumdan üretilen fiyatlar; yalnız yazılım testinde kullanılır, başarı göstermez (K-016). |
| RLS | PostgreSQL Row-Level Security: satır düzeyinde kullanıcı/hesap yalıtımı (N-06). |
| G-, R-, N- numaraları | Analiz dokümanındaki işlevsel gereksinim, risk kuralı ve işlevsel olmayan gereksinim numaraları. |
