# Analiz dokümanı ve teknik ihtiyaçlar

## Proje Hafızası
- ID: `PRJ-0002` | Ana Task: `KB-0004` | Durum: `done` | Öncelik: `P1` | Workstream: `knowledge`
- Created / Updated: `2026-11-29 17:40` / `2026-11-29 17:40`. Owner: `product-owner`
- İlerleme: `Tasks: 13/13`
- 2026-11-29: Açık sorular karara bağlandı (K-006–K-013). Gözden geçirmede 20 öneri dokümana eklendi, kullanıcı kabulü bekliyor.
- 2026-11-29 (kullanıcı): Kodlamadan önce analiz dokümanı ayrıntılandırılacak, sonra teknik ihtiyaçlar belirlenecek.
- 2026-11-29 (kullanıcı): Kapsam değişti: 1. faz analiz/uyarı/grafik/Demo, 2. faz otomatik al-sat; 10 madde dokümana işlendi, eski 20 öneri geri çekildi, 8 yeni analiz önerisi eklendi.
- 2026-11-29 (kullanıcı): "Borsa uzmanı olarak önerilerini yap ve güncelle". 8 öneri geri çekildi, kesinleşmiş hâlleri dokümana doğrudan yazıldı (uzman önerisi olarak işaretli); kullanıcı onayı bekleniyor.
- 2026-11-29 (kullanıcı): Netleşmeyen 7 konu soru-cevapla karara bağlandı (K-018–K-022); aracı kurum kararı ertelendi.

## Hedef
BistBot Analiz Dokümanını kodlanabilir ayrıntıya getirmek ve teknik ihtiyaçları belirlemek; ardından ilk task planını yazmak.

## Kapsam
Analiz dokümanının "Ayrıntılandırılacak konular" bölümleri, teknik ihtiyaçlar, yol haritası 1. aşamanın task planı.

## Kapsam Dışı
Ürün kodu.

