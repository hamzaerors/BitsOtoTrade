---
source_paths:
  - ai-tools/rules/trading-domain-rules.md
owner: trading-domain-specialist
last_verified_commit: 2d75482
last_verified_at: 2026-12-23
staleness_policy: reverify-on-authority-or-source-change
---

# BIST Pay Piyasası Kuralları (doğrulanmış)

Kaynak: Borsa İstanbul **Pay Piyasası Prosedürü**, kod 02.PRO.01, revizyon 54, revizyon tarihi 21/09/2026
(<https://www.borsaistanbul.com/files/pay-piyasasi-proseduru.pdf>). Okunma tarihi: 2026-11-29.
**Fiilen uygulanan değerler** (2026-12-23 doğrulandı, PRJ-0004 T30): Tablo-4'teki geniş fiyat marjı ve devre kesici oranları Borsa'nın
"ikinci bir duyuruya kadar" kararıyla uygulanmıyor. Kaynaklar: <https://borsaistanbul.com/tr/sayfa/506/pazarlar> (marj %10, devre kesici
%5, emir toplama 15 dk) ve 30/11/2026 duyurusu
(<https://borsaistanbul.com/duyuru/15647/pay-piyasasinda-pay-bazinda-yukari-yonlu-devre-kesicinin-uygulanmaya-baslamasi-hk>). Kod fiilen uygulananı kullanır.
Borsa bu değerleri duyuruyla değiştirebilir; kod bunları sabit değil ayar olarak tutar ve her yıl ya da prosedür revizyonunda yeniden doğrulanır.

## Seans saatleri (Ek-9)

| Bölüm | Tam gün | Yarım gün |
|---|---|---|
| Açılış: emir toplama | 09:40–09:55 | 09:40–09:55 |
| Açılış fiyatının belirlenmesi | 09:55 (+) | 09:55 (+) |
| Sürekli işlem | **10:00–18:00** | **10:00–12:30** |
| Kapanış: marj yayını / emir toplama / fiyat belirleme | 18:00–18:01 / 18:01–18:05 / 18:05 (+) | 12:30–12:31 / 12:31–12:35 / 12:35 (+) |
| Kapanış fiyatından işlemler | 18:08–18:10 | 12:38–12:40 |

Tüm gün tek seanstır; tam günde gün ortası arası yoktur. Yarım günde seans kapanış bölümüyle biter.
"(+)": işlemlerin tamamlanmasına bağlı olarak değişebilen saat.

## Pazarlara göre işlem esasları (Tablo-4)

| | Yıldız | Ana | Alt | YİP | PÖİP |
|---|---|---|---|---|---|
| İşlem yöntemi | Sürekli | Sürekli | Sürekli | 5 kez tek fiyat | 5 kez tek fiyat |
| Açığa satış ve kredili işlem | Var | Var | Yok | Yok | Yok |
| Brüt takas | Yok | Yok | Var | Var | Var |
| Günlük fiyat marjı, Tablo-4 | ±%20 | ±%15 | ±%10 | ±%10 | ±%10 |
| **Günlük fiyat marjı, fiilen (kodda)** | **±%10** | **±%10** | **±%10** | ±%10 | ±%10 |
| Devre kesici tetikleme oranı, Tablo-4 | %10 | %7,5 | %5 | — | — |
| **Devre kesici tetikleme oranı, fiilen (kodda)** | **%5** | **%5** | **%5** | — | — |

Fiyat limiti hesabında yuvarlama içeri doğrudur: üst limit aşağı adıma, alt limit yukarı adıma yuvarlanır (5.1.11).
Kapanış seansında, sürekli işlemdeki son fiyatın ±%3'ü uygulanır.

## Fiyat adımı (Tablo-7, paylar)

| Fiyat seviyesi (TL) | Adım (TL) |
|---|---|
| 0,01 – 19,99 | 0,01 |
| 20,00 – 49,99 | 0,02 |
| 50,00 – 99,99 | 0,05 |
| 100,00 – 249,99 | 0,10 |
| 250,00 – 499,99 | 0,25 |
| 500,00 – 999,99 | 0,50 |
| 1000,00 – 2499,99 | 1,00 |
| 2500,00 ve üzeri | 2,50 |

Adım baz fiyata değil emrin fiyat seviyesine göre belirlenir (5.1.9).

## Devre kesiciler (5.3.4)

- **Pay bazında:** Yalnız sürekli işlem bölümünde çalışır. Referans fiyat (son tek fiyat ya da baz fiyat) ± pazarın tetikleme oranı aşılırsa sıra
  tek fiyat emir toplamaya alınır, ardından 2 dakika eşleştirme yapılır ve sürekli işlem sürer. Emir toplama süresi metinde 10 dakika,
  Tablo-4'te Yıldız 5 / Ana 15 / Alt 15 dakika yazıyor: belge kendi içinde tutarsız, bu yüzden kod süreyi sabitlememeli, sıranın durumunu veri akışından okumalı.
  Fiilen uygulanan: %5, aşağı yön; 1 Aralık 2026'dan beri yukarı yön de; emir toplama 15 dakika. Sıra durumu vermeyen kaynakta (Yahoo, CSV)
  `Domain/Piyasa/DevreKesiciTahmini.cs` durmayı günün mumlarından tahmin eder (yaklaşık: referans günün ilk fiyatı ve durma sonrası ilk fiyat).
  17:45–18:00 arasında çalışırsa emir toplama kapanış seansına kadar uzar; o payda kapanışa kadar sürekli işlem olmaz.
- **Endekse bağlı (EBDKS):** BIST 100 önceki kapanışa göre %6 ya da daha fazla düşerse paylarda işlemler 10 dakika durur, sonra 5 dakika
  tek fiyat emir toplama ve 5 dakika içinde eşleştirme. 17:30–18:00 arasında devreye girerse işlemler kapanış seansına kadar durur. Gün içinde ikinci kez çalışmaz.

## Brüt takas (6.1.1)

Netleştirme kaldırılır: alım için takas tarihinde nakit, satım için takas tarihinde hesapta pay bulunması gerekir. Gün içinde aynı payı alıp satmak
netleşmez. Aracı kurumun bu paylarda gün içi satışa izin verip vermediği kurum belgesinden doğrulanacak (Q-001).

## Uygulamaya etkisi

| Konu | Uygulamaya etkisi | Durum |
|---|---|---|
| Gün sonu | Son alım 17:30, kapatma 17:45 korunur; 17:45'ten sonra devre kesici ya da EBDKS pozisyonu kapanışa kilitleyebilir. Kullanıcı gece taşımayı seçtiyse 17:45'te yalnız bekleyen alımlar iptal edilir, pozisyonlar ertesi güne kalır (en çok 10 işlem günü). | Onaylı kural; gece taşıma K-037 |
| Yarım gün | Sürekli işlem 12:30'da biter: son alım 12:00, kapatma 12:15. | Onaylı kuraldan (kapanıştan 30/15 dk önce) |
| Fiyat limiti | Tavana yakınlık pazarın marjıyla hesaplanır (fiilen hepsinde %10); "tavana %1'den yakınsa alım yok" kuralı aynı kalır. | T30: Tablo-4 değerleri yerine fiilen uygulanan |
| Tavan/taban kilidi | Mum boyunca fiyat tabandaysa satış, tavandaysa alım dolmaz; emir kilit açılana kadar bekler. | T33: `SanalAraciKurum`; stop fiyatının altında kalınabilir |
| Devre kesici | Sıra tek fiyat ya da durdurma durumundaysa yeni alım yok; stop emri dolmayabilir, bu süre kayıp sınırı izlemesinde "satılamayan pozisyon" sayılır. EBDKS'de tüm hesaplarda yeni alım durur. | Onaylı (K-024) |
| Pazar filtresi | Otomatik işlem yalnız Yıldız ve Ana Pazar paylarında; Alt Pazar (brüt takas), YİP ve PÖİP (tek fiyat) paylarında uyarı gösterilir, otomatik alım yapılmaz. | Onaylı (K-024) |
| Fiyat adımı | Fiyatlar Tablo-7'ye yuvarlanır: alım limit fiyatı %0,2 sınırını aşmamak için aşağı adıma, agresif satış fiyatı dolma olasılığını artırmak için aşağı adıma. | Onaylı kuralın ayrıntısı |
