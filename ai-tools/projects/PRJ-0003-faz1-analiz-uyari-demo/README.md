# 1. Faz: Analiz, Uyarı, Grafik ve Demo

## Proje Hafızası
- ID: `PRJ-0003` | Ana Task: `DEV-0001` | Durum: `in-progress` | Öncelik: `P1` | Workstream: `development`
- Created / Updated: `2026-11-29 22:00` / `2026-11-29 22:00`. Owner: `project-planner`
- İlerleme: `Tasks: 2/21`
- 2026-11-29: Plan yazıldı (PRJ-0002 T13). Kaynak: onaylı analiz dokümanı ve teknik analiz (K-014–K-026).
- 2026-11-29 (kullanıcı): Plan onaylandı; T01 başladı.
- 2026-11-29: Proje özel GitHub deposuna gönderildi (`main` = c508212); geliştirme `gelistirme` dalında (K-027).
- 2026-11-29: T01 tamam: 11 kaynak + 2 test projesi (`BitsOtoTrade.slnx`), Directory.Build.props, global.json, `/api/v1/saglik`, Türkçe web iskeleti. `dotnet build` 0 uyarı/0 hata; `dotnet test` 6/6 geçti (birim 5, entegrasyon 1, atlanan 0). Mimari testler kural bozularak denendi: 5 testin 5'i de kırıldı. Kullanıcıda doğrulama bekliyor.

## Hedef
Kullanıcının izleme listesindeki BIST hisselerinde 5 dakika, 1 saat ve 1 gün dilimlerinde gösterge ve formasyon analizi yapıp puanlı al/sat uyarısı veren, uyarıları ekranda ve seçilen kanallarda gösteren, hisseyi grafikte çizen ve otomatik işlem kurallarını sanal parayla deneyen (Demo) uygulamayı; web ve mobile hazır, önce-API mimarisiyle yazmak.

