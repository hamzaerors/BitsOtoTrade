---
source_paths:
  - ai-tools/rules/trading-domain-rules.md
owner: trading-domain-specialist
last_verified_commit: eadfe12
last_verified_at: 2026-11-29
staleness_policy: update-when-source-path-changes
---

# Sözlük

Terimler [BistBot Analiz Dokümanı](https://claude.ai/artifact/MABUA4WNUSUbJs8f1SCvTt) ve `rules/trading-domain-rules.md` ile aynı anlamda kullanılır.

| Terim | Anlam |
|---|---|
| BIST | Borsa İstanbul. Botun işlem yaptığı pazar; saatler İstanbul yerel saatidir. Varsayılan hisse evreni BIST 100 (K-010). |
| Seans | 10:00–18:00. 17:30'dan sonra yeni alım yok, 17:50'de tüm pozisyonlar kapanır (G-05). |
| Mum | Belirli süredeki açılış, en yüksek, en düşük, kapanış fiyatı ve hacim. Bu projede 5 dakika (G-04). |
| Mum paketi | Aynı zamana ait, izlenen tüm hisselerin mumları. Motor paket paket işler. |
| Formasyon | Mum dizisindeki tanınmış desen (G-01, K-009). Al yönlü: çekiç, yutan boğa, sabah yıldızı, ikili dip, direnç kırılımı, ters omuz-baş-omuz, boğa bayrağı, yükselen üçgen kırılımı. Sat yönlü (yalnız kapatmak için): yutan ayı, ikili tepe, akşam yıldızı. |
| Güven puanı | Dedektörün 0–1 arası formasyon kalitesi. Asgari eşiğin altı uygulanmaz (R-08). |
| Formasyon eşleşmesi | Tespit edilen formasyonun kaydı; grafikte çizilecek noktalar ve çizgilerle saklanır (G-02). |
| İşlem günü | Bir hesabın bir tarihteki durumu: gün başı bakiye, koruma çizgisi, hedef, zirve, kâr kilidi, bitiş nedeni. |
| Gün başı bakiye | Günün ilk mumunda nakit + pozisyonların değeri. Yeniden başlatmada sıfırlanmaz (R-10). |
| Günlük hedef | Gün başına göre kâr hedefi (varsayılan +%5, K-006). Ulaşılınca her şey satılır, gün biter (R-02). |
| Koruma çizgisi | Bakiyenin inemeyeceği alt sınır. Başta gün başının %0,5 altı (R-03); kâr kilidiyle yukarı çekilir, asla aşağı inmez. |
| Kâr kilidi | %1 kârdan sonra koruma çizgisinin en az başabaşa çekilmesi ve zirveden en fazla %1 geri verilmesi (R-05). |
| İşlemdeki sermaye | Açık pozisyonların toplamının gün başı bakiyeye oranı sınırı (varsayılan %70, R-01). |
| Stop (zarar durdur) | Giriş fiyatının %1 altı; tetiklenince satılır, o gün aynı hisseye girilmez (R-06). |
| Risk kapısı | Bir alım sinyalinin tüm risk kurallarından geçip geçmediğine karar veren ve ret gerekçesi döndüren bileşen. |
| İstemci emir kimliği | Emir gönderilmeden üretilip kaydedilen benzersiz kimlik; aynı emrin iki kez gerçekleşmesini önler (G-07). |
| Gerçekleşme | Bir emrin (kısmen ya da tamamen) dolması: adet, fiyat, komisyon, zaman (G-08). |
| Mutabakat | Açılışta kayıtlardaki pozisyonlar ile aracı kurumdakilerin karşılaştırılması. Fark varsa yeni alım kilitlenir (G-11). |
| Giriş kilidi | Mutabakat farkı ya da sonucu bilinmeyen emir yüzünden yeni alımın durdurulması; satış ve koruma çalışmaya devam eder. |
| Demo hesap | Sanal aracı kurumla, gerçek para olmadan çalışan hesap (G-09). |
| Canlı hesap | Gerçek aracı kurum ve gerçek parayla çalışan hesap (G-10). Varsayılan kapalı; kırmızı çizgi 1. |
| Sanal aracı kurum | Demo hesabın emirlerini son fiyattan, kayma ve komisyon ekleyerek gerçekleştiren yazılım. |
| Yapay veri | Gerçek piyasa olmayan, tohumdan üretilen fiyatlar. Strateji başarısını göstermez; her zaman "yapay" etiketiyle sunulur. |
| Hesap kapsamı | Veritabanı bağlantısının görebileceği hesap kimlikleri; RLS kuralları bu kapsama göre satır gösterir. |
| RLS | PostgreSQL Row-Level Security: satır düzeyinde hesap yalıtımı. |
| Kimlik kasası | Aracı kurum API kimliklerini şifreli saklayan bileşen; anahtarlar veritabanı dışında. |
| G-, R-, N- numaraları | Analiz dokümanındaki işlevsel gereksinim, risk kuralı ve işlevsel olmayan gereksinim numaraları. |
