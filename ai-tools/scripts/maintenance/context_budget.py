#!/usr/bin/env python3
"""Bağlam bütçesi gerileme denetimi.

Her istekte okunan dosyaların (kök AGENTS.md, CLAUDE.md, ai-tools/AGENTS.md) ve her skill
seçildiğinde eklenen SKILL.md'nin karakter sayısını referans değerle karşılaştırır.
Gerçek token ölçümü değildir; büyümeyi yakalayan bir göstergedir.

Kullanım (repo kökünde):
  py -3 -B ai-tools/scripts/maintenance/context_budget.py .
  py -3 -B ai-tools/scripts/maintenance/context_budget.py . --update-baseline   # yalnız bilinçli inceleme sonrası

Çıkış: 0 referans içinde · 1 gerileme (artış) ya da referans yok.
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

HER_ISTEKTE = ["AGENTS.md", "CLAUDE.md", "ai-tools/AGENTS.md"]
REFERANS = "ai-tools/scripts/maintenance/baselines/context_budget.json"


def olc(kok: Path) -> dict[str, object]:
    def boy(p: Path) -> int:
        return len(p.read_text(encoding="utf-8-sig")) if p.is_file() else 0

    her = {f: boy(kok / f) for f in HER_ISTEKTE}
    temel = sum(her.values())
    skiller = {p.parent.name: temel + boy(p) for p in sorted((kok / "ai-tools/skills").glob("*/SKILL.md"))}
    return {"always_loaded": her, "always_total": temel, "per_skill_total": skiller}


def karsilastir(olcum: dict, referans: dict) -> list[str]:
    gerileme = []
    if olcum["always_total"] > referans["always_total"]:
        gerileme.append(f"her istekte okunan toplam: {referans['always_total']} → {olcum['always_total']} karakter")
    for ad, deger in olcum["per_skill_total"].items():
        eski = referans.get("per_skill_total", {}).get(ad)
        if eski is None:
            gerileme.append(f"{ad}: referansta yok (yeni skill → bilinçli inceleme sonrası --update-baseline)")
        elif deger > eski:
            gerileme.append(f"{ad}: {eski} → {deger} karakter")
    return gerileme


def main(argv: list[str] | None = None) -> int:
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("base", nargs="?", default=".")
    ap.add_argument("--update-baseline", action="store_true")
    a = ap.parse_args(argv)
    kok = Path(a.base)
    olcum = olc(kok)
    ref_yolu = kok / REFERANS

    if a.update_baseline:
        ref_yolu.parent.mkdir(parents=True, exist_ok=True)
        ref_yolu.write_text(json.dumps(olcum, ensure_ascii=False, indent=1) + "\n", encoding="utf-8")
        print(f"Referans yazıldı: {REFERANS} (her istekte {olcum['always_total']} karakter)")
        return 0
    if not ref_yolu.is_file():
        print(f"HATA: referans yok: {REFERANS}. İlk kez: --update-baseline")
        return 1

    gerileme = karsilastir(olcum, json.loads(ref_yolu.read_text(encoding="utf-8")))
    for g in gerileme:
        print(f"GERİLEME {g}")
    print(f"Her istekte okunan: {olcum['always_total']} karakter; en büyük skill yolu: "
          f"{max(olcum['per_skill_total'].values(), default=0)} karakter. {'Referans içinde.' if not gerileme else ''}")
    return 1 if gerileme else 0


if __name__ == "__main__":
    sys.exit(main())
