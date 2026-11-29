---
source_paths:
  - ai-tools/AGENTS.md
  - Directory.Build.props
id: BITSOTO-RULE-DEVELOPMENT
scope:
  - src/**
  - tests/**
applies_to:
  - backend
  - frontend
  - test
severity: Kritik
owner: backend-specialist
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Development Rules

## Zorunlu Kurallar

- Hedef çatı `net10.0`; `Directory.Build.props` içinde `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`.
- Para, fiyat, oran ve adet hesabı `decimal` (fiyat/tutar) ya da `long` (adet) ile yapılır; `double`/`float` yalnız istatistik ve rastgele üretimde, sonuç `decimal`e yuvarlanarak.
- Alan (domain) kavramları Türkçe adlandırılır (`IslemGunu`, `KorumaCizgisi`, `Emir`); .NET ve kütüphane kavramları kendi adıyla kalır (`DbContext`, `BackgroundService`).
- NuGet paketleri kesin sürümle eklenir (`Version="10.0.15"`); `*` ya da aralık kullanılmaz.
- Domain ve Application kodunda `DateTime.Now`, `DateTime.UtcNow`, `Task.Delay` doğrudan kullanılmaz; zaman `ISaat` üzerinden alınır.
- Her async metot `CancellationToken` alır ve aşağı iletir; `.Result`, `.Wait()` ve `GetAwaiter().GetResult()` yalnız senkron dönen bir `Task` için kullanılır.
- Log yapılandırılmış mesaj şablonuyla yazılır (`log.LogInformation("{Hesap} ...", ad)`); string birleştirme yok. Sır, API anahtarı ve bağlantı dizesi loglanmaz.
- Yakalanan istisna yutulmaz: ya loglanıp risk olayına yazılır ya da yeniden fırlatılır. `catch (Exception) { }` yasaktır.
- Yorumlar "neden"i anlatır; kodu tekrar eden yorum yazılmaz. Yorum ve kullanıcı metni Türkçe.
- Komut satırı ve betik örnekleri Windows PowerShell'de çalışır biçimde yazılır.

## Denetim

- `dotnet build` uyarısız geçer (TreatWarningsAsErrors).
- `Directory.Build.props` ve `*.csproj` içinde `Version="` olmayan ya da `*` içeren `PackageReference` aranır.
- `src/**/Domain/**` ve `src/**/Application/**` içinde `DateTime.Now|DateTime.UtcNow|Task.Delay` aranır; `ISaat` uygulamaları hariç.
- `catch (Exception)` sonrası boş blok aranır.

## İhlal Davranışı

- Derleme uyarısı, sürümsüz paket ve boş `catch`: teslim bloklanır.
- İsimlendirme ve yorum: `Uyarı`, düzeltilir ya da gerekçe yazılır.
