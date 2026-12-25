---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: b54d86e
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Açık Sorular ve Kararlar

Kullanıcı kararı bekleyen soruların tek kaynağı bu dosyadır. Yanıtlanan soru "Kararlar" tablosuna taşınır; ilgili strateji, kural ve bilgi dosyaları aynı işte güncellenir.

## Açık sorular

| ID | Soru | Neyi engelliyor | Durum |
|---|---|---|---|
| Q-001 | Aracı kurumun adı ve API belgesi (gerçek zamanlı ve geçmiş veri, düzeltilmiş fiyat, tedbirli hisse bilgisi, emir, istemci emir kimliği, bekleyen stop, komisyon) | 1. fazın gerçek veriyle çalışması, 2. faz | Ertelendi (kullanıcı, 2026-11-29); teknik analiz veri kaynağından bağımsız yapılır |
| Q-006 | Uygulama sürekli nerede çalışacak: kendi bilgisayar mı, sunucu mu? | Kurulum aşaması | Ertelendi (kullanıcı, 2026-11-29); kod iki ortamda da çalışacak biçimde yazılır |
| Q-011 | Ürün olarak sunulacaksa yasal çerçeve (SPK, veri lisansı, kişisel veri) ve çok kullanıcılı güvenlik | Yalnız ürünleşme | Ertelendi (ürün aşaması) |
| Q-012 | SMS sağlayıcısı | SMS kanalı | Ertelendi (SMS kanalı devreye alınırken) |

## Kararlar

