---
source_paths:
  - ai-tools/rules/architecture-rules.md
  - ai-tools/rules/database-rules.md
  - ai-tools/rules/security-rules.md
owner: architect
last_verified_commit: eadfe12
last_verified_at: 2026-11-29
staleness_policy: update-when-source-path-changes
---

# Mimari Genel Bakış

**Durum: hedef tasarım.** Ürün kodu henüz yok; bu sayfa [BistBot Analiz Dokümanı](https://claude.ai/artifact/MABUA4WNUSUbJs8f1SCvTt)
"Önerilen mimari" bölümünü ve `rules/architecture-rules.md` kararlarını açıklar. Kod yazıldıkça
`source_paths` gerçek `src/` yollarıyla güncellenir ve bu satır kaldırılır.

## Ana fikir

Çekirdek kurallar (formasyonlar, risk, seans) hiçbir dış sisteme bağlı olmadan yazılır ve testlenir.
Piyasa verisi, aracı kurum, veritabanı ve saat değiştirilebilir adapterlardır. Motor (Worker) ve
web paneli ayrı programlardır; yalnız veritabanı üzerinden konuşur. Panel kapalıyken bot çalışmaya devam eder.

## Bileşenler

| Bileşen | Proje | Ne yapar | Neden ayrı |
|---|---|---|---|
| Domain | `BitsOtoTrade.Domain` | İşlem günü, risk kuralları, emir, hesap, seans takvimi | Dış bağımlılığı yok; en çok test burada |
| Formasyonlar | `BitsOtoTrade.Patterns` | Formasyon dedektörleri, güven puanı, grafik noktaları | Strateji değişse de risk çekirdeği değişmez |
| Uygulama | `BitsOtoTrade.Application` | Hesap işleyici (motor), çoklu hesap dağıtımı, portlar, `ISaat` | Adapterlar bu arayüzleri uygular |
| Altyapı | `BitsOtoTrade.Infrastructure` | EF Core + PostgreSQL depoları, hesap kapsamı (RLS), kimlik kasası | Veritabanı ayrıntısı çekirdeğe sızmaz |
| Demo adapterı | `BitsOtoTrade.Adapters.Simulation` | Sanal aracı kurum, yapay piyasa verisi | Canlıyla aynı arayüz; motor ayırt etmez |
| Kurum adapterı | `BitsOtoTrade.Adapters.<Kurum>` | Gerçek emir ve veri | Kurum seçilince (GAP-001) |
| Motor servisi | `BitsOtoTrade.Worker` | Seans saatinde her mum kapanınca motoru çalıştırır; yönetim komutları | 7/24 servis; panelden bağımsız |
| Web paneli | `BitsOtoTrade.Web` | İzleme, ayar, durdurma; login + 2FA | Okur ve ayar yazar; işlem yapmaz |

Referans izinleri ve yasaklar: `rules/architecture-rules.md`.

## Bir mumun yolculuğu

1. Piyasa verisi adapterı 5 dakikalık mum paketini verir; Worker mum kapanınca motora iletir.
2. Her hesabın işleyicisi: ilk mumda mutabakat ve işlem gününü hazırlama (ya da kayıttan devam).
3. Bakiye güncellenir; hedef ya da koruma tetiklendiyse her şey satılır, gün biter.
4. 17:50 sonrası pozisyonlar kapatılır.
5. Formasyonlar taranır, her tespit kaydedilir.
6. Açık pozisyonlarda stop ve satış formasyonu kontrol edilir.
7. Giriş kilidi yoksa al sinyalleri risk kapısından geçirilir; geçen için emir önce kaydedilir, sonra gönderilir.
8. Her karar risk olayı olarak yazılır; panel bunları birkaç saniye içinde gösterir.

## Durum ve kalıcılık

Tüm durum PostgreSQL'dedir: hesaplar, işlem günleri, emirler ve gerçekleşmeler, formasyon eşleşmeleri,
risk olayları, şifreli kimlikler. Hesaba ait her tabloda RLS vardır (`rules/database-rules.md`).
Worker yeniden başlarsa günü ve sanal hesabı kayıtlardan kurar; o ana kadar kapanmış mumları yalnız
grafik geçmişine yükler, onlarla işlem yapmaz.

## Güvenlik sınırları

- Canlı hesap varsayılan kapalı; açılması kullanıcı onayı ister.
- Kimlik şifreleme anahtarları veritabanı dışında, Windows'ta DPAPI ile korunur (`rules/security-rules.md`).
- Uygulama kısıtlı veritabanı kullanıcısıyla bağlanır; yönetici kullanıcı RLS'yi aşar.
