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

Gereken: .NET 10 SDK. PostgreSQL 17 T08'den itibaren gerekir.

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