| ID | Tarih | Karar | Kaynak |
|---|---|---|---|
| K-001 | 2026-11-29 | Teknoloji: .NET (Core) ile devam; güncel sürüm .NET 10. Veritabanı PostgreSQL 17, panel Blazor | Kullanıcı, analiz dokümanı |
| K-002 | 2026-11-29 | Tüm geliştirme `C:\Özel Projeler\BitsOtoTrade` klasöründe | Kullanıcı |
| K-003 | 2026-11-29 | Geliştirme yerelde; merge ve push yalnız kullanıcının açık isteğiyle. Varsayılan kapanış commit-only | Kullanıcı |
| K-004 | 2026-11-29 | ai-tools yapısı "AI Tools Kurulum Rehberi"ne göre, BitsOtoTrade'e uyarlanarak kurulur; Aşama 7 (çok oturum) kurulmaz | Kullanıcı |
| K-005 | 2026-11-29 | Önceki Bitsbot kodu kullanılmaz; proje sıfırdan | Kullanıcı ("tüm yapılanları unut") |
| K-006 | 2026-11-29 | Q-003: Risk varsayılanları olduğu gibi onaylandı: işlemde %70, günlük hedef +%5, koruma −%0,5, kâr kilidi %1 (zirveden en fazla %1 geri verme), stop %1, en fazla 3 pozisyon, asgari güven 0,50. Hedef/koruma arasındaki 10 kat fark bilinçli. Değerler yine hesap başına ayar olarak durur **Yerini K-018–K-021 aldı.** | Kullanıcı |
| K-007 | 2026-11-29 | Q-007: Kod şimdilik yalnız yerelde. Teslim `.patch` + `git am` ile sürer; GitHub'a gönderimi kullanıcı daha sonra kendisi yapacak | Kullanıcı |
| K-008 | 2026-11-29 | Q-002: Demo önce yapay veriyle (yol haritası 1–7); gerçek veri 8. aşamada bağlanır **Yerini K-016 aldı.** | Kullanıcı |
| K-009 | 2026-11-29 | Q-004: Formasyon listesi 11: al yönlü çekiç, yutan boğa, sabah yıldızı, ikili dip, direnç kırılımı, ters omuz-baş-omuz, boğa bayrağı, yükselen üçgen kırılımı; sat yönlü (yalnız kapatma) yutan ayı, ikili tepe, akşam yıldızı | Kullanıcı |
| K-010 | 2026-11-29 | Q-005: Varsayılan hisse evreni BIST 100 (hesap başına değiştirilebilir). Düşük likiditeli hisselerde kayma riski ölçülür **Yerini K-014 aldı** (izleme listesini kullanıcı seçer). | Kullanıcı |
| K-011 | 2026-11-29 | Q-008: Bildirim kanalı e-posta (SMTP); SMTP kimliği şifreli kasada **K-017 ile genişledi.** | Kullanıcı |
| K-012 | 2026-11-29 | Q-009: Canlıya geçiş ölçütü: gerçek veriyle en az 20 işlem günü Demo, sıfır koruma çizgisi ihlali, yazılım hatası yok; kâr şartı yok. Başlangıç tutarı canlı aşamada belirlenir | Kullanıcı |
| K-013 | 2026-11-29 | Q-010: Uzun vadede ürün hedefi var. İlk sürüm tek kullanıcı; mimari çok hesaplı kalır. Ürünleşme öncesi yasal ve güvenlik analizi (Q-011) | Kullanıcı |
| K-014 | 2026-11-29 | Kapsam değişti. 1. faz: kullanıcının seçtiği hisselerde 5 dk / 1 saat / 1 gün teknik analiz, al/sat uyarısı, grafik ve Demo. 2. faz (1. faz başarılıysa): aracı kurumla otomatik al-sat | Kullanıcı |
| K-015 | 2026-11-29 | Şimdilik tek kullanıcı; mimari SOLID ilkelerine uygun ve çok kullanıcıya/hesaba genişleyebilir | Kullanıcı |
| K-016 | 2026-11-29 | Göstergeler: EMA 50/100/200 (günlük ve periyot bazlı, ikisi de ayar), RSI (14; 70/30), MACD (12-26-9), hacim, 11 formasyon. Uyarıların anlamlı olması için 1. fazda gerçek veri gerekir; yapay veri yalnız yazılım testinde | Kullanıcı |
| K-017 | 2026-11-29 | Uyarılar her zaman ekranda; tarayıcı bildirimi, e-posta ve SMS profilden isteğe bağlı (varsayılan kapalı) | Kullanıcı |
| K-018 | 2026-11-29 | Kullanıcı yatırım tutarını ve hisse bazında alım oranını belirler; alım, bu oran ile işlem başı risk (%1) hesabının küçüğüyle yapılır | Kullanıcı |
| K-019 | 2026-11-29 | Kayıp sınırları yatırım tutarı üzerinden: günlük %5 (gün başına göre), toplam %15 (ulaşılan en yüksek tutara göre). Toplam sınırda pozisyonlar satılır, bot durur; yeniden başlatınca zirve sıfırlanır. Para ekleme/çekme zirveyi aynı miktarda düzeltir | Kullanıcı |
| K-020 | 2026-11-29 | Kâr: hedef %3–5; %3'te koruma çizgisi, sonra zirve − 1 puan; %5'te pozisyonların yarısı satılır, kâr %5'i geçebilir | Kullanıcı |
| K-021 | 2026-11-29 | Yalnız eldeki hisse satılır; açığa satış yok | Kullanıcı |
| K-022 | 2026-11-29 | Demo: kullanıcı sanal tutarı girer; son kullanıcıya en fazla 7 gün, sonra yeniden başlatılabilir; sistem sahibine sınır yok; 1. fazda; gerçek hesapla aynı anda çalışabilir, uyarıları yalnız ekranda | Kullanıcı |
| K-023 | 2026-11-29 | Uyarı üretim kuralı (puanlı, eşik 60), BIST piyasa kuralları (ilk 15 dk alım yok, son alım 17:30, kapanış 17:45, tavan/tedbir/likidite filtreleri, en fazla 50 hisse) ve R-10–R-14 (ATR stop, %1 risk, 4 pozisyon, 10 alım/gün, limit emir) | Uzman önerisi; kullanıcı onayladı (2026-11-29) |
| K-024 | 2026-11-29 | Q-014: Devre kesici ya da endeks durdurmasında yeni alım yok, pozisyon kayıp hesabında son fiyatla izlenir; otomatik işlem yalnız Yıldız ve Ana Pazar paylarında (Alt Pazar, YİP, PÖİP'te yalnız uyarı) | Kullanıcı |
| K-025 | 2026-11-29 | Altyapı web ve mobilde çalışabilecek şekilde kurulur: önce API; web ve mobil istemciler aynı API'yi kullanır | Kullanıcı |
| K-026 | 2026-11-29 | Q-015: proje yapısı Domain, Analysis, Application, Infrastructure, Adapters (Simulation, Notifications, Kurum), Contracts, Api, Worker, Ui, Web; Mobile 1. fazdan sonra (.NET MAUI Blazor Hybrid). 1. fazda web + PWA. Kurum seçilene kadar CSV içe aktarma adaptörü | Kullanıcı |
| K-027 | 2026-11-29 | K-007 değişti: kod özel GitHub deposunda (`hamzaerors/BitsOtoTrade`). Geliştirme `gelistirme` dalında yapılır ve gönderilir; `main`e merge yalnız kullanıcı onayıyla. Kullanıcı yerelde `git pull` ile alır | Kullanıcı |
| K-028 | 2026-11-29 | Geliştirme bulut oturumunda sürer; git'e her commit ve GitHub'a her push'tan önce kullanıcıya sorulur | Kullanıcı |
| K-029 | 2026-11-29 | K-028 güncellendi: kullanıcı PRJ-0003 görevlerinin tamamlanmasını ve her görevin otomatik commit edilip `gelistirme` dalına gönderilmesini istedi; `main`e merge yine yalnız kullanıcı onayıyla | Kullanıcı |
| K-030 | 2026-11-30 | 5 dakikalık mumlar 24 ay saklanır (`Bakim:BesDakikalikSaklamaAy`); saatlik ve günlük mumlar, uyarılar, işlemler ve risk olayları silinmez (Q-016 kapandı) | Kullanıcı |
| K-031 | 2026-12-01 | 1. faz başarı ölçütü: en az 200 sonuçlanmış 5 dk uyarı; maliyet sonrası beklenen değer > +0,10 R ve %95 güven aralığının alt sınırı > 0; 20 işlem gününde en büyük düşüş < %8; sınır ihlali 0 (%0,5'e kadar sarkma ihlal sayılmaz) | Kullanıcı |
| K-032 | 2026-12-01 | Açık risk tavanı: açık pozisyonların ve bekleyen alımların stopa kadar toplam riski yatırım tutarının %3'ünü aşamaz (risk kuralı eklemesi; mevcut kurallar gevşemez) | Kullanıcı |
| K-033 | 2026-12-01 | Durdurmada kullanıcı seçer: yeni alımı durdur ve pozisyonları koru, ya da hepsini sat ve durdur | Kullanıcı |
| K-034 | 2026-12-01 | R-04 sonrası bilinçli yeniden başlatma alımı ertesi gün açar; ekranda ve dokümanda açıkça yazılır. Sektör sınırı ve BIST 100 rejim filtresi şimdilik uygulanmaz | Kullanıcı |
| K-035 | 2026-12-01 | İki adımlı doğrulama geliştirme tamamlanana kadar herkes için zorunlu değil (yalnız geliştirme ortamı; üretimde kapatılamaz); kullanıcı Profil'den açıp kapatabilir; geliştirmede basit test kullanıcısı. Herkes için yeniden zorunlu yapma ertelendi (PRJ-0004 T24) | Kullanıcı |
| K-036 | 2026-12-07 | Aracı kurum verisi gelene kadar test verisi Yahoo Finance (ücretsiz, ~15 dk gecikmeli, resmi API değil): yalnız test, geriye dönük test ve Demo; ekranda "gecikmeli veri". Yapay ve gerçek mumlar aynı veritabanında tutulmaz. Pazar bilgisi yalnız ayardaki listeden (yoksa otomatik alım yok). PRJ-0004 T25 | Kullanıcı |
| K-037 | 2026-12-07 | Kullanıcı üç öneriyi onayladı (PRJ-0004 T28): (1) R-08 gerçek maliyet modeli: aracı kurum komisyonu binde 1 + %5 BSMV + borsa payı yüz binde 2,5 (bir yönde %0,1075), kayma alışta 1 fiyat adımı (gidiş-dönüş bir alış-satış farkı); aracı kurum seçilince (Q-001) tarifesiyle güncellenir. (2) BIST 100 filtresi: geliştirilmiş stratejide varsayılan açık, endeks bugün önceki kapanışının altındaysa yeni alım yok; veri yoksa alım yok. (3) Gece taşıma: G-16 "gece pozisyon yok" kuralının seçimli istisnası; yalnız kullanıcı seçerse, geliştirilmiş stratejide, en çok 10 işlem günü; R-03/R-04/R-05/R-10 taşınan pozisyonlara da uygulanır; açılış boşluğunda stop açılıştan dolar. K-034'teki "BIST 100 rejim filtresi uygulanmaz" kararının yerine geçer | Kullanıcı |
| K-038 | 2026-12-26 | Kullanıcı onayı (PRJ-0004 T31): seçimli modüller eklenir (BIST 100 rejimi, saatlik ADX, BIST 100'e göre güç, olağandışı hacim). Hepsi kapalı gelir, yalnız alımı zorlaştırır; geriye dönük testte tek tek ölçülüp sonucu iyileştirmeyen kapalı kalır. Arbitraj eklenmez; balina takibinin BIST karşılığı (KAP %5 bildirimleri) sonraya, derinlik ve kurum dağılımı aracı kurum seçimine (Q-001) bağlı | Kullanıcı |
| K-039 | 2026-12-26 | Kullanıcı kararı (PRJ-0004 T33): anlık veri sonra alınacak; ~15 dk gecikmeli veri anlık veri gibi işlenir. Uyarılar "gecikmiş" sayılmaz, bildirim gider; ekran bandı ve mesaj verinin gecikmeli olduğunu söylemeyi sürdürür. Gerçek emirde gecikmeli veri kullanılmaz. Hedef günü kârla kapatmak; başarı, kârlı gün oranıyla birlikte en kötü gün ve al-tut kıyasıyla ölçülür. Yeni modüller (zarar freni, maliyet filtresi) kapalı gelir | Kullanıcı |
