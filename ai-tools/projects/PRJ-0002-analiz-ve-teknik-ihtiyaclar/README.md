# Analiz dokümanı ve teknik ihtiyaçlar

## Proje Hafızası
- ID: `PRJ-0002` | Ana Task: `KB-0004` | Durum: `in-progress` | Öncelik: `P1` | Workstream: `knowledge`
- Created / Updated: `2026-11-29 17:40` / `2026-11-29 17:40`. Owner: `product-owner`
- İlerleme: `Tasks: 2/11`
- 2026-11-29: Açık sorular karara bağlandı (K-006–K-013). Gözden geçirmede 20 öneri dokümana eklendi, kullanıcı kabulü bekliyor.
- 2026-11-29 (kullanıcı): Kodlamadan önce analiz dokümanı ayrıntılandırılacak, sonra teknik ihtiyaçlar belirlenecek.
- 2026-11-29 (kullanıcı): Kapsam değişti: 1. faz analiz/uyarı/grafik/Demo, 2. faz otomatik al-sat; 10 madde dokümana işlendi, eski 20 öneri geri çekildi, 8 yeni analiz önerisi eklendi.
- 2026-11-29 (kullanıcı): "Borsa uzmanı olarak önerilerini yap ve güncelle". 8 öneri geri çekildi, kesinleşmiş hâlleri dokümana doğrudan yazıldı (uzman önerisi olarak işaretli); kullanıcı onayı bekleniyor.

## Hedef
BistBot Analiz Dokümanını kodlanabilir ayrıntıya getirmek ve teknik ihtiyaçları belirlemek; ardından ilk task planını yazmak.

## Kapsam
Analiz dokümanının "Ayrıntılandırılacak konular" bölümleri, teknik ihtiyaçlar, yol haritası 1. aşamanın task planı.

## Kapsam Dışı
Ürün kodu.

## Bağlı Gereksinimler
- G-01–G-17, R-01–R-10, N-01–N-11 (tümü; ayrıntılandırma)

## Stratejik Hizalama
- Sonuç: `Go`

## Uygulama Task Listesi
- [x] T01 Açık soruların karara bağlanması
- [ ] T02 Gözden geçirme önerilerinin kabulü (20 öneri)
- [ ] T03–T08 Ayrıntılandırma bölümleri
- [ ] T09 Teknik ihtiyaçlar
- [ ] T10 Yol haritası 1. aşama task planı
- [ ] T11 Q-001 kurum adı ve API belgesi

## Durum Ledger
| # | Alt madde | Ön koşul | Kabul kriteri / doğrulama | Risk | A | T | K | D |
|---|---|---|---|---|---|---|---|---|
| T01 | Açık sorular Q-002–Q-010 karara bağlandı | - | K-006–K-013 dokümanda ve depoda | Düşük | [x] | [x] | [x] | [x] |
| T02 | Kapsam değişikliği: 10 madde dokümana işlendi (iki faz, göstergeler, kayıp sınırları, Demo) | T01 | Doküman yeni kapsamla yazıldı; eski 20 öneri geri çekildi | Orta | [x] | [x] | [x] | [x] |
| T03 | Uzman önerileriyle kesinleştirme: uyarı üretim kuralı, piyasa kuralları (BIST), R-10–R-14, G-19, kâr/zarar tanımı | T02 | Kullanıcı dokümanı okuyup onayladı | Orta | [x] | [ ] | [x] | [ ] |
| T04 | Depo senkronu: strateji, kurallar, sözlük yeni kapsama göre (KB-0004) | T03 | Validator ve kb-audit temiz; kullanıcıda ağaç eşleşti | Orta | [x] | [ ] | [ ] | [ ] |
| T05 | Teknik analiz: bileşenler, veri modeli, kütüphaneler, veri kaynağı, altyapı | T03 | Dokümanda bölüm; kullanıcı onayı | Orta | [ ] | [ ] | [ ] | [ ] |
| T06 | Ayrıntılandırma: 11 formasyonun kesin tanımı | T03 | Her formasyon için kural, parametre, çizim noktaları | Orta | [ ] | [ ] | [ ] | [ ] |
| T07 | Ayrıntılandırma: gün akışı, seans ve emir yaşam döngüsü | T03 | Akış çizimi; seans saatleri resmi kaynaktan doğrulandı | Orta | [ ] | [ ] | [ ] | [ ] |
| T08 | Ayrıntılandırma: hata ve kesinti senaryoları | T03 | Her senaryoda davranış | Orta | [ ] | [ ] | [ ] | [ ] |
| T09 | Ayrıntılandırma: ekranlar, bildirim içerikleri, Demo akışı | T03 | Ekran listesi, işlemler, onay pencereleri | Düşük | [ ] | [ ] | [ ] | [ ] |
| T10 | 1. faz task planı (PRJ-0003) | T05-T09 | Defter onaylı (T kutusu) | Düşük | [ ] | [ ] | [ ] | [ ] |
| T11 | Aracı kurum adı ve API belgesi (1. fazı da engelliyor) | - | Kriter tablosu belgeyle dolduruldu | Yüksek | [ ] | [ ] | [ ] | [ ] |
| T12 | (ertelendi) Uygulamanın sürekli çalışacağı yer | - | Kurulum aşamasında karar | Düşük | [ ] | [ ] | [ ] | [ ] |
| T13 | (ertelendi) SMS sağlayıcısı | - | SMS kanalı devreye alınırken | Düşük | [ ] | [ ] | [ ] | [ ] |
| T14 | (ertelendi) Ürünleşme: yasal çerçeve ve veri lisansı | - | Ürün aşamasında | Düşük | [ ] | [ ] | [ ] | [ ] |
