# T27: Kâr Marjı Analizi ve Strateji Revizyonu

- Tarih: 2026-12-07. İsteyen: kullanıcı ("analiz ufku seçenekleri olsun; kâr marjını artırma analizi yap, öneriyi uygula; ana hedef günü kârla kapatmak").
- Veri: Yahoo Finance, gecikmeli. 5 dakikalık veri 12.10–07.12.2026 arası; ilk 33 işlem günü göstergelerin ısınmasına gittiği için motor testi **26.11–07.12 (8 işlem günü)** kapsar.
- Maliyet: komisyon %0,05 ve kayma %0,1 her yönde (R-08). Bir gidiş-dönüş yaklaşık **%0,3** tutar.
- Hesap: 100.000 ₺, pay başına alım oranı %25 (aynı anda en çok 4 pozisyon, R-12).
- Hisse grupları:
  - **Ayar grubu (16 hisse):** GARAN, THYAO, ASELS, ENERY, SKBNK, EDATA, AKBNK, BIMAS, KCHOL, EREGL, TUPRS, SISE, YKBNK, SAHOL, PGSUS, FROTO.
  - **Doğrulama grubu (16 hisse):** TCELL, TOASO, ARCLK, PETKM, KOZAL, HEKTS, SASA, ISCTR, VAKBN, HALKB, TAVHL, MGROS, ULKER, DOHOL, ENKAI, OYAKC.
- Komut: `geri-test --csv <grup> --strateji klasik|varsayilan [--ters …] [--hedef …] [--iz …] [--gunhedef …] [--vwap …] [--ufuk …]`.

## 1. Taban: neden zarar ediyor

Klasik strateji, ayar grubunda 8 günde **%−6,24** (69 işlem, 15 kazanan), doğrulama grubunda **%−5,12** sonuç verdi.

| Çıkış nedeni (ayar grubu, klasik) | İşlem | Toplam net | Kazanan |
|---|---|---|---|
| Ters (SAT) uyarısı | 51 | −1.432 ₺ (oran 1/16 ile) | 9 |
| Stop (R-10) | 3 | −254 ₺ | 0 |
| Gün sonu | 15 | +109 ₺ | 6 |

- **Asıl kayıp kaynağı:** 5 dakikalık ters SAT uyarısı pozisyonu çok erken kapatıyor.
  - İşlemlerin %74'ü bu yolla bitti ve bunların %82'si zararlı.
  - Her erken çıkış %0,3 maliyeti yeniden ödetiyor.
  - Yalnız bu çıkışı kapatmak zararı ayar grubunda %−6,24'ten **%−1,01'e** indirdi.
- **Dönem elverişsiz:** Python taramasında rastgele "10:30'da al, 17:45'te sat" kuralının brüt ortalaması %+0,006 (ayar) ve %−0,086 (doğrulama), yani maliyetten önce sıfıra yakın.
  - 12.10–07.12 arasında 32 hisse ortalaması birçok gün %2–4 düştü.
  - Açılış kırılımı (ORB), VWAP geri alımı, RSI dönüşü ve günlük trend filtresi gibi yaygın gün içi kuralların **hiçbiri** iki grupta da %0,3 maliyeti aşamadı.
  - Bu dönemde yalnız alım yönlü gün içi işlemin kendi başına bir avantajı yok. Kâr marjını artırmanın yolu **daha az ve daha seçici işlem**, **kârı koşturmak** ve **iyi günü korumak**.

## 2. Denenen değişiklikler

Her satır klasikten başlar. Getiri 8 günlük toplamdır; oran pay başına %25.

| Varyant | Ayar grubu | Doğrulama grubu | Toplam |
|---|---|---|---|
| Klasik | %−6,24 (69 işlem) | %−5,12 (35) | %−11,36 |
| Ters sinyalle çıkış kapalı | %−1,01 (36) | %−4,70 (24) | %−5,71 |
| + 2R'de yarım satış | %−0,48 | %−4,31 | %−4,79 |
| + günlük hedef %0,5 | %−0,30 | %−3,75 | %−4,05 |
| + VWAP üstü alım | %−1,69 | %−1,50 | %−3,19 |
| + 3 ATR iz süren stop (**seçilen**) | **%−1,32 (33)** | **%−0,98 (14)** | **%−2,30** |
| Seçilen + haftalık ufuk | %−1,11 (14) | %0 (0 işlem) | %−1,11 |
| Seçilen + aylık ufuk | %−0,67 (15) | %0 (0 işlem) | %−0,67 |
| Yalnız güçlü SAT ya da VWAP altında çıkış | %−4,18 | %−1,41 | %−5,59 |
| En az alım puanı 75 | %−3,91 | %−2,52 | %−6,43 |
| 2 ATR iz süren stop (hedefsiz) | %−6,87 | — | — |

