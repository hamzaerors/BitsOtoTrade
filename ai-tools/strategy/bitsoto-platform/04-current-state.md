---
source_paths:
  - ai-tools/knowledge/GAP-INVENTORY.md
owner: product-owner
last_verified_commit: b54d86e
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# Mevcut Durum (2026-11-29)

| Alan | Durum |
|---|---|
| Analiz dokümanı | Yazıldı; açık sorular yanıt bekliyor ([07](07-open-questions.md)) |
| Teknoloji kararı | .NET 10, PostgreSQL 17, Blazor (K-001) |
| Çalışma klasörü | `C:\Özel Projeler\BitsOtoTrade` (K-002) |
| ai-tools yapısı | Aşama 1–6 kuruldu (validator, testler, davranış senaryoları, pre-commit dahil); Aşama 7 kurulmayacak |
| Ürün kodu (`src/`, `tests/`) | Yok; ilk proje planıyla başlayacak |
| Veritabanı | Kullanıcının bilgisayarında PostgreSQL kurulumu bu projede henüz doğrulanmadı |
| Aracı kurum, veri kaynağı | Kurum ve API belli, ad/belge bekleniyor ([Q-001](07-open-questions.md)); Demo önce yapay veriyle (K-008) |
| Açık sorular | 10 sorudan 8'i karara bağlandı (K-006–K-013); açık: Q-001 (kısmen), Q-006, Q-011 |

Not: Bu proje sıfırdan başladı. Önceki "Bitsbot" denemesinin kodu bilinçli olarak kullanılmıyor; oradan yalnız gereksinimler analiz dokümanına taşındı.