## Bağlı Gereksinimler
- G-01–G-19, R-01–R-15, N-01–N-12 (tümü; ayrıntılandırma)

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
| T03 | Uzman önerileri: uyarı üretim kuralı, BIST piyasa kuralları, R-10–R-14, G-19, kâr/zarar tanımı | T02 | Kullanıcı onayı (Q-013) | Orta | [x] | [x] | [x] | [x] |
| T04 | Netleşmeyen 7 konu karara bağlandı (para hareketi, toplam sınır, alım büyüklüğü, %5'te kısmi satış, tarayıcı bildirimi, Demo ve gerçek, aracı kurum ertelendi) | T03 | Kararlar dokümanda (K-018–K-022) | Düşük | [x] | [x] | [x] | [x] |
| T05 | Depo senkronu: açık sorular, kararlar, yol haritası | T04 | Pano yeni kapsamı gösteriyor | Düşük | [x] | [x] | [x] | [x] |
| T06 | Depo senkronu: amaç, strateji, yetenek haritası, trading kuralı, sözlük | T03 | Validator ve kb-audit temiz | Orta | [x] | [x] | [x] | [x] |
| T07 | BIST seans saatleri ve fiyat limitlerini resmi kaynaktan doğrulama | T03 | Dokümanda kaynak bağlantısıyla; öneriler Q-014 | Orta | [x] | [x] | [x] | [x] |
| T08 | 11 formasyonun kesin tanımı | T03 | Her formasyon için kural, parametre, güven puanı, çizim noktaları | Orta | [x] | [x] | [x] | [x] |
| T09 | Uyarı kuralının ince ayrıntıları: RSI uyumsuzluğu, hacimli kapanış, ısınma | T03 | Dokümanda tanım ve örnek | Düşük | [x] | [x] | [x] | [x] |
| T10 | Veri saklama süreleri (mumlar, uyarılar, işlemler, loglar) | T03 | Dokümanda tablo | Düşük | [x] | [x] | [x] | [x] |
| T11 | Mimari çizimin güncellenmesi (analiz motoru, uyarı, bildirim kanalları, Demo) | T03 | Çizim dokümanda | Düşük | [x] | [x] | [x] | [x] |
| T12 | Teknik analiz: bileşenler, veri modeli, kütüphaneler, veri kaynağı arayüzü, altyapı | T07-T11 | Dokümanda bölüm; kullanıcı onayı (Q-015) | Orta | [x] | [x] | [x] | [x] |
| T13 | 1. faz task planı (PRJ-0003) | T12 | Defter onaylı (T kutusu) | Düşük | [x] | [x] | [x] | [x] |
| T14 | (ertelendi) Aracı kurum adı ve API belgesi | - | Kullanıcı kararı | Yüksek | [ ] | [ ] | [ ] | [ ] |
| T15 | (ertelendi) Uygulamanın sürekli çalışacağı yer | - | Kurulum aşamasında | Düşük | [ ] | [ ] | [ ] | [ ] |
| T16 | (ertelendi) SMS sağlayıcısı | - | SMS kanalı devreye alınırken | Düşük | [ ] | [ ] | [ ] | [ ] |
| T17 | (ertelendi) Ürünleşme: yasal çerçeve ve veri lisansı | - | Ürün aşamasında | Düşük | [ ] | [ ] | [ ] | [ ] |
- 2026-11-29 (kullanıcı): Uzman önerileri onaylandı ("uzman önerilerini onaylıyorum"); Q-013 kapandı, K-023 onaylı.
- 2026-11-29: T06 depo senkronu yapıldı (strateji 01–05/08, trading kuralı, sözlük, bilgi boşlukları, mimari genel bakış yeni numaralarla). Proje tablosu değişikliği (`Patterns` → `Analysis`, bildirim adaptörü) yalnız öneri olarak yazıldı; T12'de onaya sunulacak. T05 ve T06'nın T kutusu kullanıcı onayını bekliyor.
- 2026-11-29: T07 BIST doğrulaması Pay Piyasası Prosedürü (rev. 54, 21/09/2026) ile yapıldı: seans saatleri doğru; fiyat limiti dokümanda yanlıştı (±%10 değil, pazara göre %20/%15/%10), düzeltildi; devre kesici ve pazar filtresi öneri olarak eklendi (Q-014). Kaynak: `knowledge/domain/bist-piyasa-kurallari.md`.
- 2026-11-29 (kullanıcı): "önerileri ve görevleri onaylıyorum": T05, T06, T07 onaylandı; Q-014 kapandı (K-024).
- 2026-11-29: T08 (11 formasyon: ortak kurallar, pivot, kural, tamamlanma, hedef, çizim noktaları, güven puanı), T09 (uyarı bileşenlerinin puan dağılımı, RSI uyumsuzluğu, hacimli kapanış, üst dilim, ısınma) ve T10 (veri saklama) dokümana yazıldı; kullanıcı onayı bekliyor.
- 2026-11-29 (kullanıcı): T08–T10 onaylandı ("onaylıyorum").
- 2026-11-29: T11 mimari çizim yeni kapsama göre yeniden çizildi; T12 teknik analiz bölümü yazıldı (çözüm yapısı, portlar, mum ve zaman, işleme akışı, veri modeli, kütüphaneler, altyapı, teknik riskler). Proje tablosu değişikliği ve CSV adaptörü Q-015 olarak onay bekliyor.
- 2026-11-29 (kullanıcı): "web ve mobil tarafta çalışabilecek altyapı" (K-025). Teknik analiz önce-API yapısına göre güncellendi (Api, Contracts, Ui, ileride Mobile; N-13; çizim). Ayrıntılar Q-015'te onay bekliyor.
- 2026-11-29 (kullanıcı): T11, T12 ve Q-015 onaylandı (K-026); mimari kural tablosu güncellendi.
- 2026-11-29: T13 1. faz task planı yazıldı (PRJ-0003, 21 task); kullanıcı onayı bekliyor.
- 2026-11-29 (kullanıcı): PRJ-0003 planı onaylandı ("onaylıyorum, T01 ile başla"). PRJ-0002 tamamlandı.
