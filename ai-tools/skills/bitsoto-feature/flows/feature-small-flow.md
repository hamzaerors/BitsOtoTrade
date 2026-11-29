# Feature Small Flow

1. **Ön kontrol:** `references/preflight-checklist.md` tümü.
2. **Test önce:** Değişecek davranış için önce başarısız olan testi yaz (hata düzeltmesinde hatayı yeniden üreten test).
3. **Uygula:** En küçük değişiklik. Katman sınırları `architecture-rules.md`.
4. **Test:** `dotnet test`; yeni test geçiyor, eski testler bozulmadı. Sayıları kaydet.
5. **Bilgi tabanı etkisi:** `py -3 ai-tools/scripts/kb/kb-impact.py`; her etkilenen dosya `updated`/`not-required`/`blocked`. Yazım gerekiyorsa `bitsoto-kb-writer` akışı.
6. **Kapanış:** `dotnet build` uyarısız, `git diff --check`, commit `<task-id>: <özet>`.
7. **Defter:** `K` ve `D` kutuları kanıtla (komut + sonuç); kapanış `closure=retained(birleştirme onayı bekliyor)`.
8. **Bildir:** değişen dosyalar, test özeti, commit SHA. Bulut oturumundaysan `delivery-flow.md`.
