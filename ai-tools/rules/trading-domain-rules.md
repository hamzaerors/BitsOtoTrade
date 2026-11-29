---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/strategy/bitsoto-platform/05-capability-map.md
id: BITSOTO-RULE-TRADING-DOMAIN
scope:
  - src/BitsOtoTrade.Domain/**
  - src/BitsOtoTrade.Patterns/**
  - src/BitsOtoTrade.Application/**
  - src/BitsOtoTrade.Adapters.*/**
applies_to:
  - trading
  - backend
severity: Kritik
owner: trading-domain-specialist
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Trading Domain Rules

Kaynak: BistBot Analiz Dokümanı (G-01–G-17, R-01–R-10) ve kararlar (`strategy/bitsoto-platform/07-open-questions.md`). Risk varsayılanları kullanıcı tarafından onaylandı (K-006); yine de kodda sabit değer olarak gömülmez, hesap başına ayar olarak durur.

## Zorunlu Kurallar

- Bot yalnız alım yönlü pozisyon açar. Satış yönlü formasyon yalnız açık pozisyonu kapatır; açığa satış yoktur.
- Hiçbir alım emri risk kapısından (`RiskKapisi`) geçmeden verilmez. Her risk kuralı (R-01–R-09) ayrı bir sınıftır ve ret gerekçesi döner.
- Risk kapısının reddettiği her sinyal, gerekçesiyle risk olayı olarak kaydedilir.
- Günlük hedef (R-02) ya da koruma çizgisi (R-03) tetiklenince tüm pozisyonlar satılır ve o gün yeni alım yapılmaz.
- Koruma çizgisi yalnız yukarı hareket eder (R-05); aşağı çeken kod yasaktır.
- Pozisyon büyüklüğü, tüm açık pozisyonlar aynı anda stop olsa bile koruma çizgisi aşılmayacak şekilde hesaplanır (R-04).
- Karar yalnız mum kapanınca verilir (G-04). Seans: 10:00–18:00, 17:30 sonrası yeni alım yok, 17:50'de kapatma, gece pozisyon yok (G-05). Saatler Borsa İstanbul yerel saatidir.
- Her emir göndermeden önce benzersiz istemci emir kimliğiyle kaydedilir; aynı kimlik ikinci kez gönderilmez (G-07).
- Her alım emri tetikleyen formasyon kaydının kimliğini taşır (G-03); her formasyon tespiti emre dönüşmese de kaydedilir (G-02).
- Açılışta mutabakat yapılır; fark ya da sonucu bilinmeyen emir varsa yeni alım kilitlenir, satış ve koruma çalışır (G-11).
- Yeniden başlatmada gün durumu kayıttan devam eder; geçmiş mumlarla emir verilmez (R-10, N-01).
- Emin olunamayan her durumda (veri yok, bağlantı kopuk, hesap okunamadı) yeni alım yapılmaz.
- Risk varsayılanlarını değiştirmek ya da bir kuralı devre dışı bırakmak kullanıcı onayı ister (kırmızı çizgi 2).

## Denetim

- Her R kuralı için en az bir başarılı ve bir reddedilen senaryo testi vardır (`testing-rules.md`).
- `EmirVer`/`GonderAsync` çağrılarının risk kapısı sonucundan sonra geldiği kod incelemesinde kontrol edilir.
- `KorumaCizgisi` atamalarının yalnız büyüten koşulda yapıldığı aranır.
- Uçtan uca gün testi: koruma çizgisi aşılmaz (tolerans: bir mumluk sarkma, ölçülerek raporlanır).

## İhlal Davranışı

- Risk kapısını atlayan emir yolu, aşağı inen koruma çizgisi, kayıtsız emir: teslim bloklanır.
