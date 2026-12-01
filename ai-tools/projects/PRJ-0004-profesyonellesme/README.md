# Profesyonelleşme: İnceleme Bulguları, Başarı Kapısı, Geriye Dönük Test, İşletim

## Proje Hafızası
- ID: `PRJ-0004` | Ana Task: `DEV-0002` | Durum: `in-progress` | Öncelik: `P1` | Workstream: `development`
- Created / Updated: `2026-12-01` / `2026-12-01`. Owner: `project-planner`
- İlerleme: `Tasks: 17/21`
- 2026-12-01: Plan yazıldı. Kaynak: ikinci kod incelemesi ve `ai-tools/.temp/analysis/profesyonellik-onerileri.md` (analiz dokümanı incelemesi).
- 2026-12-01 (kullanıcı): "Önerileri uygula." Kararlar K-031–K-034 (aşağıda). Sektör sınırı ve BIST 100 rejim filtresi seçilmedi.
- 2026-12-01 (kullanıcı, PRJ-0004 sürerken): Bu iş bitince (1) mobil ve web tarafının paralel ilerleyip ilerlemediği gösterilecek; (2) veri sağlayıcı olarak aracı kurum Matriks MQTT market dokümanına (analistdocs.matriksdata.com/mqtt/market) göre ayarlanacak, ileride farklı aracı kurumlar eklenebilecek, mobil ve web altyapısı buna göre kurulacak; API anahtarları sonra verilecek. Ayrı proje (PRJ-0005) olarak planlanacak.

## Hedef
Uygulamayı gerçek paraya hazırlık düzeyine taşımak: açık inceleme bulgularını kapatmak, 1. faz başarısını sayıyla ölçmek, gerçek veri gelince
çalışacak geriye dönük testi kurmak, sistemi izlenebilir ve işletilebilir yapmak, kullanıcı deneyimini profesyonel işlem araçları düzeyine çekmek.

## Kapsam
- İnceleme bulguları (ikinci inceleme 1–8) ve doküman tutarsızlıkları (D1–D7).
- Başarı kapısı (K-031), açık risk tavanı (K-032), durdurma seçenekleri (K-033), R-04 sonrası yeniden başlatma açıklaması (K-034).
- Geriye dönük test (G-18): komut, maliyet, örneklem içi/dışı ayrımı.
- İşletim: sağlık uçları, saat sapması, ayar doğrulama, sürüm, sistem alarmı, ayrı test veritabanı, CI, metrikler, konteyner, kurtarma rehberi.
- Kullanıcı deneyimi: performans panosu, dışa aktarma, izleme listesinde fiyat ve durum, grafik okunurluğu, koyu tema, uyarı filtresi, ayarlar ekranı.

## Kapsam Dışı
- Sektör sınırı ve BIST 100 rejim filtresi (kullanıcı seçmedi, 2026-12-01).
- KAP ve kurumsal olay takvimi filtresi: veri kaynağı gerekir (Q-001).
- Gerçek veriyle geriye dönük testin koşturulması ve sonuçlarının yorumu: Q-001. Altyapı bu projede kurulur, CSV ve yapay veriyle denenir.
- İnternete açma, ters vekil ve TLS sertifikası: Q-006. Uygulama tarafındaki çerez ve belirteç güvenliği bu projededir.
- 2. faz emir adaptörü ve mutabakat (G-13–G-15).

## Bağlı Gereksinimler
- G-07, G-08, G-10, G-12, G-18, G-19; R-04, R-10–R-12; N-03, N-04, N-08, N-09, N-10, N-11

