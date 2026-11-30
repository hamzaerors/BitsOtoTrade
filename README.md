# BitsOtoTrade

Borsa İstanbul hisselerinde 5 dakika, 1 saat ve 1 gün dilimlerinde teknik analiz yapıp al/sat uyarısı veren,
grafik gösteren ve otomatik işlem kurallarını sanal parayla deneyen (Demo) uygulama. Yatırım tavsiyesi değildir.

- Analiz ve kararlar: BistBot Analiz Dokümanı (claude.ai) ve `ai-tools/strategy/bitsoto-platform/`
- Mimari ve proje kuralları: `ai-tools/rules/architecture-rules.md`
- İş planı: `ai-tools/projects/PRJ-0003-faz1-analiz-uyari-demo/README.md`

## Derleme ve test (Windows PowerShell)

```powershell
cd "C:\Özel Projeler\BitsOtoTrade"
dotnet build BitsOtoTrade.slnx
dotnet test BitsOtoTrade.slnx
```

Gereken: .NET 10 SDK ve PostgreSQL 17.

## Veritabanı kurulumu (bir kez)

Şifreleri kendiniz belirleyin; repoya ve dosyalara yazmayın.

```powershell
cd "C:\Özel Projeler\OtoTrade"
psql -U postgres -f src\BitsOtoTrade.Infrastructure\Veri\Kurulum\roller.sql
psql -U postgres -c "\password bitsoto_sahip"      # parolayı sorar
psql -U postgres -c "\password bitsoto_uygulama"
dotnet tool restore
$env:BITSOTO_DB = "Host=localhost;Database=bitsoto;Username=bitsoto_sahip;Password=<sahip şifresi>"
dotnet ef database update -p src\BitsOtoTrade.Infrastructure
```

Entegrasyon testlerini veritabanıyla çalıştırmak için (tanımlı değilse bu testler "Skipped" olarak raporlanır):

```powershell
$env:BITSOTO_TEST_DB = "Host=localhost;Database=bitsoto;Username=bitsoto_uygulama;Password=<uygulama şifresi>"
$env:BITSOTO_TEST_DB_SAHIP = $env:BITSOTO_DB
dotnet test BitsOtoTrade.slnx
```

## Projeler

| Proje | Görev |
|---|---|
| `src/BitsOtoTrade.Domain` | İş kuralları |
| `src/BitsOtoTrade.Analysis` | Göstergeler, formasyonlar, uyarı puanı |
| `src/BitsOtoTrade.Application` | Analiz döngüsü, işlem motoru, portlar |
| `src/BitsOtoTrade.Infrastructure` | PostgreSQL, RLS, sır kasası |
| `src/BitsOtoTrade.Adapters.*` | Simülasyon, bildirim, aracı kurum |
| `src/BitsOtoTrade.Contracts` | API sözleşmeleri |
| `src/BitsOtoTrade.Api` | REST `/api/v1` ve SignalR; web ve mobilin tek kapısı |
| `src/BitsOtoTrade.Worker` | Arka plan servisi |
| `src/BitsOtoTrade.Ui`, `src/BitsOtoTrade.Web` | Ortak bileşenler ve web istemcisi |
| `tests/` | Birim ve entegrasyon testleri |