## Kapsam
- Çözüm iskeleti ve mimari kurallar (K-026).
- Domain: pay, mum, zaman dilimi, seans takvimi, fiyat adımı ve fiyat limiti.
- Analiz: göstergeler, pivot, 11 formasyon, uyarı puanlayıcı, genel durum özeti.
- Kalıcılık: PostgreSQL şeması, RLS, saklama.
- Veri: yapay veri ve CSV içe aktarma (gerçek veri adaptörü Q-001'e bağlı).
- Arka plan servisi, API (REST + SignalR), web istemcisi (PWA), bildirimler (tarayıcı, e-posta).
- Demo: sanal aracı kurum, risk motoru (R-01–R-15), piyasa filtreleri, işlem takibi.
- Uyarı başarısı raporu (G-19).

## Kapsam Dışı
- Gerçek emir (2. faz), aracı kurum emir adaptörü, mutabakat (G-13–G-15).
- SMS kanalı (Q-012), yerel mobil uygulama (K-026: 1. fazdan sonra).
- İnternete açma, sunucu kurulumu (Q-006).
- Gerçek veri adaptörü: aracı kurum seçilene kadar engelli (Q-001); defterde T19 olarak durur.

## Bağlı Gereksinimler
- G-01–G-12, G-16, G-17 (internete açılmadan önce), G-18 (CSV ile), G-19
- R-01–R-15 (Demo'da)
- N-01–N-13

## Stratejik Hizalama
- Sonuç: `Conditional Go`. Koşullar: (1) kullanıcı bu planı onaylar; (2) uyarıların anlamlı ölçümü (G-19) ve 2. faza geçiş ölçütü (K-012) gerçek veriyi bekler (Q-001); 1. fazın yazılımı veri kaynağından bağımsız tamamlanabilir.

## Mevcut Durum
Ürün kodu yok. ai-tools kurulu (PRJ-0001). Analiz ve teknik analiz onaylı (PRJ-0002). Kullanıcının bilgisayarında .NET 10 SDK var; PostgreSQL kurulumu bu projede doğrulanmadı.

## Hedef Tasarım
Analiz dokümanı "Teknik analiz" bölümü ve `knowledge/architecture/overview.md`. Proje adları ve referans izinleri: `rules/architecture-rules.md`.

## Kararlar
- K-1 (kullanıcı, 2026-11-29): Proje yapısı ve önce-API (K-025, K-026).
- K-5 (kullanıcı, 2026-11-29): Kalan görevler sırayla tamamlanır; her görev bitince otomatik commit + `gelistirme`e push + pano (K-029).
- K-4 (kullanıcı, 2026-11-29): Her görevden sonra ilerleme panosu yeniden üretilir ve yayımlanır (claude.ai pano sayfası).
- K-3 (kullanıcı, 2026-11-29): Geliştirme bulut oturumunda sürer; her commit ve push'tan önce kullanıcıya sorulur (K-028).
- K-2 (kullanıcı, 2026-11-29): Kod özel GitHub deposunda; geliştirme `gelistirme` dalında, `main`e merge kullanıcı onayıyla (K-027; K-007'nin yerini aldı).

## Bağımlılık Sırası
T01 → T02 → T03 → T04 → T05 → T06 → T07 (çekirdek, dış bağımlılık yok)
T01 → T08 (veritabanı) → T09 (veri) → T10 (servis)
T07 + T10 → T11 (API) → T12 (web) → T13 (bildirim)
T08 → T14 (Demo) → T15 (risk) → T16 (işlem takibi)
T07 + T10 → T17 (uyarı başarısı)
T10–T17 → T18 (bakım) → T20 (uçtan uca) → T21 (kapanış)
T19 (gerçek veri) Q-001'i bekler; T09'daki port üzerine yazılır.

## Ajan ve Skill Atamaları
Her task `bitsoto-feature` akışıyla yapılır, `bitsoto-verify` ile kanıtlanır, `bitsoto-code-review` ile gözden geçirilir. Birincil roller task listesinde.

## Uygulama Task Listesi
- [x] T01 Çözüm iskeleti ve mimari testler -> Rol: architect -> Skill: bitsoto-feature -> Kontrol: `dotnet build`, mimari test
- [x] T02 Domain temelleri: pay, pazar, mum, dilim, fiyat adımı, fiyat limiti, seans takvimi, ISaat -> Rol: trading-domain-specialist -> Kontrol: birim testleri
- [x] T03 Mum toplayıcı: 5 dk → 1 saat, açılış/kapanış seansı, geç/eksik mum -> Rol: backend-specialist -> Kontrol: birim testleri
- [x] T04 Göstergeler: EMA, RSI, MACD, ATR, hacim ortalaması, ısınma -> Rol: trading-domain-specialist -> Kontrol: referans değer testleri
- [x] T05 Pivot bulucu ve 5 mum formasyonu -> Rol: trading-domain-specialist -> Kontrol: bulur/bulmaz testleri
- [x] T06 6 grafik formasyonu -> Rol: trading-domain-specialist -> Kontrol: bulur/bulmaz testleri
- [x] T07 Uyarı puanlayıcı, uyarı yaşam döngüsü, genel durum özeti -> Rol: trading-domain-specialist -> Kontrol: senaryo testleri
- [x] T08 Veritabanı: şema, migration, RLS, mum bölümleme -> Rol: database-architect -> Kontrol: entegrasyon testleri
- [x] T09 Veri adaptörleri: IPiyasaVerisi, yapay veri, CSV içe aktarma, geçmiş yükleme -> Rol: backend-specialist -> Kontrol: içe aktarma testleri
- [x] T10 Arka plan servisi: analiz döngüsü, outbox, sağlık kaydı -> Rol: backend-specialist -> Kontrol: sanal saatli gün testi
- [x] T11 API: kimlik (parola + iki adımlı), /api/v1, OpenAPI, SignalR hub, LISTEN/NOTIFY -> Rol: backend-specialist + security-specialist -> Kontrol: API entegrasyon testleri
- [x] T12 Contracts, Ui, Web: giriş, izleme listesi, uyarılar, grafik, PWA, duyarlı tasarım -> Rol: frontend-specialist -> Kontrol: bileşen testleri + kullanıcıda ekran kontrolü
- [x] T13 Bildirimler: tarayıcı (Web Push), e-posta, profil tercihleri, tekrar engeli -> Rol: backend-specialist -> Kontrol: kanal testleri
- [x] T14 Demo: oturum, sanal tutar, 7 gün sınırı, sanal aracı kurum -> Rol: trading-domain-specialist -> Kontrol: birim testleri
- [x] T15 Risk motoru: R-01–R-15, uygulama sırası, piyasa filtreleri (K-024) -> Rol: trading-domain-specialist -> Kontrol: her kural için geçer/reddeder testi
- [x] T16 İşlem takibi ekranları: Demo paneli, hisse bazında işlemler, risk olayları -> Rol: frontend-specialist -> Kontrol: kullanıcıda ekran kontrolü
- [x] T17 Uyarı başarısı raporu (G-19) -> Rol: backend-specialist -> Kontrol: rapor testleri
- [x] T18 Bakım: saklama süreleri, gece yedeği, log rotasyonu -> Rol: devops-engineer -> Kontrol: bakım testi
- [ ] T19 Gerçek veri adaptörü (Q-001 bekliyor) -> Rol: backend-specialist -> Kontrol: kurum belgesine göre
- [x] T20 Uçtan uca: tam gün, yarım gün, devre kesici senaryoları; performans; yerel kurulum rehberi -> Rol: test-engineer -> Kontrol: uçtan uca testler + kullanıcıda çalıştırma
- [x] T21 Git kapanışı -> Rol: project-planner -> Kontrol: `git status` temiz, makbuz

## Durum Ledger
| # | Alt madde | Ön koşul | Kabul kriteri / doğrulama | Risk | A | T | K | D |
|---|---|---|---|---|---|---|---|---|
| T01 | Çözüm iskeleti: 14 proje (K-026), Directory.Build.props (nullable, uyarılar hata), mimari test (referans izinleri) | - | `dotnet build` uyarısız; mimari test geçiyor; kullanıcıda aynı sonuç | Düşük | [x] | [x] | [x] | [x] |
| T02 | Domain temelleri: pay, pazar, mum, zaman dilimi, fiyat adımı, fiyat limiti (içe yuvarlama), kapanış seansı aralığı, devre kesici oranları, sıra durumu, seans takvimi (tam/yarım gün), ISaat | T01 | Fiyat adımı tablosunun her sınırı, Yıldız/Ana/Alt limitleri, devre kesici oranları, seans saatleri testli | Orta | [x] | [x] | [x] | [x] |
| T03 | Mum toplayıcı: 5 dk'dan saatlik mum, açılış/kapanış seansı fiyatlarının ilk/son muma katılması, geç ve eksik mum | T02 | Örnek gün testlerinde saatlik mumlar elle hesaplananla aynı | Orta | [x] | [x] | [x] | [x] |
| T04 | Göstergeler: EMA 50/100/200, RSI 14 (Wilder), MACD 12-26-9, ATR 14, hacim ortalaması; ısınma | T02 | Bilinen referans değerlerle eşleşme (tolerans belgelenir); ısınma testleri | Orta | [x] | [x] | [x] | [x] |
| T05 | Pivot bulucu; çekiç, yutan boğa/ayı, sabah/akşam yıldızı | T04 | Her formasyon için en az 2 bulur, 2 bulmaz testi; geleceğe bakmama testi | Orta | [x] | [x] | [x] | [x] |
| T06 | İkili dip/tepe, direnç kırılımı, ters OBO, boğa bayrağı, yükselen üçgen; hedef, geçersizlik, çizim noktaları | T05 | Her formasyon için bulur/bulmaz ve başarısız kırılım testi | Yüksek | [x] | [x] | [x] | [x] |
| T07 | Uyarı puanlayıcı (bileşenler, üst dilim, günlük ölçek), geçerlilik, bekleme, birden çok tetik, genel durum özeti | T06 | 59/60 eşiği, RSI > 70, ısınmamış tetik, üst dilimde kapanmamış mum senaryoları | Orta | [x] | [x] | [x] | [x] |
| T08 | Veritabanı: EF Core modeli, migration, RLS (kullanıcı/hesap), mum tablosu aylık bölümleme, kısıtlı uygulama kullanıcısı | T01 | Kullanıcıda PostgreSQL'de migration; RLS yalıtım testi geçiyor | Orta | [x] | [x] | [x] | [x] |
| T09 | Veri: IPiyasaVerisi portu, yapay veri üreticisi, CSV içe aktarma (biçim doğrulama, düzeltilmiş fiyat işareti), ilk geçmiş yükleme | T03, T08 | Hatalı CSV reddediliyor; örnek dosya içe aktarılıyor | Düşük | [x] | [x] | [x] | [x] |
| T10 | Arka plan servisi: mum paketi → analiz → uyarı → outbox; yeniden başlatmada devam; sağlık kaydı | T07, T09 | Sanal saatle tam gün birkaç saniyede; yeniden başlatma testi | Orta | [x] | [x] | [x] | [x] |
| T11 | API: tek kullanıcı girişi + iki adımlı doğrulama (TOTP), /api/v1 uç noktaları, OpenAPI, SignalR hub, LISTEN/NOTIFY | T10 | API entegrasyon testleri; yetkisiz istek reddi; sırlar log'da yok | Yüksek | [x] | [x] | [x] | [x] |
| T12 | Contracts, Ui, Web: giriş, izleme listesi, uyarı listesi, hisse grafiği (3 dilim, göstergeler, formasyon ve uyarı işaretleri), PWA, telefon genişliği | T11 | Bileşen testleri; kullanıcı ekranları masaüstü ve telefonda kontrol eder | Orta | [x] | [x] | [x] | [x] |
| T13 | Bildirimler: Web Push (servis çalışanı, VAPID), e-posta (SMTP sırrı kasada), profil tercihleri, tekrar engeli, Demo'da dış kanal yok | T11, T12 | Kanal başına test; Demo uyarısının dış kanala gitmediği test | Orta | [x] | [x] | [x] | [x] |
| T14 | Demo: oturum, kullanıcının girdiği sanal tutar, 7 gün sınırı (sahibe sınırsız), sanal aracı kurum (kayma, komisyon, fiyat adımı) | T08, T10 | Süre dolunca durma, sonuçların saklanması testleri | Orta | [x] | [x] | [x] | [x] |
| T15 | Risk motoru: R-01–R-15, sabit uygulama sırası, risk kapısı ve ret gerekçeleri; piyasa filtreleri (ilk 15 dk, 17:30/17:45, yarım gün, tavan, tedbir, likidite, pazar, devre kesici) | T14 | Her kural için geçer ve reddeder testi; dokümandaki örnek gün birebir | Yüksek | [x] | [x] | [x] | [x] |
| T16 | İşlem takibi ekranları: Demo paneli, hisse bazında alış/satış/kâr-zarar ve tetikleyen uyarı, risk olayları | T12, T15 | Kullanıcı ekranları kontrol eder | Düşük | [x] | [x] | [x] | [x] |
| T17 | Uyarı başarısı raporu: ilk hedef mi stop mu, isabet, ortalama getiri, beklenen değer; hisse/dilim/tetik/puan bazında | T10 | Bilinen fiyat dizileriyle rapor testleri | Düşük | [x] | [x] | [x] | [x] |
| T18 | Bakım: saklama süreleri, gece pg_dump (14 yedek), log 90 gün | T10 | Sanal saatle bakım testi; yedeğin geri yüklenebildiği kullanıcıda denenir | Düşük | [x] | [x] | [x] | [x] |
| T19 | Gerçek veri adaptörü: aracı kurum API'si (veri, tedbir, pazar, sıra durumu) | T09, Q-001 | Kurum belgesine göre; gerçek veriyle bir gün | Yüksek | [ ] | [ ] | [ ] | [ ] |
| T20 | Uçtan uca: tam gün, yarım gün, devre kesici ve yeniden başlatma senaryoları; 50 hisse < 5 sn; yerel kurulum rehberi | T13–T18 | Uçtan uca testler; kullanıcı rehberle kendi bilgisayarında çalıştırır | Orta | [x] | [x] | [x] | [x] |
| T21 | Git kapanışı: commit-only, yama teslimi, kullanıcı onayı | T01-T20 | `git status` temiz, makbuz, kullanıcı `git log` eşleşmesi | Düşük | [x] | [x] | [x] | [x] |

## D Kanıt Planı
| Task | D-Min (zorunlu) | D-Plus önerisi | D-Plus kararı |
|---|---|---|---|
| T01 | `dotnet build` + mimari test çıktısı | CI iş akışı taslağı | Kod GitHub'a gidince |
| T04 | Referans değer testleri | Bir piyasa ekranıyla elle karşılaştırma | Kullanıcı |
| T06 | Bulur/bulmaz testleri | Grafik üstünde örnek tespit görüntüleri | Kullanıcı |
| T08 | RLS yalıtım testi kullanıcı PostgreSQL'inde | Yedekten geri yükleme | T18'de |
| T15 | Her R kuralı için iki test + örnek gün | Rastgele gün üreticisiyle sınır aşılmama testi | Önerilir |
| T20 | Uçtan uca testler + kullanıcıda çalıştırma | — | — |

## Task Detayları
Her task'ın ayrıntılı alt adımları task başlarken `bitsoto-feature` akışıyla yazılır; kurallar analiz dokümanının ilgili bölümündedir (Formasyon tanımları, Uyarı kuralının ayrıntıları, Piyasa kuralları, Risk ve para yönetimi, Teknik analiz).

## Doğrulama Kapısı
- Her task: `dotnet build` uyarısız, `dotnet test` geçer, validator ve kb-audit temiz, pre-commit geçer.
- Her task `gelistirme` dalına gönderilir; kullanıcı `git pull` ile alıp kendi bilgisayarında build ve testleri çalıştırır; T kutusu kullanıcı onayıyla işaretlenir.
- Kod yalnız yerelde; merge/push kullanıcı onayıyla.
- Her görevden sonra pano güncellenir: `py -3 ai-tools/scripts/pano/build_pano.py` ve yayım (K-4).

## Riskler ve Açık Sorular
- Q-001 (aracı kurum) ertelendi: T19 ve gerçek veriyle uyarı başarısı ölçümü bekler.
- Q-006 (çalışma yeri), Q-012 (SMS): 1. fazı engellemez.
- Kullanıcının bilgisayarında PostgreSQL 17 kurulumu T08'den önce doğrulanmalı.
- Gösterge ve formasyon eşikleri ilk tahmindir (GAP-001); T17 raporuyla ayarlanır.
- 2026-11-29: T02 tamam: Domain/Piyasa (Pazar ve işlem esasları, Sembol, Pay, PayTedbiri, FiyatAdimi, FiyatLimiti, ZamanDilimi, Mum), Domain/Seans (SeansTakvimi, SeansSaatleri, OtomatikIslemSaatAyarlari, IstanbulSaati), Application ISaat, SanalSaat (Simulation), SistemSaati (Infrastructure). `dotnet build` 0 uyarı; `dotnet test` 79/79 (birim 78, entegrasyon 1, atlanan 0). Kural bozma denemesi: içeri yuvarlama ve K-024 pazar kuralı bozulunca ilgili testler kırıldı. Kullanıcıda doğrulama bekliyor.
- 2026-11-29 (kullanıcı): T01 onaylandı.
- 2026-11-29: T03 tamam: SeansIslemi, MumBirlestirici (birleştirme, açılış/kapanış seansı katma), SeansDilimleri (96/30 beş dakikalık, saatlik aralıklar), Application/Mumlar MumToplayici (yeni, aynı tekrar, düzeltme, gecikmiş, red; eksik mum listesi; gün sonu kapatma). `dotnet test` 98/98 (birim 97, entegrasyon 1, atlanan 0). Kural bozma: aralık sonu ve gün sınırı kuralları bozulunca ilgili testler kırıldı. Kullanıcıda doğrulama bekliyor.
- 2026-11-29 (kullanıcı): T02 onaylanmadı, yeniden kontrol istendi. GitHub'daki kod temiz klonda derlendi ve testleri geçti. Doğrulanmış BIST kurallarıyla karşılaştırmada eksikler tamamlandı: pazar bazında devre kesici oranları (%10/%7,5/%5), EBDKS %6, kapanış seansı ±%3 aralığı, tavana yakınlık eşiği, SiraDurumu (yeni alım yalnız sürekli işlemde, K-024), açılış (09:55) ve kapanış (18:05/12:35) fiyat belirleme saatleri. 15 yeni test; toplam 113/113.
- 2026-11-29 (kullanıcı): T02 onaylandı; T04 başladı.
- 2026-11-29: T04 tamam: Analysis/Gostergeler: Ema (SMA tohumlu), Rsi (Wilder), Macd (12-26-9), Atr (Wilder, gerçek aralık), HacimOrtalamasi (tetik mumundan önceki 20 mum; tetik mumu dahil değil), Isinma (EMA n, RSI 50, MACD 60, ATR 15, hacim 21). Referans: TA-Lib 0.8.3 ile 300 mumluk sabit tohumlu seri (`tests/.../Gostergeler/Veri/`); tüm değerler 1e-6 içinde ve aynı başlangıç indeksinde. `dotnet test` 128/128. Kural bozma: EMA alfa ve RSI yumuşatma bozulunca ilgili testler kırıldı. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T05 tamam: Analysis/Formasyonlar: FormasyonTuru (11), FormasyonTespiti (güven bileşenleri, çizim noktaları, geçersizlik), PivotBulucu (k=3/5, geleceğe bakmaz), AnalizSerisi, Çekiç, Yutan boğa/ayı, Sabah/akşam yıldızı dedektörleri, FormasyonTarayici. Her formasyon için bulur/bulmaz testleri ve kesik seri (geleceğe bakmama) testi; 148/148. Kural bozma: onay mumu, alt fitil, yıldız orta çizgisi ve pivot kesinleşme kuralları bozulunca ilgili testler kırıldı. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T06 tamam: Analysis/Formasyonlar/GrafikFormasyonlari: İkili dip/tepe, direnç kırılımı, ters omuz-baş-omuz, boğa bayrağı, yükselen üçgen; ortak: ilk kırılım (aynı formasyon tekrar bulunmaz), hedef, geçersizlik ve kırılan seviye, başarısız kırılım (2 mum). FormasyonTarayici.Tumu 11 dedektör. 21 yeni test; 169/169. Kural bozma: 7 kuralın her biri bozulunca ilgili test kırıldı (bayrak testi yalnız geri çekilmeyi sınayacak biçimde yeniden yazıldı). Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T07 tamam: Analysis/Uyarilar: UyariAyarlari (eşik 60, ağırlıklar 30/20/15/10/15/10), UyariPuanlayici (tetik: formasyon güven ≥ 0,50, MACD kesişimi, EMA 50'ye hacimli kapanış; trend, RSI (40–70 yükselen, 30 altından dönüş, uyumsuzluk; RSI>70 AL vetosu), MACD histogramı, hacim, üst dilim; günlükte 90 üzerinden ölçek; R-10 önerilen stop %1–%3, ilk hedef 2R; geçerlilik 3/2/1), UstDilimDurumu (yalnız kapanmış üst dilim mumu), UyariBekleme (30 dk/3 saat/1 gün), GenelDurumOzeti (G-05). 19 yeni test; 188/188. Kural bozma: eşik dahilliği, RSI vetosu, güven eşiği, günlük ölçek, stop sınırı ve kapanmamış üst dilim kuralları bozulunca ilgili testler kırıldı. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T08 tamam: Infrastructure/Veri: BitsOtoDbContext (kullanicilar, hesaplar, izleme_listesi, paylar, mumlar, formasyon_tespitleri, uyarilar, ayarlar, ayar_gecmisi; snake_case), Baslangic migration'ı: mumlar aylık bölümlü (mum_bolumu_hazirla/kaldir), RLS (hesap_kapsami(), ENABLE+FORCE+politika), kısıtlı kullanıcı yetkileri; Kurulum/roller.sql (bitsoto_sahip, bitsoto_uygulama; parolalar \\password ile, dosyaya yazılmaz). KapsamKesicisi (her bağlantıda app.hesap_kapsami parametreyle), VeriTabaniFabrikasi. Depolar: MumDeposu (unnest ile toplu upsert), HesapDeposu (50 pay sınırı, alım oranı toplamı ≤ %100), AyarDeposu (geçmişli). PostgreSQL 16.15 üzerinde 9/9 entegrasyon testi; RLS kapatılınca 4 yalıtım testi kırıldı. database-rules: zamanlar UTC timestamptz (teknik analizle uyumlu), rol adları. README: kurulum adımları. dotnet-ef 10.0.15 yerel araç. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T09 tamam: Application/Veri: IPiyasaVerisi (geçmiş mumlar, pay durumu ve sıra, canlı 5 dk akışı), IMumDeposu (MumDeposu uygular), GecmisYukleyici (250 günlük, ≥250 saatlik MumToplayici ile, 5 dk). Simulation/Veri: YapayPiyasaVerisi (FNV tohumlu, takvime uygun 96/30 mum, fiyat adımında, kapanmamış mum verilmez, sanal saatle canlı akış), CsvIceAktarici (Türkçe ve İngilizce biçim, satır numaralı hatalar, tek hatada dosyanın tamamı reddedilir, düzeltilmiş işareti). 11 yeni birim + 1 entegrasyon testi; birim 199, entegrasyon 10. Kural bozma: tam ret kuralı bozulunca 2 test kırıldı. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T10 tamam: Application/Analiz: AnalizDongusu (5 dk mum → kayıt + saatlik üretim → formasyon tarama → uyarı puanlama → tekrar engeli → kayıt; gecikmiş mum analiz edilir ama uyarısı 'gecikmiş' işaretlenir, düzeltme yalnız kaydedilir; gün sonunda günlük mum ve günlük analiz; yeniden başlatmada bugünün mumları ve son 1 günün uyarılarıyla durum kurulur), portlar (IFormasyonDeposu, IUyariDeposu, IServisDurumuDeposu, IIzlenenSemboller). Infrastructure: FormasyonDeposu, UyariDeposu, ServisDurumuDeposu, IzlenenSemboller; AnalizServisi migration'ı (servis_durumu, izlenen_paylar + tetikleyici; zorunlu RLS altındaki izleme listesinden hesap bilgisi sızdırmadan sembol birleşimi). Worker: ArkaPlanServisi (geçmiş yükleme, canlı akış, liste yenileme, gün sonu, hata sonrası yeniden deneme), Program (DI, user-secrets bağlantısı). Sanal saatle 2 paylı tam gün 0,4 sn; 11 uyarı, 19 formasyon. RLS'yi gevşetecek geriye dönük sayım kırmızı çizgi denetimine takıldı ve kaldırıldı (önceden izleme verisi yok). Entegrasyon testi tetikleyicide gerçek bir hata yakaladı (azaltma + silme birlikte çalışıp hâlâ izlenen payı düşürüyordu), düzeltildi. Bildirim kuyruğu (outbox) T13'te. Birim 203, entegrasyon 14. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T11 tamam: Api: kimlik (KimlikServisi: PBKDF2 parola özeti, Data Protection ile kullanıcıya bağlı şifreli TOTP anahtarı, anahtarlar veritabanı dışında, Windows'ta DPAPI; hata mesajı hangi bilginin yanlış olduğunu söylemez; sahte özetle zamanlama farkı yok), Totp (RFC 6238; 6 RFC test değeri), kurulum ucu yalnız kurulum anahtarıyla, web çerez (HttpOnly, SameSite Strict) + mobil BearerToken (30 dk erişim, 14 gün yenileme), giriş/kurulum hız sınırı (IP başına dakikada 5), /api/v1 uçları (kullanıcı, hesaplar (yalnız Demo; kırmızı çizgi 1), izleme listesi, mumlar, formasyonlar, genel durum özeti, uyarılar (izlenen paylar), servis gecikmesi), OpenAPI /openapi/v1.json, SignalR hub /hub/v1/canli (pay grupları), UyariDinleyici (LISTEN/NOTIFY, kopunca yeniden bağlanır). Migration KimlikVeKullaniciKapsami: kullanicilar RLS (kullanıcı ve giriş kapsamı), hesaplar politikası kullanıcıya genişledi, uyarı NOTIFY tetikleyicisi. Contracts V1 sözleşmeleri. 13 API entegrasyon testi + 8 TOTP birim testi; birim 211, entegrasyon 27. Kural bozma: oturum zorunluluğu, 2FA, hesap sahipliği ve hız sınırı bozulunca ilgili testler kırıldı. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T12 tamam: Web istemcisi Blazor WebAssembly PWA olarak yeniden kuruldu (yalnız API'yi çağırır; PWA ve ileride MAUI için uygun; proje bağımlılıkları değişmedi: Ui, Contracts). Contracts: tipli ApiIstemcisi. Ui (ortak bileşenler): Kok, AnaYerlesim (MudBlazor 9.12.0, MIT), Giris, Pano (Demo hesap açma, izleme listesi ve alım oranı, son uyarılar, canlı uyarı bildirimi, servis gecikme bandı, yapay veri bandı), Hisse (5 dk/1 saat/günlük; mum, EMA 50/100/200, hacim, RSI ve MACD bölmeleri, formasyon ve uyarı işaretleri; genel durum özeti), UyariListesi, ServisBandi, Atif (TradingView atfı; Lightweight Charts 5.2.0, Apache-2.0, lisans dosyasıyla). Web: çerezle API çağrısı (HttpOnly; belirteç tarayıcıda saklanmaz), Türkçe kültür, PWA manifest. API: /paylar/{s}/gostergeler, /ortam. 7 bUnit testi; birim 218, entegrasyon 27. Uçtan uca (Playwright, Chromium): tarayıcıdan giriş (TOTP), Demo hesap, izleme listesi, yapay veriyle oynatılan 27.11 gününün 12 uyarısı panoda, THYAO grafiği; telefon genişliğinde yatay taşma yok; konsol hatası yok. Kullanıcıda ekran kontrolü bekliyor. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T13 tamam: Application/Bildirim: kanal portu (IBildirimKanali), kuyruk portu, BildirimServisi (uyarı → payı izleyen kullanıcılar → açık kanallar → kuyruk (uyarı, kullanıcı, kanal başına bir kez) → gönderim; gecikmiş ve 20 dk'dan eski uyarı bildirilmez; geçici hata 5 kez denenir; geçersiz tarayıcı aboneliği silinir; kanal başına saatlik 20 sınırı). Adapters.Notifications: WebPushSifreleme (RFC 8291; RFC örneğiyle bayt bayt aynı), Vapid (RFC 8292, ES256), TarayiciKanali, EPostaKanali (MailKit 4.18.1, MIT; SMTP parolası user-secrets), SmsKanali (Q-012'ye kadar hazır değil). Bildirimler migration'ı: bildirim_tercihleri, tarayici_abonelikleri, bildirim_kuyrugu (kullanıcı RLS), bildirim_abonelikleri (izleme listesinden tetikleyiciyle, RLS aşılmadan). API: /profil/bildirim, /profil/tarayici-aboneligi. Ui: Profil sayfası, bildirim.js; servis çalışanında push ve tıklama işleyicisi. Worker: BildirimArkaPlanServisi, vapid-uret komutu. MailKit'in getirdiği açıklı System.Security.Cryptography.Pkcs 10.0.0 → 10.0.15 (derleme açığı yakaladı); çözümde açıklı paket yok. Yorum: G-11 'Demo uyarıları yalnız ekranda' Demo hesabın alım-satım olayları olarak uygulandı; analiz uyarıları pay bazındadır ve profildeki kanallara gider. Birim 231, entegrasyon 31. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T14 tamam: Demo oturumu (sanal tutar 1.000 ₺–100 milyon ₺, son kullanıcıda 7 gün, sahipte sınırsız; dolunca durur, sonuç saklanır, yeni deneme açılabilir), sanal aracı kurum (sonraki mumda dolum, kayma %0,1, komisyon onbinde 5, fiyat adımı, sürekli işlem dışında dolum yok, taban/tavan), RLS'li demo_oturumlari/islem_durumlari/islemler/risk_olaylari/para_hareketleri, tetikleyiciyle aktif_demolar, satır kilitli atomik güncelleme, Worker bağlantısı ve /demo uçları. Kanıt: 5 depo testi (RLS yalıtımı, kilit, geri alma), 3 API testi, 2 günlük yapay veri oynatması (29 AL uyarısı → 29 gerekçeli karar, 26 gerçekleşme, gece pozisyon yok, 7 gün sınırı). Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T15 tamam: İşlem motoru R-01–R-15 sabit sırayla (toplam → günlük → koruma/kısmi → stop/başaş → sat uyarısı → gün sonu → alım) ve piyasa filtreleri (10:15–17:30, yarım gün 12:00, 17:45/12:15 kapatma, sıra durumu, Yıldız/Ana Pazar, tedbir, likidite 25 milyon ₺, tavana %1, üst dilim SAT ya da bilinmiyor, gecikmiş uyarı). Her AL uyarısı gerekçeli karara döner. Kanıt: 60 kural testi (geçer/reddeder), dokümandaki örnek gün birebir (103.000 → 103.800 → %5 yarı satış → 105.100, %5,1 kapanış; zirve 120 bin → 102 bin), 10 rastgele 5 günlük değişmez testi, mutasyon kontrolü. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T16 tamam: Demo sayfası (/demo): özet kartları (tutar, gün kârı, koruma çizgisi, günlük/toplam sınır, nakit, durum ve bitiş), başlat/durdur (onaylı)/para ekle-çek/bilinçli yeniden başlat, açık pozisyonlar ve bekleyen emirler, hisse bazında alış/satış/gerçekleşen K/Z (ortalama maliyet, komisyon dahil) ve tetikleyen uyarı bağlantısı, risk olayları (retler filtreli), önceki denemeler. 'Demo · sanal para' ve 'yapay veri' etiketleri. Ek düzeltmeler: satış emirleri de risk olayı olarak yazılıyor; olay metinleri sunucu dilinden bağımsız Türkçe sayı biçiminde; gün başlamadan önce sınırlar o anki tutardan. Kanıt: 4 bUnit/hesap testi, yapay veriyle iki gün oynatılıp Playwright ekran görüntüsü (masaüstü + telefon, taşma yok, konsol hatası yok); birim 296, entegrasyon 40 geçti. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T17 tamam: Uyarı başarısı (G-19): UyariSonuclandirici (önce hedef 2R mi stop −1R mi; aynı mumda ikisi → stop; süre 5 dk gün sonu, 1 saat 40 mum, günlük 20 mum), UyariSonucServisi (Worker başlangıçta ve gün sonunda, sonuç bir kez yazılır), uyarilar tablosuna sonuç sütunları (migration UyariSonuclari), rapor ucu ve /rapor ekranı (hisse, dilim, tetik, puan aralığı, yön; isabet, ortalama getiri, beklenen değer R; yapay veri etiketi). Kanıt: 7 bilinen fiyat dizisi/rapor testi, 1 bUnit, 1 veritabanı testi. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T18 tamam: Bakım: JSON satır log dosyası (Worker ve API, günlük döner, 90 gün saklanır; N-09), gece 02:30 bakım servisi (24 aydan eski 5 dk mumlar silinir; saatlik/günlük, uyarı ve işlemler kalır; yeniden başlatmada aynı gün tekrar çalışmaz), ops/yedek: yedekle.ps1 (postgres yöneticisiyle pg_dump -Fc, doğrulama, son 14), geri-yukleme-dene.ps1 (ayrı deneme veritabanına geri yükler, sayar, RLS'yi denetler, siler), gorev-kaydet.ps1 (Görev Zamanlayıcı 03:15). Yedek uygulama içinde değil: FORCE RLS altında tam döküm RLS'yi aşan rol ister; uygulamaya bu yetki verilmez (kırmızı çizgi 4). Kanıt: 2 bakım + 2 log/mum testi; betikler bu ortamda PowerShell 7.5 ile çalıştırıldı: 17 yedekten 14 kaldı, geri yüklemede satır sayıları birebir (hesaplar 336, islemler 168, mumlar 144.924, uyarılar 409), RLS yerinde. 24 ay varsayılanı Q-016 olarak kullanıcı kararına açıldı. Geri yüklemenin kullanıcının Windows'unda denenmesi bekleniyor. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T20 tamam: Uçtan uca (yapay veri, gerçek veritabanı): yarım gün (mumlar 12:30'da biter, kapatma 12:15, 12:00 sonrası alım yok), devre kesici 11:00–14:00 (alım yok, gerekçe 'sıra durumu DevreKesici', aralıkta dolum yok, sonra devam), gün ortasında yeniden başlatma (gün başı korunur, tekrar gelen paket işlenmez, GunBasladi tek, her AL uyarısı tek karar), 50 hisse: 12 paket ortalama 462 ms, en uzun 684 ms (N-10 sınırı 5 sn; test veritabanında 34 çalışan Demo oturumu varken). Performans için Demo servisine paket önbelleği eklendi (önce en uzun 3,9 sn idi). KURULUM.md: Windows'ta sıfırdan kurulum ve 8 adımlık kabul kontrolü. Not: yarım gün oynatmasında AL uyarısı çıkmadı; 12:00 sınırı birim testlerinde doğrulanıyor. GAP-007 (sınırdan sarkma) yapay veride ölçülemedi, açık. Testler: birim 306, entegrasyon 47 geçti. Kullanıcının kendi bilgisayarında rehberle çalıştırması bekleniyor. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: T21 tamam: Git kapanışı: gelistirme dalı temiz ve uzakla eşit; 24 commit + makbuz (makbuz-T21.md: commit aralığı, test sayıları birim 306/entegrasyon 47, açık kalanlar). main'e birleştirme yapılmadı; kullanıcının git log eşleşmesi ve onayı bekleniyor. Kullanıcıda doğrulama bekliyor.
- 2026-11-30: Onay öncesi tam kod incelemesi (`inceleme-raporu.md`): 1 kritik (Demo'da eldeki payın izlemeden çıkarılması), 5 uyarı (hesap başına hata yalıtımı, önbellek, stop %3 sınırı, log yazma hatası, 2FA kod tekrarı), 2 bilgi düzeltildi; her biri testli, mutasyonla doğrulandı. Testler: birim 309, entegrasyon 51 geçti.
- 2026-11-30: Kullanıcı onayı: T03–T18, T20, T21 (T kutuları işaretlendi). T19 Q-001'i bekliyor. Q-016 kararı K-030 (5 dk mum 24 ay). `gelistirme` → `main` birleştirmesi kullanıcı onayıyla.
