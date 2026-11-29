# Feature Ön Kontrol

Kod yazmaya başlamadan önce her madde "evet" olmalı ya da kullanıcıya sorulmalı.

| # | Kontrol | Nasıl |
|---|---|---|
| 1 | Task onaylı mı? | Defter satırında `T` işaretli ya da `DEV-*` dosyası `ready`/`active` ve kullanıcı onayı yazılı |
| 2 | Gereksinim bağlantısı var mı? | Task'ta G-/R-/N- numarası |
| 3 | Doğru dalda mıyım? | `git branch --show-current` → `is/<task-id>-<kısa-ad>`; `main` ise dal aç |
| 4 | Çalışma ağacı temiz mi? | `git status --short` boş; değilse kimin değişikliği olduğunu sor, dokunma |
| 5 | Etki sınıfı ne? | `product-write` / `runtime` / `deploy`; son ikisi için açık onay |
| 6 | Kırmızı çizgiye dokunuyor mu? | Canlı hesap, risk kuralı gevşetme, sır, RLS, `main`; dokunuyorsa dur ve sor |
| 7 | Hangi kural dosyaları geçerli? | `SKILL.md` koşullu kaynaklar listesi |
| 8 | Başlangıç test durumu | `dotnet test` çalıştır; başlangıçtaki başarısız testi kaydet (işe başlamadan önce kırık olanı sonradan sahiplenme) |
| 9 | Kabul ölçütü ve kanıt | Task'taki `D-Min`; yoksa yaz ve kullanıcıya göster |

Sonuç `.temp/feature-plans/<slug>/preflight.md` dosyasına yazılır (git dışı).
