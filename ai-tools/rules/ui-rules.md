---
source_paths:
  - ai-tools/AGENTS.md
  - ai-tools/rules/architecture-rules.md
id: BITSOTO-RULE-UI
scope:
  - src/BitsOtoTrade.Web/**
  - src/BitsOtoTrade.Ui/**
  - src/BitsOtoTrade.Mobile/**
applies_to:
  - frontend
severity: Uyarı
owner: frontend-specialist
last_verified_commit: 16cb579
last_verified_at: 2026-11-29
staleness_policy: reverify-on-authority-or-source-change
---

# UI Rules

## Zorunlu Kurallar

- Arayüz Blazor Server + MudBlazor; grafikler TradingView Lightweight Charts.
- Veri kaynağı yapay ya da demo ise her sayfanın üst çubuğunda görünür bir "DEMO · yapay veri" etiketi bulunur (kırmızı çizgi 7). `Kritik`
- Canlı hesap, Demo hesaptan renk ve etiketle açıkça ayrılır. `Kritik`
- Para birimi `tr-TR` biçimiyle ve `₺` ile gösterilir; kâr yeşil, zarar kırmızı, renk tek başına anlam taşımaz (işaret de yazılır).
- Hesabı durdurma, kilidi kaldırma, risk ayarı değiştirme gibi işlemler onay penceresi ister.
- Sayfa iş kuralı hesaplamaz; veriyi bir veri kaynağı soyutlamasından okur.
- Sayfa en az 360 px genişlikte (telefon) yatay kaydırmasız kullanılabilir.
- Uzun süren işlem sırasında yükleniyor durumu, hata durumunda anlaşılır Türkçe mesaj gösterilir; ham istisna metni gösterilmez.

## Denetim

- Ana sayfalar 360 px ve 1400 px genişlikte ekran görüntüsüyle kontrol edilir.
- Razor dosyalarında risk/bakiye hesaplaması yapan kod aranır.

## İhlal Davranışı

- `Kritik` işaretli maddeler teslimi bloklar; diğerleri `Uyarı`.
