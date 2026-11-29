---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/.gitignore
id: BITSOTO-RULE-SECURITY
scope:
  - src/**
  - ai-tools/.secrets/**
applies_to:
  - security
  - backend
  - frontend
severity: Kritik
owner: security-specialist
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Security Rules

## Zorunlu Kurallar

- Gerçek sır (API anahtarı, şifre, bağlantı dizesi, 2FA anahtarı) repoya, log'a, test verisine, task dosyasına ya da sohbete yazılmaz.
- Bağlantı dizesi `dotnet user-secrets` (geliştirme) ya da ortam değişkeni (servis) ile verilir; `appsettings*.json` içinde şifre bulunmaz.
- Aracı kurum kimlikleri veritabanında yalnız şifreli saklanır (.NET Data Protection); şifreleme anahtarları veritabanında değil, ayrı klasörde ve Windows'ta DPAPI ile korunur.
- Şifreleme hesap kimliğine bağlıdır: bir hesabın şifreli verisi başka hesabın satırında çözülemez.
- Kimlik nesnelerinin `ToString()`'i sırları maskeler; hata mesajı sır ya da şifreli veri içermez.
- API ve web istemcisi giriş ister; internete açılmadan önce HTTPS ve iki adımlı doğrulama zorunludur (G-17, N-05). Mobil istemci kısa ömürlü erişim belirteci + yenileme belirteci kullanır; belirteç log'a yazılmaz.
- Canlı hesabı açma, canlı emir yolunu değiştirme ve kimlik kasası işlemleri her seferinde kullanıcı onayı ister.
- Yeni NuGet paketi eklenmeden önce kaynağı (nuget.org, bilinen yayıncı) ve sürümü kontrol edilir.

## Denetim

- Commit öncesi kırmızı çizgi taraması: `password=`, `Password=`, `apikey`, `secret`, `BEGIN PRIVATE KEY` desenleri aranır (`git-hooks/pre-commit`, Aşama 6).
- `appsettings*.json` içinde `Password` anahtarı aranır.
- Kasa testleri: veritabanında düz metin yok, kopyalanan şifreli veri çözülmez, anahtar klasörü olmadan çözülmez, `ToString()` maskeli.

## İhlal Davranışı

- Repoda ya da log'da sır: teslim bloklanır; sır sızdıysa değiştirilmesi için kullanıcıya hemen bildirilir.