## Kararlar
- K-031 (kullanıcı, 2026-12-01): 1. faz başarı ölçütü: en az 200 sonuçlanmış 5 dk uyarı; maliyet sonrası beklenen değer > +0,10 R ve %95 güven aralığının alt sınırı > 0; 20 işlem gününde en büyük düşüş < %8; sınır ihlali 0 (kapanışta kontrol nedeniyle %0,5'e kadar sarkma ihlal sayılmaz).
- K-032 (kullanıcı, 2026-12-01): Açık risk tavanı: açık pozisyonların ve bekleyen alımların stopa kadar toplam riski yatırım tutarının %3'ünü aşamaz.
- K-033 (kullanıcı, 2026-12-01): Durdurmada kullanıcı seçer: "yeni alımı durdur, pozisyonları koru" ya da "hepsini sat ve durdur".
- K-034 (kullanıcı, 2026-12-01): R-04 sonrası bilinçli yeniden başlatma alımı ertesi gün açar; ekranda ve dokümanda açıkça yazılır.
- K-5 (PRJ-0003'ten devam): her görev sonunda otomatik commit + `gelistirme`e push + pano (K-029). `main`e birleştirme kullanıcı onayıyla.

## Bağımlılık Sırası
T01–T03 (inceleme bulguları) → T04–T05 (risk ve durdurma) → T06 (günlük sonuç) → T07 (başarı kapısı) → T08 (geriye dönük test)
T06 → T09 (performans) ; T10, T11 bağımsız ; T12 → T13 ; T15 → T16, T17 ; T18–T20 bağımsız ; hepsi → T21

## Durum Ledger
| # | Alt madde | Ön koşul | Kabul kriteri / doğrulama | Risk | A | T | K | D |
|---|---|---|---|---|---|---|---|---|
| T01 | Canlı akış tamamlama: yeniden kurulumda ve kesintide kaçan mumlar kaynaktan tamamlanır, tamamlanan eski mum gecikmiş sayılır (N-03); yeni eklenen payın bugünkü mumları döngüye yüklenir | - | Kayıp senaryosu testi (önce kırmızı); yeni pay saatlik mum testi | Orta | [x] | [ ] | [x] | [x] |
| T02 | Bildirim dayanıklılığı: kanal hataları hedef başına; abonelik anahtarı doğrulama; süresi geçen kuyruk kaydı atlandı; aynı tarayıcı başka kullanıcıda 409 yerine devralma; canlı uyarı bağlantısı yeniden deneme | - | Bozuk abonelik ve zaman aşımı testleri; diğer kullanıcıya gönderim sürer | Orta | [x] | [ ] | [x] | [x] |
| T03 | Analiz düzeltmeleri: formasyon taraması tek sefer; uyarı stopu en çok %3 (yuvarlama içe); kod yorumlarında G-10 | - | Puanlayıcı ve stop testleri; analiz sonuçları değişmez | Düşük | [x] | [ ] | [x] | [x] |
| T04 | Açık risk tavanı %3 (K-032) | - | Geçer/reddeder ve küçültme testleri; başaşa çekilen pozisyonun riski 0 | Orta | [x] | [ ] | [x] | [x] |
| T05 | Durdurma seçenekleri (K-033) ve R-04 açıklaması (K-034) | - | Koru: stop ve gün sonu çalışır, alım yok; sat: sonraki mumda satış, sonra biter | Orta | [x] | [ ] | [x] | [x] |
| T06 | Günlük sonuçlar (gün başı, gün sonu, zirve, en düşük) ve sınır sarkması ölçümü (GAP-007) | T04 | Gün sonu kaydı; sarkma olayda sayıyla | Düşük | [x] | [ ] | [x] | [x] |
| T07 | 1. faz başarı kapısı (K-031): maliyet sonrası R, güven aralığı, 20 günlük en büyük düşüş, ihlal; rapor ekranında geçti/geçmedi | T06 | Bilinen dizilerle hesap testleri | Orta | [x] | [ ] | [x] | [x] |
| T08 | Geriye dönük test (G-18): Worker komutu, bellekte aynı motor, CSV/yapay veri, maliyet dahil, örneklem içi/dışı ayrı rapor | T07 | Yapay veriyle uçtan uca koşu; aynı girdide aynı sonuç | Orta | [x] | [ ] | [x] | [x] |
| T09 | Performans panosu (sermaye eğrisi, en büyük düşüş, kazanma oranı, kâr faktörü, ortalama kazanç/kayıp) ve CSV dışa aktarma | T06 | Hesap testleri; ekran testi | Düşük | [x] | [ ] | [x] | [x] |
| T10 | İzleme listesinde son fiyat, günlük değişim, son uyarı; grafikte etiket birleştirme ve formasyon katmanı; koyu tema; AL/SAT ikonla | - | Bileşen testleri; ekran görüntüsü | Düşük | [x] | [ ] | [x] | [x] |
| T11 | Uyarı filtresi (en düşük puan, yalnız güçlü, dilim) pano ve bildirimde; ayarlar ekranı (filtreler düzenlenir, risk ve analiz parametreleri salt okunur) | - | Filtre testleri; ayar geçmişi yazılır | Düşük | [x] | [ ] | [x] | [x] |
| T12 | Sağlık uçları (canlı/hazır), saat sapması kontrolü, başlangıç ayar doğrulaması, sürüm numarası | - | Uç testleri; yanlış ayarla açılmama testi | Düşük | [x] | [ ] | [x] | [x] |
| T13 | Sistem alarmı: seansta analiz gecikirse sistem sahibine e-posta/tarayıcı bildirimi | T12 | Sanal saatle alarm testi; tekrar engeli | Orta | [x] | [ ] | [x] | [x] |
| T14 | Oturum güvenliği: çerez Development dışında yalnız HTTPS; çıkışta yenileme belirteci iptali (oturum damgası) | - | Çıkıştan sonra eski yenileme belirteci 401 | Orta | [x] | [ ] | [x] | [x] |
| T15 | Ayrı test veritabanı zorunluluğu; CI iş akışı (derleme, birim, PostgreSQL ile entegrasyon, açık paket taraması, kapsam) | - | Testler canlı adla başlamaz; iş akışı dosyası | Orta | [x] | [ ] | [x] | [x] |
| T16 | Metrikler (paket süresi, uyarı, emir/ret, kuyruk yaşı) | - | Metrik testleri | Düşük | [x] | [ ] | [x] | [x] |
| T17 | Konteyner ile yerel kurulum (`docker compose`: PostgreSQL, API, Worker, Web) | T15 | Bu ortamda `docker compose up` ve sağlık ucu | Orta | [x] | [ ] | [x] | [x] |
| T18 | Kurtarma rehberi: RPO/RTO hedefleri, WAL arşivleme, aylık geri yükleme tatbikatı | - | Rehber; WAL ayarı bu ortamda denenir | Düşük | [ ] | [ ] | [ ] | [ ] |
| T19 | Analiz dokümanı düzeltmeleri D1–D7 ve K-031–K-034 | - | Doküman güncel; strateji dosyalarında kararlar | Düşük | [ ] | [ ] | [ ] | [ ] |
| T20 | API sözleşme testi (v1 JSON alan adları sabit) | - | Sözleşme değişince test kırılır | Düşük | [ ] | [ ] | [ ] | [ ] |
| T21 | Kapanış: inceleme, makbuz, pano | T01–T20 | Testler geçer; makbuz | Düşük | [ ] | [ ] | [ ] | [ ] |

## Doğrulama Kapısı
- Her task: `dotnet build` uyarısız, `dotnet test` geçer, validator ve kb-audit temiz, pre-commit geçer.
- Risk davranışını değiştiren task (T04, T05) için kural başına geçer/reddeder testi ve mutasyon kontrolü.
- Her görevden sonra pano güncellenir (K-4).

## Riskler ve Açık Sorular
- Q-001: gerçek veri olmadan başarı kapısı ve geriye dönük test yalnız yazılım olarak doğrulanır; strateji başarısı ölçülemez.
- Q-006: sistem alarmının ve HTTPS'in nihai kurulumu çalışma yerine bağlı.
- 2026-12-01: T01 tamam: Canlı akış port'u son işlenen mumdan sonrasını ister (IPiyasaVerisi.CanliMumlarAsync(semboller, sonra)); Worker AnalizDongusu.AkisBaslangici() ile akışı kurar: yeniden kurulumda ve kesintide kaçan mumlar önce gelir, tekrarlar ayıklanır. Kapanışından 5 dk fazla sonra işlenen mum gecikmiş: analiz edilir, işlem kararı vermez; Demo gecikmiş mumla dolum/stop/alım yapmaz (N-03). Çalışırken eklenen payın bugünkü mumları döngüye yüklenir (PayEkleAsync). Kanıt: kesinti/yeniden kurulum testi 96/96 mum (eski davranışa dönünce kırıldı), gecikme testi, yeni pay saatlik mum testi (düzeltmesiz yanlış çıktığı da doğrulandı), Demo gecikmiş mum testi. Testler: birim 313, entegrasyon 51. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T02 tamam: Kanal hataları sonuçla döner (bozuk anahtar kalıcı hata, push/SMTP zaman aşımı geçici hata); servis hedef ve kullanıcı başına yalıtır; bekleyen kaydı kalan kullanıcı sonraki turlarda işlenir, süresi geçen kayıt atlandı olur; abonelik anahtarları API'de ve kanalda doğrulanır (AbonelikDogrulama); abonelik (kullanıcı, adres) başına benzersiz (migration AbonelikKullaniciBasina), çıkışta sunucudaki abonelik silinir; canlı uyarı bağlantısı ilk denemede kurulamazsa yeniden denenir. Kanıt: 4 birim (bozuk anahtar/zaman aşımı, doğrulama, kullanıcı yalıtımı, süresi geçen kayıt), 2 entegrasyon (API doğrulama ve paylaşılan tarayıcı, yeniden bağlanma); mutasyonla yeniden deneme ve yalıtım testleri kırıldı. Testler: birim 317, entegrasyon 52. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T03 tamam: Formasyon taraması mum başına bir kez (puanlayıcıya hazır sonuç verilir; aynı sonucu verdiği testli); uyarı stopu dışa yuvarlama %3'ü aşarsa içe yuvarlanır (10,01'de 9,71; altı fiyat bandında en çok %3 testli); kod yorumlarında Demo süresi G-10. Not: 50 hisse paket süresi bu turda test veritabanında 87 çalışan Demo oturumuyla ölçüldüğü için öncekiyle karşılaştırılamadı (T15 ayrı test veritabanı). Testler: birim 318, entegrasyon 52. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T04 tamam: Açık risk tavanı (K-032): açık pozisyonların adet × (maliyet − stop) (başaşta 0) ve bekleyen alımların adet × (limit − stop) toplamı yatırım tutarının %3'ünü aşamaz; sığmayan alım küçülür, yer yoksa gerekçeyle reddedilir (RiskAyarlari.AcikRiskTavani). Kanıt: 3 kural testi (ret, küçülme, başaş ve bekleyen sayımı), rastgele gün testine değişmez eklendi; tavan kaldırılınca 2 test kırıldı. R-12 testi açık riski %0,5'e indirilerek yalnız R-12'yi sınayacak biçimde düzeltildi. Testler: birim 321, entegrasyon 52. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T05 tamam: Durdurma seçenekleri (K-033): yeni alımı durdur/pozisyonları koru (bekleyen alımlar iptal; stop, sat uyarısı, gün sonu çalışır; alım yeniden açılabilir), hepsini sat ve durdur (her mumda kalan pozisyon satılır, bitince deneme biter; pozisyon yoksa hemen biter), denemeyi şimdi bitir (son fiyattan). API: /demo/alim-durdur, /alim-ac, /hepsini-sat; ekranda Durdur seçenekleri, durum etiketleri. R-04 (K-034): yeniden başlatma olayı ve ekran 'alım ertesi işlem günü açılır' der; eski test gün içi açmayı elle yapıyordu, K-034'e göre düzeltildi (aynı gün ret, ertesi gün alım). Kanıt: 2 motor, 1 Demo servisi, 1 API testi; mutasyonla 3 test kırıldı. Testler: birim 324, entegrasyon 53. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T06 tamam: Günlük sonuçlar: gun_sonuclar tablosu (hesap+gün başına tek satır; gün başı, son, gün içi en yüksek/en düşük, zirve; RLS), her Demo işleminde güncellenir; risk_olaylari'na tutar ve sinir sütunları: günlük sınır, toplam sınır ve koruma olayında tetiklenme anındaki tutar ve aşılan çizgi (sarkma ölçümü, GAP-007). API /demo/gunluk. Kanıt: motor testi (en yüksek/düşük, 500 ₺ sarkma), depo testi (tek satır güncelleme, sarkma alanları, RLS). Testler: birim 325, entegrasyon 54. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T07 tamam: 1. faz başarı kapısı (K-031): Application/Rapor/BasariKapisi; 5 dk uyarı sayısı ≥ 200, maliyet sonrası beklenen değer (gidiş-dönüş 2 × (komisyon + kayma) uyarının riskine göre R'den düşülür) > +0,10 R ve %95 alt sınır > 0, son 20 işlem günü en büyük düşüş < %8 (günlük sonuçlardan), sınır ihlali 0 (%0,5 sarkma payı). API /rapor/basari-kapisi; Rapor ekranında kart (geçti/kaldı/veri yetersiz, yapay veri notu). Kanıt: 5 hesap testi (net R, güven aralığı, düşüş, ihlal, genel karar), 1 bUnit, 1 API testi. Testler: birim 330, entegrasyon 55. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T08 tamam: Geriye dönük test (G-18): Worker 'geri-test' komutu; GeriTestMotoru canlıdakiyle aynı analiz döngüsü, Demo servisi, işlem motoru, sanal aracı kurum ve uyarı sonuçlandırıcıyı bellekteki depolarla çalıştırır (veritabanına yazmaz); CSV ya da yapay veri; ayrım tarihiyle örneklem içi/dışı ayrı rapor (performans, başarı kapısı K-031, uyarı başarısı, kayıp sınırı olayları), islemler.csv. Performans hesaplayıcısı (Application/Rapor/Performans) T09'da da kullanılacak. Hata bulundu ve düzeltildi: test saatine göre sıra durumu verilmediği için ilk koşuda hiç işlem olmamıştı. Kanıt: aynı girdi aynı sonuç, CSV = yapay birebir aynı işlemler, dönem ayrımı ve rapor, işlem eşleştirme testi; 5 pay 64 gün koşusu 21 sn (yapay veride R-04 toplam sınırı -%15,03'te botu durdurdu, ihlal 0). Testler: birim 334, entegrasyon 55. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T09 tamam: Performans paneli (getiri, düşüş, kazanma, kâr faktörü, komisyon), SVG sermaye eğrisi, CSV dışa aktarma (BOM, ';', formül enjeksiyonu koruması). Birim 336, entegrasyon 64 geçti. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T10 tamam: İzleme listesinde son fiyat, önceki İstanbul günü kapanışına göre değişim ve son uyarı; grafikte aynı mumdaki etiketler birleşir, formasyon katmanı aç/kapa, Türkçe formasyon adları; açık/koyu/sistem tema (grafik dahil); AL/SAT ok simgeleri. Tarayıcıda doğrulandı (konsol hatası 0). Birim 345, entegrasyon 64 geçti. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T11 tamam: Uyarı filtresi (en düşük puan, yalnız güçlü, dilim) kullanıcı başına, geçmişli (kullanici_ayarlari, RLS); pano listesi veritabanında, canlı uyarı ve bildirim kuyruğu aynı kuralla süzülür; hisse sayfası süzgeçsiz. Ayarlar ekranı: filtre düzenlenir, risk ve analiz parametreleri salt okunur. Bulgu düzeltildi: varsayılan yetki keşif/sayaç tablolarına yazma ve geçmişlere silme veriyordu (UygulamaYetkileriDaralt; sıfırdan kurulumda 69 entegrasyon testi geçti). RLS koruma testi eklendi. Birim 351, entegrasyon 69 geçti. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T12 tamam: Sürüm 0.4.0+commit (Directory.Build.props); /saglik/canli ve /saglik/hazir (veritabanı, bekleyen migration, saat sapması; sorun varsa 503, yanıtta bağlantı bilgisi yok); başlangıç ayar doğrulaması API ve Worker'da (sahip/postgres kullanıcısıyla bağlantı, bilinmeyen veri kaynağı, tarih biçimi, aralıklar, köken, SMTP/VAPID); Worker şema eski ya da veritabanı yoksa başlamaz. Bulgu: uygulama rolü migration geçmişini okuyamıyordu (SemaSurumuOkuma). Birim 351, entegrasyon 88 geçti. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T13 tamam: Sistem alarmı: seansta analiz 10 dk'dan fazla gecikirse sistem sahiplerine açık kanallarından (e-posta/tarayıcı) bir kez ALARM, sürerse saatte bir hatırlatma (Alarm:TekrarDakika), düzelince Düzeldi; seans kapanınca sessiz kapanır. Gecikme kuralı ortak (AnalizGecikmesi): seans başından ölçülür, açılıştaki yanlış 'gecikmede' bandı düzeldi. Alıcılar sistem_sahipleri keşif tablosundan (tetikleyici; RLS aşılmaz, mevcut sahipler ilk girişte kaydolur). Birim 359, entegrasyon 89 (sıfırdan kurulumda da 89) geçti. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T14 tamam: Her giriş ayrı oturum (oturumlar, RLS); çerez ve belirteçler oturum kimliği taşır; her istekte oturum denetlenir (60 sn önbellek, çıkışta hemen düşer). Çıkış o oturumu, 'tüm cihazlardan çıkış' hepsini iptal eder: eski çerez, erişim ve yenileme belirteci 401; web çıkışı mobil oturumu düşürmez. Oturum kimliği olmayan eski belirteç reddedilir. Development dışında çerez yalnız HTTPS. Mutasyonla doğrulandı. Birim 360, entegrasyon 93 geçti. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T15 tamam: Entegrasyon testleri yalnız adında 'test' geçen veritabanında çalışır (canlı bitsoto reddedilir); test veritabanı betikleri (bash ve PowerShell, sıfırdan kurulum + migration). CI (.github/workflows/ci.yml): kırmızı çizgi, ai-tools/KB denetimi, uyarısız Release derleme, zafiyetli paket taraması (temiz), PostgreSQL 16 servisiyle sıfırdan test veritabanı, testler (atlanan yasak), kapsam özeti (%93,2; migration kodu hariç). Bulgu: coverlet 6.0.4 Infrastructure'ı ölçemiyordu, 10.0.1'e yükseltildi. CI adımları yerelde birebir koşuldu; GitHub'da ilk çalışma doğrulanacak. Birim 360, entegrasyon 98 geçti. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T16 tamam: Metrikler (System.Diagnostics.Metrics, ölçer BitsOtoTrade): mum işlenen (durum), işleme süresi, kapanıştan gecikme, uyarı (dilim/güç/gecikmiş), Demo işlenen/hata/gerçekleşme (yön)/risk olayı (tür; yalnız yazılan kayıt), bildirim (kanal/sonuç), sistem alarmı. Etiketlerde kişisel veri ya da tutar yok. dotnet-counters ile canlı; Worker 15 dk'da bir loga özet (Metrik:OzetDakika). CI GitHub'da ilk iki çalışmada yeşil (T15 doğrulandı). Birim 363, entegrasyon 98 geçti. Kullanıcıda doğrulama bekliyor.
- 2026-12-01: T17 tamam: Docker: tek Dockerfile (derle → api, worker, goc = EF migration paketi, web = nginx + Blazor WASM), compose (PostgreSQL 16 + rol/veritabanı başlatma, migration tamamlanınca API/Worker, panel aynı kökenden /api ve /hub vekili), parolalar .env'de (repoda yalnız .env.ornek). Burada derlenip çalıştırıldı: migration uygulandı, hazırlık 'hazir', tarayıcıyla kurulum + 2FA + giriş + Demo + izleme + grafik + ayarlar + çıkış (eski çerez 401), çerez Secure/HttpOnly/Strict. Bulgular düzeltildi: vekil arkasında hız sınırı tek IP'ye düşüyordu (GuvenilenVekiller + X-Forwarded-For, istemci başına 429 doğrulandı), birim izinleri, GSS kütüphane hatası, sürümde commit. CI'ya imaj derleme ve compose doğrulama işi eklendi. Birim 363, entegrasyon 99 geçti. Kullanıcıda doğrulama bekliyor.
