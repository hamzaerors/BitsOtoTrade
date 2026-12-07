---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/strategy/bitsoto-platform/05-capability-map.md
id: BITSOTO-RULE-TRADING-DOMAIN
scope:
  - src/BitsOtoTrade.Domain/**
  - src/BitsOtoTrade.Analysis/**
  - src/BitsOtoTrade.Application/**
  - src/BitsOtoTrade.Adapters.*/**
applies_to:
  - trading
  - backend
severity: Kritik
owner: trading-domain-specialist
last_verified_commit: 3c8f0d4
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Trading Domain Rules

Kaynak: BistBot Analiz Dokümanı (G-01–G-19, R-01–R-15, piyasa kuralları, uyarı üretim kuralı) ve kararlar (`strategy/bitsoto-platform/07-open-questions.md`, K-014–K-023). Değerler kullanıcı tarafından onaylandı; yine de kodda sabit gömülmez, ayar olarak durur.

## Zorunlu Kurallar

### Analiz ve uyarı (1. faz)
- Karar yalnız mum kapanınca verilir; üç zaman dilimi (5 dk, 1 saat, 1 gün) ayrı değerlendirilir (G-02).
- Uyarı tek göstergeden doğmaz: tetik zorunludur; tetik + trend + RSI + MACD histogramı + hacim + üst dilim uyumu 0–100 puan üretir, eşiğin (varsayılan 60) altı uyarı değildir (G-06, K-023).
- RSI > 70 iken AL uyarısı verilmez. Düşük hacimli kırılım hacim puanı almaz.
- Isınmamış gösterge (yeterli mum yok) puan vermez; uyarıda "veri yetersiz" yazar. Eksik mum doldurulmaz, uydurulmaz.
- Her uyarı hisse, dilim, yön, puan, sağlanan bileşenler ve zamanla kaydedilir; geçerlilik ve bekleme süresi ayardır (N-07, N-08).
- Her formasyon tespiti uyarıya dönüşmese de grafik noktalarıyla kaydedilir.
- Göstergeler düzeltilmiş fiyatla hesaplanır; düzeltilmemiş veri "düzeltilmemiş" işaretlenir.

### Otomatik işlem (Demo ve 2. faz)
- Yalnız alım yönlü pozisyon açılır; satış yalnız eldeki hisseyi kapatır, açığa satış yoktur (R-07).
- Alımı yalnız 5 dakikalık AL uyarısı başlatır; saatlik ya da günlük trend SAT yönündeyse alım yapılmaz. Günlük uyarılar bilgi amaçlıdır.
- Hiçbir alım risk kapısından (`RiskKapisi`) geçmeden verilmez. Her R kuralı ayrı bir sınıftır ve ret gerekçesi döner; her ret risk olayı olarak kaydedilir.
- Her mumda uygulama sırası sabittir: toplam sınır → günlük sınır → kâr koruma → pozisyon stopları → sat uyarıları → gün sonu kapanışı → yeni alımlar.
- Kâr/zarar; gerçekleşmiş kâr/zarar + açık pozisyonların son fiyattan değeri − komisyon ve kayma ile hesaplanır.
- Günlük kayıp sınırına (R-03) ulaşınca tüm pozisyonlar kapanır, o gün yeni alım yok. Toplam sınırda (R-04) pozisyonlar satılır ve bot durur; yalnız kullanıcı bilinçli olarak yeniden başlatabilir, zirve o anki tutara eşitlenir.
- Kâr koruma çizgisi (R-05) yalnız yukarı hareket eder ve %3'ün altına inmez; aşağı çeken kod yasaktır. %5'te açık pozisyonların yarısı satılır (R-06).
- Pozisyon stopu (R-10) yalnız yukarı ya da başaşa çekilir. Stop olan hisseye o gün tekrar girilmez.
- Adet = en küçüğü (alım oranı × yatırım tutarı ÷ fiyat; işlem başı risk ÷ (giriş − stop)); aşağı yuvarlanır (R-11). En fazla 4 pozisyon, toplamı yatırım tutarını aşamaz (R-12); günde en fazla 10 alım (R-13).
- Para ekleme/çekme kâr/zarar sayılmaz; zirve ve gün başı aynı miktarda düzeltilir (R-15).
- Piyasa kuralları (G-16): ilk 15 dakikada yeni alım yok; son alım 17:30, kapatma 17:45 (yarım günde 12:00 ve 12:15); gece pozisyon yok (tek istisna: kullanıcının seçtiği gece taşıma, K-037; yalnız geliştirilmiş stratejide, en çok 10 işlem günü, risk sınırları taşınan pozisyona da uygulanır); tavana %1'den yakın (tavan pazarın marjıyla: Yıldız %20, Ana %15, Alt %10), tedbirli ya da düşük likiditeli hissede otomatik alım yok; emir fiyatı fiyat adımına yuvarlanır. Saatler İstanbul yerel saatidir; değerler ve kaynakları `knowledge/domain/bist-piyasa-kurallari.md` sayfasındadır ve ayar olarak tutulur.
- Devre kesici ya da endeks durdurması sırasında yeni alım yapılmaz; satılamayan pozisyon kayıp hesabında son fiyatla izlenir. Otomatik alım yalnız Yıldız ve Ana Pazar paylarında; Alt Pazar, YİP ve PÖİP'te yalnız uyarı (K-024).
- Yeniden başlatmada gün başı tutarı, zirve, koruma çizgisi ve kilitler kayıttan devam eder; geçmiş mumlarla emir verilmez (R-09, N-03).
- Demo ve gerçek veriler ayrı tutulur ve etiketlenir; Demo uyarıları dış kanala gönderilmez (G-11).
- 2. faz: her emir göndermeden önce benzersiz istemci emir kimliğiyle kaydedilir (G-14); açılışta mutabakat farkında yeni alım kilitlenir (G-15).
- Emin olunamayan her durumda (veri yok, bağlantı kopuk, hesap okunamadı) yeni alım yapılmaz; satış ve koruma çalışır.
- Risk değerlerini değiştirmek ya da bir kuralı devre dışı bırakmak kullanıcı onayı ister (kırmızı çizgi 2).

## Denetim

- Her gösterge bilinen referans değerlerle; her formasyon "bulur" ve "bulmaz" örnekleriyle testlidir.
- Uyarı kuralı puan sınırı (59/60), RSI > 70 ve ısınma senaryolarıyla testlidir.
- Her R kuralı için en az bir başarılı ve bir reddedilen senaryo testi vardır (`testing-rules.md`).
- `EmirVer`/`GonderAsync` çağrılarının risk kapısı sonucundan sonra geldiği kod incelemesinde kontrol edilir.
- `KorumaCizgisi` ve stop atamalarının yalnız büyüten koşulda yapıldığı aranır.
- Uçtan uca gün testi (sanal saat): kayıp sınırları aşılmaz (tolerans: bir mumluk sarkma, ölçülerek raporlanır).

## İhlal Davranışı

- Risk kapısını atlayan emir yolu, aşağı inen koruma çizgisi, kayıtsız emir, açığa satış, Demo uyarısının dış kanala gitmesi: teslim bloklanır.
