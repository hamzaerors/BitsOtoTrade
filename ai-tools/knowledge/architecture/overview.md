---
source_paths:
  - ai-tools/rules/architecture-rules.md
  - ai-tools/rules/database-rules.md
  - ai-tools/rules/security-rules.md
owner: architect
last_verified_commit: 3c8f0d4
last_verified_at: 2026-11-29
staleness_policy: update-when-source-path-changes
---

# Mimari Genel Bakış

**Durum: hedef tasarım (taslak).** Ürün kodu henüz yok; bu sayfa [BistBot Analiz Dokümanı](https://claude.ai/artifact/MABUA4WNUSUbJs8f1SCvTt)
"Önerilen mimari" bölümünü ve `rules/architecture-rules.md` kararlarını açıklar. Bağlayıcı proje adları `rules/architecture-rules.md` tablosundadır; "öneri" yazan satırlar teknik analizde
(PRJ-0002 T12) kullanıcı onayıyla kesinleşir. Kod yazıldıkça `source_paths` gerçek `src/` yollarıyla güncellenir ve bu satır kaldırılır.

## Ana fikir

Çekirdek kurallar (göstergeler, formasyonlar, uyarı üretimi, risk, seans) hiçbir dış sisteme bağlı olmadan yazılır ve testlenir.
Piyasa verisi, aracı kurum, bildirim kanalları, veritabanı ve saat değiştirilebilir adaptörlerdir (N-02). Arka plan servisi
(analiz + Demo/otomatik işlem) ile web paneli ayrı programlardır; veritabanı üzerinden konuşur. Panel kapalıyken analiz sürer.

## Bileşenler

| Bileşen | Proje (taslak) | Ne yapar | Neden ayrı |
|---|---|---|---|
| Domain | `BitsOtoTrade.Domain` | Kullanıcı, hesap, izleme listesi, mum, uyarı, işlem günü, risk kuralları, emir, seans takvimi | Dış bağımlılığı yok; en çok test burada |
| Analiz | `BitsOtoTrade.Patterns` (öneri: `Analysis` olarak genişletmek; T12'de kullanıcı onayı) | Göstergeler (EMA, RSI, MACD, hacim, ATR), 11 formasyon dedektörü, uyarı puanlama, genel durum özeti | Strateji değişse de risk çekirdeği değişmez |
| Uygulama | `BitsOtoTrade.Application` | Analiz döngüsü, uyarı yaşam döngüsü (geçerlilik, bekleme), işlem motoru (Demo ve 2. faz), portlar, `ISaat` | Adaptörler bu arayüzleri uygular |
| Altyapı | `BitsOtoTrade.Infrastructure` | EF Core + PostgreSQL depoları, kullanıcı/hesap kapsamı (RLS), kimlik kasası | Veritabanı ayrıntısı çekirdeğe sızmaz |
| Simülasyon adaptörü | `BitsOtoTrade.Adapters.Simulation` | Sanal aracı kurum (Demo) ve testler için yapay veri | Gerçekle aynı arayüz; motor ayırt etmez |
| Veri/kurum adaptörü | `BitsOtoTrade.Adapters.<Kurum>` | Gerçek piyasa verisi; 2. fazda emir | Kurum seçilince (Q-001) |
| Bildirim adaptörleri | Öneri: `BitsOtoTrade.Adapters.Notifications` (T12'de kullanıcı onayı) | Tarayıcı bildirimi, e-posta, SMS; ortak `IBildirimKanali` | Yeni kanal mevcut kodu değiştirmeden eklenir |
| Arka plan servisi | `BitsOtoTrade.Worker` | Mum kapanışlarında analiz, uyarı, Demo/otomatik işlem; panelden gelen komutlar | Sürekli çalışır; panelden bağımsız |
| API | Öneri: `BitsOtoTrade.Api` + `Contracts` (Q-015) | Sürümlü REST (/api/v1) ve SignalR hub; giriş ve iki adımlı doğrulama | Web ve mobil istemcilerin tek kapısı (K-025) |
| Web istemcisi | `BitsOtoTrade.Web` (+ öneri: ortak `Ui` bileşenleri) | İzleme listesi, uyarılar, grafikler, Demo, ayarlar; telefona PWA olarak kurulabilir | Verileri yalnız API'den alır |
| Mobil (ileride) | Öneri: `BitsOtoTrade.Mobile` (.NET MAUI Blazor Hybrid) | Aynı `Ui` bileşenleri ve aynı API | 1. fazda yok |

Referans izinleri ve yasaklar: `rules/architecture-rules.md`.

## Bir mumun yolculuğu

1. Veri adaptörü mum paketini verir (5 dk; saatlik ve günlük mumlar bunlardan ya da kaynaktan); servis mum kapanınca işler.
2. Göstergeler güncellenir, formasyonlar taranır; her tespit grafik noktalarıyla kaydedilir.
3. Uyarı kuralı her hisse ve dilim için puan üretir; eşiği geçen, bekleme süresine takılmayan uyarı kaydedilir.
4. Uyarı panele (ekran) düşer; gerçek hesap uyarısı kullanıcının açtığı kanallara da gönderilir. Demo uyarıları yalnız ekranda.
5. Otomatik işlem (Demo ve 2. faz), her hesap için sabit sırayla: toplam sınır → günlük sınır → kâr koruma → stoplar → sat uyarıları → gün sonu → yeni alımlar.
6. Yeni alım yalnız 5 dakikalık AL uyarısıyla ve risk kapısından geçerse; emir önce kaydedilir, sonra gönderilir.
7. Her karar gerekçesiyle yazılır; panel birkaç saniye içinde gösterir (N-08, N-10).

## Durum ve kalıcılık

Tüm durum PostgreSQL'dedir: kullanıcılar, hesaplar, izleme listeleri, ayarlar, mumlar, formasyon eşleşmeleri, uyarılar ve
bildirim kayıtları, Demo oturumları, işlem günleri, emirler ve gerçekleşmeler, risk olayları, şifreli kimlikler. Kullanıcıya ve
hesaba ait her tabloda RLS vardır (`rules/database-rules.md`). Servis yeniden başlarsa günü kayıtlardan kurar; kapanmış mumlarla işlem yapmaz.

## Güvenlik sınırları

- Gerçek hesap (2. faz) varsayılan kapalı; açılması kullanıcı onayı ister.
- Aracı kurum, SMTP ve SMS anahtarları şifreli; şifreleme anahtarı veritabanı dışında (`rules/security-rules.md`).
- Uygulama kısıtlı veritabanı kullanıcısıyla bağlanır; yönetici kullanıcı RLS'yi aşar.
