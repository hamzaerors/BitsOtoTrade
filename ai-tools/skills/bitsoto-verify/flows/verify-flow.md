# Verify Flow

1. **Kapsam:** `git branch --show-current` (main değil), taban (`git merge-base main HEAD`), değişen dosyalar (`git diff --name-only <taban>..HEAD`).
2. **Temizlik:** `git status --short` boş; `git diff --check <taban>..HEAD` temiz.
3. **Build:** `dotnet build` uyarısız.
4. **Test:** `dotnet test`; toplam, geçen, başarısız, atlanan sayıları. Atlanan entegrasyon testi varsa nedeni (bağlantı yok mu).
5. **Kural kontrolleri:** değişen alanın kural dosyalarındaki `Denetim` maddeleri (ör. RLS policy araması, sürümsüz paket, `DateTime.Now`, boş catch, sır deseni).
6. **Kapsam kontrolleri:** değişen her R-kuralı ve formasyon için olumlu + olumsuz test var mı; kritik testler kural kapatılarak denendi mi (feature makbuz notu).
7. **Bilgi tabanı etkisi:** `py -3 ai-tools/scripts/kb/kb-impact.py`; çözülmemiş etki yok.
8. **İnceleme:** kod diff'i varsa `bitsoto-code-review` bulguları; `Kritik` bulgu teslimi bloklar.
9. **Makbuz ve karar:** `references/verify-receipt.md` şemasıyla yaz; kararı bildir.
