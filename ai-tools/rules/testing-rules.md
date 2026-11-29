---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/rules/trading-domain-rules.md
id: BITSOTO-RULE-TESTING
scope:
  - tests/**
applies_to:
  - test
severity: Kritik
owner: test-engineer
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Testing Rules

## Zorunlu Kurallar

- Test çatısı xUnit. Birim testleri `tests/BitsOtoTrade.UnitTests`, veritabanı ve uçtan uca testler `tests/BitsOtoTrade.IntegrationTests`.
- Her risk kuralı (R-01–R-10) için en az bir "geçer" ve bir "reddeder/tetiklenir" testi vardır.
- Her formasyon dedektörü için en az bir "bulur" ve bir "bulmaz" testi vardır.
- Zaman ve piyasa verisi dışarıdan verilir (sanal saat, kararlı tohumlu yapay veri); test gerçek saati beklemez.
- Entegrasyon testleri gerçek PostgreSQL'de çalışır, rastgele hesap kimliği kullanır ve kendi satırlarını siler; kullanıcının gerçek hesaplarına yazmaz.
- Bağlantı yoksa entegrasyon testleri atlanır ve atlanan sayı açıkça raporlanır; atlama "geçti" diye bildirilmez.
- Kritik güvenlik testi (RLS, kasa, risk kapısı) bir kez kuralı kapatarak denenir: test kırılmıyorsa test geçersizdir.
- Test devre dışı bırakılarak, silinerek ya da beklenen değer gevşetilerek yeşil yapılmaz.
- Sonuç bildirilirken toplam, geçen, başarısız ve atlanan sayılar yazılır.

## Denetim

- `dotnet test` çıktısında başarısız ve atlanan sayısı okunur.
- R-kuralı ve formasyon başına test sayısı `bitsoto-verify` kontrol listesinde sayılır.
- Diff'te `[Fact(Skip`, `[Theory(Skip`, silinen test metodu aranır.

## İhlal Davranışı

- Başarısız test, gerekçesiz atlanan test ya da gevşetilen beklenti: teslim bloklanır.
