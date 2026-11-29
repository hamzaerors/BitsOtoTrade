# Analiz dokümanı ve teknik ihtiyaçlar

## Proje Hafızası
- ID: `PRJ-0002` | Ana Task: `KB-0004` | Durum: `in-progress` | Öncelik: `P1` | Workstream: `knowledge`
- Created / Updated: `2026-11-29 17:40` / `2026-11-29 17:40`. Owner: `product-owner`
- İlerleme: `Tasks: 1/11`
- 2026-11-29: Açık sorular karara bağlandı (K-006–K-013). Gözden geçirmede 20 öneri dokümana eklendi, kullanıcı kabulü bekliyor.
- 2026-11-29 (kullanıcı): Kodlamadan önce analiz dokümanı ayrıntılandırılacak, sonra teknik ihtiyaçlar belirlenecek.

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
| T02 | Gözden geçirme: 20 öneri | T01 | Kullanıcı önerileri kabul/ret etti | Düşük | [x] | [ ] | [x] | [ ] |
| T03 | Risk formülleri (R-04, R-05) ve örnek günler | T02 | Dokümanda bölüm; kullanıcı onayı | Orta | [ ] | [ ] | [ ] | [ ] |
| T04 | 11 formasyonun kesin tanımı | T02 | Her formasyon için kural, parametre, güven puanı, çizim noktaları | Orta | [ ] | [ ] | [ ] | [ ] |
| T05 | Gün akışı ve seans ayrıntıları | T02 | Akış çizimi; seans saatleri resmi kaynaktan doğrulandı | Orta | [ ] | [ ] | [ ] | [ ] |
| T06 | Emir yaşam döngüsü | T02 | Durumlar ve geçişler | Düşük | [ ] | [ ] | [ ] | [ ] |
| T07 | Hata ve kesinti senaryoları | T02 | Her senaryoda bot davranışı | Orta | [ ] | [ ] | [ ] | [ ] |
| T08 | Ekranlar ve e-posta içeriği | T02 | Ekran listesi, işlemler, onay pencereleri | Düşük | [ ] | [ ] | [ ] | [ ] |
| T09 | Teknik ihtiyaçlar | T03-T08 | Kütüphaneler, şema, altyapı, kurulum listesi onaylı | Orta | [ ] | [ ] | [ ] | [ ] |
| T10 | Yol haritası 1. aşama task planı (PRJ-0003) | T09 | Defter onaylı (T kutusu) | Düşük | [ ] | [ ] | [ ] | [ ] |
| T11 | Q-001: aracı kurum adı ve API belgesi | - | Kriter tablosu belgeyle dolduruldu | Yüksek | [ ] | [ ] | [ ] | [ ] |
| T12 | (ertelendi) Q-006: botun çalışma yeri | - | Worker aşamasında karar | Düşük | [ ] | [ ] | [ ] | [ ] |
| T13 | (ertelendi) Q-011: ürünleşme için yasal analiz | - | Ürün aşamasında | Düşük | [ ] | [ ] | [ ] | [ ] |
