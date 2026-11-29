---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: b54d86e
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Yol Haritası

**Taslak; kullanıcı onayı bekliyor.** Kapsam değişikliğine (K-014) göre yeniden düzenlendi. Tarih yok: her aşama bir öncekinin "bitti" ölçütü karşılanınca başlar. Aşamalar `projects/PRJ-*` defterlerine dönüşür.

| Aşama | İçerik | Bağlı gereksinimler | Bitti ölçütü | Engel |
|---|---|---|---|---|
| 0 | ai-tools kurulumu ve analiz/teknik analiz | — | Analiz ve teknik analiz onaylı | — |
| 1 | Çekirdek: mum modeli, 3 zaman dilimi, göstergeler (EMA, RSI, MACD, hacim, ATR) | G-02, G-03 | Her gösterge bilinen değerlerle testli | — |
| 2 | Formasyon dedektörleri (11) | G-04 | Her formasyon için bulur + bulmaz testi | — |
| 3 | Uyarı motoru: puanlama, geçerlilik, tekrar engeli, genel durum özeti | G-05, G-06 | Uyarı kuralı senaryo testleriyle | Q-013 |
| 4 | Kalıcılık: PostgreSQL, kullanıcı/hesap/izleme listesi, yalıtım | G-01, N-01, N-06 | Yalıtım ve yeniden başlatma testleri | — |
| 5 | Web paneli: izleme listesi, uyarılar, grafikler (3 dilim) | G-01, G-08 | Panel uyarıları canlı gösterir | — |
| 6 | Bildirim: tarayıcı bildirimi, e-posta, SMS | G-07, N-07 | Kanal başına test; tekrar engeli | SMS için Q-012 |
| 7 | Demo: sanal hesap, risk kuralları (R-01–R-15), hisse bazında işlem takibi | G-09–G-12, G-16 | Sanal saatli tam gün testi; sınırlar aşılmaz | Q-013 |
| 8 | Gerçek veri adapterı ve uyarı başarısı raporu | G-18, G-19 | Gerçek veriyle uyarılar ve Demo; 20 işlem günü, sıfır ihlal | Q-001 |
| 9 | 2. faz: aracı kurum emir adapterı, mutabakat, canlıya geçiş | G-13–G-15 | K-012 ölçütü + kullanıcı onayı | Q-001 |
