# Feature Full Flow

Birden çok katman, migration, risk kuralı, emir yolu, RLS ya da kimlik kasası.

1. **Ön kontrol:** tümü; ayrıca `rules/trading-domain-rules.md`, `database-rules.md`, `security-rules.md` içinden ilgili olanlar.
2. **Tasarım notu:** `.temp/feature-plans/<slug>/design.md`: değişecek projeler, yeni port/adapter, migration adı, test listesi, geri alma yolu. Kırmızı çizgiye yakınsa kullanıcıya göster ve onay al.
3. **Test önce:** Her etkilenen R-kuralı ve formasyon için olumlu + olumsuz test; RLS değişikliğinde yalıtım testleri.
4. **Uygula, katman katman:** Domain → Analysis → Application → Infrastructure/adapter → Api/Worker → Contracts/Ui/Web. Her katmandan sonra `dotnet build`.
5. **Migration:** `dotnet ef migrations add <Ad> --project src/BitsOtoTrade.Infrastructure`; yeni hesap tablosu varsa aynı migration'da RLS SQL'i.
6. **Kritik test doğrulaması:** Risk kapısı, RLS ya da kasa testi için kuralı bir kez geçici kapatıp testin kırıldığını gör, sonra geri al (`testing-rules.md`).
7. **Uçtan uca:** Sanal saatli tam gün testi; koruma çizgisi sarkması ölçülür ve raporlanır.
8. **Bilgi tabanı:** `kb-impact.py`; modül sayfaları aynı işte güncellenir.
9. **Kapanış:** small akışının 6–8. adımları; `bitsoto-verify` ile doğrulama makbuzu zorunlu.