Seçilen ayarla gün bazında sonuç (8 gün):

| | Kârlı gün | Zararlı gün | En kötü gün |
|---|---|---|---|
| Ayar grubu, klasik | 1 | 7 | −1.578 ₺ |
| Ayar grubu, seçilen | 2 | 6 | −1.534 ₺ |
| Ayar grubu, seçilen + haftalık | 3 | 5 | −499 ₺ |
| Doğrulama grubu, klasik | 1 | 7 | −1.323 ₺ |
| Doğrulama grubu, seçilen | 3 | 5 | −958 ₺ |

## 3. Uygulanan öneri (geliştirilmiş strateji, varsayılan)

1. **Ters SAT uyarısı tek başına çıkış yaptırmaz.** Çıkışı stop (R-10), iz süren stop, hedef, günlük hedef koruması ve gün sonu yapar.
2. **2R'de yarım satış:** Kâr ilk riskin 2 katına çıkınca pozisyonun yarısı satılır; bu bir kez yapılır.
3. **3 ATR iz süren stop:** 1R kârdan sonra stop, girişten bu yana görülen en yüksek kapanışın 3 ATR (5 dk) altına çekilir. Stop yalnız yukarı hareket eder.
4. **VWAP filtresi:** Alım yalnız kapanış günün hacim ağırlıklı ortalama fiyatının üstündeyse yapılır. Gün içi alıcılar kontrolde olmalı.
5. **Günlük hedef %0,5:** Gün içi kâr %0,5'e ulaşınca yeni alım yapılmaz. Kâr %0,25'e geri düşerse her şey satılır ve gün kârla kapanır. R-05 (%3 koruma) ayrıca çalışmaya devam eder.
6. **Analiz ufku seçeneği:**
   - **Gün içi:** 5 dk sinyal; 1 saat ve günlük trend SAT yönünde değilse alım yapılır.
   - **Haftalık:** Gün içine ek olarak haftalık trend yukarı olmalı. Kapanmış haftalık mumlarda fiyat > EMA 10, EMA 10 > EMA 30 ve EMA 10 yükseliyor olmalı.
   - **Aylık:** Gün içine ek olarak aylık trend yukarı olmalı (EMA 6/12).
   - Pozisyon her ufukta gün içinde kapanır (gece pozisyon yok). Ufuk yalnız hangi trende karşı alım yapılmayacağını belirler.

Klasik strateji karşılaştırma için seçilebilir olarak kaldı. Demo oturumu ve ekrandan geri test, başlatılırken ufku ve stratejiyi seçer.

**Risk kuralları (R-01–R-15, K-032) değişmedi.** Buradaki her seçenek ya alıma ek bir koşul getirir ya da çıkışı/stopu yalnız sıkılaştırır. Testle doğrulandı: günlük sınır, saatlik trend reddi ve stop, strateji seçeneklerinden bağımsız olarak çalışmaya devam ediyor.

## 4. Sınırlar (dürüst okuma)

- **Kâr kanıtlanmadı.** Seçilen ayar iki grupta da hâlâ hafif zararda; zararı %80 azalttı ama sıfırın üstüne çıkaramadı. Başarı kapısı (K-031) "Kaldı".
- **Örneklem küçük:** 8 işlem günü, 47 işlem. Doğrulama grubu da seçimde göz önündeydi. Bu nedenle sonuç temiz bir örneklem dışı sınama değil, iki grup üzerinde tutarlılık kontrolüdür.
- **Dönem düşüş eğilimliydi.** Haftalık ve aylık ufuk böyle dönemde işlemi azaltarak korur; doğrulama grubunda hiç işlem açmadı. Yükseliş döneminde aynı filtrelerin fırsat kaçırması beklenir. Bu, yeni veri geldikçe ölçülmeli.
- **Ufuk sınaması zayıf:** Yahoo 5 dakikalık veriyi yalnız son ~59 gün için verdiğinden daha uzun gün içi sınama yapılamadı.

## 5. Kullanıcı kararı gerektiren öneriler (uygulanmadı)

