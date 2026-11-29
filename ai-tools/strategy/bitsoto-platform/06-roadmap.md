---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: b54d86e
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Yol Haritası

**Taslak; kullanıcı onayı bekliyor.** Tarih verilmedi: her aşama bir öncekinin "bitti" ölçütü karşılanınca başlar. Aşamalar `projects/PRJ-*` defterlerine dönüşür.

| Aşama | İçerik | Bağlı gereksinimler | Bitti ölçütü | Engel |
|---|---|---|---|---|
| 0 | ai-tools kurulumu (Aşama 1–6) | — | Validator ve testler geçer | — |
| 1 | Çözüm iskeleti, Domain: işlem günü, risk kuralları, risk kapısı, seans takvimi | R-01–R-08, G-05, G-06 | Her R kuralı için olumlu + olumsuz test | — (K-006) |
| 2 | Formasyon dedektörleri (11 formasyon, K-009) | G-01, G-02 | Her formasyon için bulur + bulmaz testi | — |
| 3 | Motor: hesap işleyici, emir yaşam döngüsü, mutabakat, çok hesap | G-03, G-04, G-07, G-08, G-11, G-12 | Sanal saatli tam gün testi, koruma çizgisi aşılmaz | — |
| 4 | Demo adapterı: sanal aracı kurum, yapay veri | G-09 | Demo gün testi | — |
| 5 | Kalıcılık: PostgreSQL, RLS, kimlik kasası, yeniden başlatma | R-10, N-01, N-03, N-04 | Yalıtım ve yeniden başlatma testleri | — |
| 6 | Worker: seans saatinde çalışma, yönetim komutları, servis kurulumu | N-02, N-07, N-11 | Bir gün gerçek saatte Demo | Çalışma yeri Q-006 (yalnız kurulum adımı) |
| 7 | Web paneli + login/2FA | G-13, G-14, G-15, N-05 | Panel Worker'ın verisini canlı gösterir | — |
| 8 | Gerçek veriyle Demo (aracı kurum veri akışı), eşik ayarı, backtest | G-16 | Gerçek veriyle 20 işlem günü Demo, sıfır koruma ihlali (K-012) | Q-001 (ad ve belge) |
| 9 | Aracı kurum emir adapterı ve canlıya geçiş | G-10, R-09 | K-012 ölçütü + kullanıcı onayı | Q-001 |
| — | E-posta bildirimi (K-011) | G-17 | Hedef, koruma, hata ve mutabakat olaylarında e-posta | — (6. aşamadan sonra herhangi bir zaman) |