- **BIST 100 rejim filtresi:** Endeks günün VWAP'ı altındayken ya da günlük trend aşağıyken alım yapılmaz. Bu dönemdeki kayıpların çoğu piyasanın genel düştüğü günlerde oluştu. 2026-12-01'de "seçilmedi" kararı verilmişti; yeniden değerlendirilebilir.
- **Gece taşıma (haftalık/aylık swing):** Mevcut kural gece pozisyonu yasaklıyor. Haftalık/aylık ufukta pozisyonu günlerce taşımak ayrı bir strateji olur ve yeni risk kuralları gerektirir.
- **Maliyet:** Kayma varsayımı her yönde %0,1. Likit paylarda gerçek kayma daha düşük olabilir. Aracı kurum tarifesi ve gerçek dolumlarla güncellenmesi (R-08) sonucu doğrudan iyileştirir.

## 5 hisse uygulama testi (07.12.2026, Geriye dönük test ekranı)

ENERY, SKBNK, EDATA, GARAN, THYAO · 100.000 ₺ sanal · alım oranı 0,2 · Yahoo gecikmeli veri · strateji ve ufuk ekrandan seçildi
(testler #5–#10, ekran görüntüleri `ai-tools/.temp/islem-ekrani/bes-*.png`).

| Koşu | Dönem | Net K/Z | Getiri | En büyük düşüş | İşlem | Kazanma | Kâr faktörü | Kârlı gün |
|---|---|---|---|---|---|---|---|---|
| Geliştirilmiş · Gün içi | 26.11–07.12 | −833,70 ₺ | −%0,83 | %2,61 | 25 | %32 | 0,77 | 2/8 |
| Klasik · Gün içi | 26.11–07.12 | −3.594,82 ₺ | −%3,59 | %3,61 | 60 | %23 | 0,48 | 2/8 |
| Geliştirilmiş · Haftalık | 26.11–07.12 | −883,84 ₺ | −%0,88 | %1,15 | 14 | %29 | 0,46 | 3/8 |
| Geliştirilmiş · Aylık | 26.11–07.12 | −557,75 ₺ | −%0,56 | %1,15 | 11 | %27 | 0,51 | 2/7 |
| Geliştirilmiş · Gün içi | 07.12 | −409,84 ₺ | −%0,41 | %0,52 | 2 | %0 | 0 | 0/1 |
| Klasik · Gün içi | 07.12 | −619,82 ₺ | −%0,62 | %0,64 | 4 | %0 | 0 | 0/1 |

Pay bazında (Geliştirilmiş · Gün içi): EDATA +832, ENERY +185, SKBNK −568, GARAN −626, THYAO −657 ₺.
Sonuç: geliştirilmiş strateji zararı Klasik'e göre ~%77 azalttı, işlem sayısını 60'tan 25'e indirdi; ancak hiçbir seçenek bu dönemde
kâr üretmedi. Kâr kanıtlanmadı; başarı kapısı "kaldı" olarak kalır.

## T28: üç önerinin uygulanması ve uzun dönem araştırması (07.12.2026, K-037)

**Değişen ölçüm koşulları.** Yahoo'dan 5 dakikalık veri artık son 60 işlem günü (`range=60d`) alınıyor: test dönemi 26.11 yerine
29.10'da başlıyor (8 → 27 işlem günü). Maliyet R-08'e göre gerçekçi: komisyon binde 1 × 1,05 (BSMV) + borsa payı yüz binde 2,5 =
bir yönde %0,1075 (gidiş-dönüş %0,215); kayma alışta 1 fiyat adımı (gidiş-dönüş bir alış-satış farkı: GARAN'da ≈ %0,07, EDATA'da
≈ %0,28). Piyasa: BIST 100 Eylül başından ~%23 düştü (14.400 → 11.100); dönem içinde −%2,2.

**Sinyal kalitesi.** Maliyet öncesi kazanç cironun −%0,05 ile −%0,12'si (geliştirilmiş, 16 pay): gün içi sinyallerin kendi başına
üstünlüğü yok; gidiş-dönüş ~%0,3 maliyet zararın neredeyse tamamı.

**Karşılaştırma (27 işlem günü, 100.000 ₺, alım oranı 0,25; E = ayar grubu, D = doğrulama grubu, 16'şar pay).**

| Varyant | E getiri | D getiri | Ortalama | E/D işlem |
|---|---|---|---|---|
| Klasik | −%14,40 | −%14,70 | −%14,55 | 228/153 |
| Geliştirilmiş (T27) | −%9,41 | −%8,26 | −%8,84 | 115/77 |
| + BIST 100 bugün artıda (yeni varsayılan) | −%5,85 | −%6,27 | −%6,06 | 81/60 |
| + BIST 100 günlük trend yukarı | %0 | %0 | %0 | 0/0 (endeks dönem boyunca düşüşte) |
| Gece taşıma + BIST 100 artıda + 3R + 6 ATR | +%4,58 | −%5,26 | −%0,34 | 55/44 |
| Aynısı, haftalık ufuk | −%2,03 | −%1,85 | −%1,94 | 28/7 |
| Aynısı, gece taşımasız | −%9,49 | −%6,68 | −%8,09 | 90/58 |

Kârlı gün sayısı (26 gün): geliştirilmiş E 10, D 8; gece taşımalı E 11, D 7. Gece taşımada en çok taşıma günü (5/10/20) sonucu
değiştirmedi; pozisyonlar daha önce stop/iz süren stopla çıkıyor.

**Karar.** (1) BIST 100 "bugün artıda" filtresi her iki grupta zararı azalttığı için geliştirilmiş stratejide varsayılan açık.
(2) Gece taşıma seçimli (varsayılan kapalı): iki grubun ortalamasında en iyi sonuç (−%0,34), fakat gruplar arası fark büyük (+%4,58 /
−%5,26) ve açılış boşluğu riski taşır; kullanıcı bilerek seçer. (3) Günlük trend filtresi düşüş piyasasında hiç alım yaptırmadı (zarar
0); seçenek olarak komut satırında var, ekranda yok. Yalnız alım yönlü (R-07) bir sistemle düşen piyasada kâr kanıtlanmadı; başarı
kapısı "kaldı".

### T28: 10 hisse uygulama testi (Geriye dönük test ekranı, 07.12.2026)

ENERY, SKBNK, EDATA, GARAN, THYAO, ASELS, AKBNK, BIMAS, TUPRS, PGSUS · 100.000 ₺ sanal · alım oranı 0,25 · Yahoo gecikmeli veri ·
29.10–07.12 (27 işlem günü) · gerçekçi maliyet (R-08, K-037) · testler #13–#19, ekran görüntüleri `ai-tools/.temp/islem-ekrani/on-*.png`.

| Koşu | Net K/Z | Getiri | En büyük düşüş | İşlem | Kazanma | Kâr faktörü | Kârlı gün |
|---|---|---|---|---|---|---|---|
| Klasik | −13.459,46 ₺ | −%13,46 | %14,72 | 218 | %27,5 | 0,47 | 7/27 |
| Geliştirilmiş, BIST 100 filtresiz | −4.498,55 ₺ | −%4,50 | %6,85 | 98 | %40,8 | 0,68 | 12/27 |
| Geliştirilmiş (BIST 100 filtresi, varsayılan) | −2.906,51 ₺ | −%2,91 | %6,15 | 74 | %39,2 | 0,73 | 7/22 |
| Geliştirilmiş + gece taşıma | **+5.520,77 ₺** | **+%5,52** | %4,40 | 51 | %39,2 | 1,56 | 9/19 |
| Geliştirilmiş + gece taşıma, haftalık ufuk | −15,63 ₺ | −%0,02 | %2,72 | 16 | %37,5 | 0,99 | 6/14 |
| Bugün, geliştirilmiş | 0 | 0 | 0 | 0 | — | — | BIST 100 gün boyu eksi: alım yok |
| Bugün, klasik | −1.104,74 ₺ | −%1,10 | %1,14 | 8 | %0 | 0 | 0/1 |

Gece taşımalı koşuda pay bazında: EDATA +4.467, ENERY +1.440, THYAO +802, PGSUS +635, GARAN +593, BIMAS +417, AKBNK −82,
SKBNK −681, ASELS −1.038, TUPRS −1.044 ₺; kârın büyük kısmı çok günlük trendlerden (EDATA 02.11→05.11 +2.742). Kârlı gün oranı gün
içi koşularda da gece taşımada da yarının altında: sistem az sayıda büyük kazançla, çok sayıda küçük stopla çalışıyor.

**Sınır.** Bu 10 payın 6'sı ayar grubundandır (E) ve dönemde güçlü yükselen paylar (EDATA +%26, THYAO +%26, PGSUS +%24, ENERY +%14)
içerir; doğrulama grubunda (D) aynı ayar −%5,26 verdi. Gece taşımanın kârı pay seçimine çok bağlı; kâr kanıtlanmış sayılmaz.
