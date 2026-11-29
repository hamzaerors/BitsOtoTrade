#!/usr/bin/env python3
"""Değişen kaynak dosyalarından etkilenen bilgi tabanı dosyalarını listeler.

Eşleştirme sözleşmesi: her bilgi dosyasının üst verisindeki `source_paths` desenleri.
Değişen dosyalar (varsayılan): iş dalının main'den ayrıldığı noktadan bu yana commit'ler +
commit edilmemiş (staged, unstaged, takip edilmeyen) değişiklikler. main üzerindeyken yalnız
commit edilmemiş değişiklikler.

Kullanım (repo kökünde):
  py -3 ai-tools/scripts/kb/kb-impact.py
  py -3 ai-tools/scripts/kb/kb-impact.py --ref 16cb579
  py -3 ai-tools/scripts/kb/kb-impact.py --files src/BitsOtoTrade.Domain/Risk/RiskKapisi.cs --json
  py -3 ai-tools/scripts/kb/kb-impact.py --strict   # çözülmemiş etki varsa çıkış 1

Her etkilenen dosya için kapanışta sonuç yazılır: updated / not-required (kanıtlı) / blocked
(bkz. ai-tools/rules/knowledge-rules.md).
"""
from __future__ import annotations

import argparse
import json
import sys
from pathlib import Path

from kb_common import bilgi_dosyalari, eslesir, git, goreli, konsolu_hazirla, oku, ust_veri


def degisen_dosyalar(kok: Path, ref: str | None) -> tuple[list[str], str]:
    _, dal = git(kok, "branch", "--show-current")
    if ref is None:
        if dal and dal != "main":
            kod, taban = git(kok, "merge-base", "main", "HEAD")
            ref = taban if kod == 0 else None
    dosyalar: set[str] = set()
    aciklama = "commit edilmemiş değişiklikler"
    if ref:
        kod, cikti = git(kok, "diff", "--name-only", f"{ref}..HEAD")
        if kod != 0:
            raise SystemExit(f"HATA: git diff {ref}..HEAD çalışmadı: {cikti}")
        dosyalar.update(cikti.splitlines())
        aciklama = f"{ref[:10]}..HEAD + commit edilmemiş değişiklikler"
    for argumanlar in (("diff", "--name-only"), ("diff", "--name-only", "--cached"),
                       ("ls-files", "--others", "--exclude-standard")):
        kod, cikti = git(kok, *argumanlar)
        if kod == 0:
            dosyalar.update(cikti.splitlines())
    return sorted(d for d in dosyalar if d.strip()), aciklama


def etki(kok: Path, degisenler: list[str]) -> list[dict[str, object]]:
    sonuc = []
    for dosya in bilgi_dosyalari(kok):
        uv = ust_veri(oku(dosya)) or {}
        desenler = uv.get("source_paths") or []
        if not isinstance(desenler, list):
            desenler = [desenler]
        yol = goreli(dosya, kok)
        eslesen = sorted({d for d in degisenler for desen in desenler if d != yol and eslesir(d, str(desen))})
        if eslesen:
            sonuc.append({
                "knowledge_file": yol,
                "matched_sources": eslesen,
                "status": "updated-in-change" if yol in degisenler else "unresolved",
            })
    return sonuc


def main(argv: list[str] | None = None) -> int:
    konsolu_hazirla()
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--base", default=".", help="Repo kökü")
    ap.add_argument("--ref", help="Karşılaştırma tabanı (commit/dal). Verilmezse main ile ayrılma noktası.")
    ap.add_argument("--files", nargs="+", help="Değişen dosyaları git yerine elle ver")
    ap.add_argument("--json", action="store_true")
    ap.add_argument("--strict", action="store_true", help="Çözülmemiş etki varsa çıkış kodu 1")
    a = ap.parse_args(argv)

    kok = Path(a.base)
    if a.files:
        degisenler, aciklama = sorted(f.replace("\\", "/") for f in a.files), "elle verilen dosyalar"
    else:
        degisenler, aciklama = degisen_dosyalar(kok, a.ref)
    sonuc = etki(kok, degisenler)
    cozulmemis = [s for s in sonuc if s["status"] == "unresolved"]

    if a.json:
        print(json.dumps({"scope": aciklama, "changed": degisenler, "impacts": sonuc}, ensure_ascii=False, indent=1))
    else:
        print(f"Kapsam: {aciklama} · {len(degisenler)} değişen dosya")
        if not sonuc:
            print("Etkilenen bilgi dosyası yok.")
        for s in sonuc:
            isaret = "güncellendi" if s["status"] == "updated-in-change" else "ÇÖZÜLMEDİ"
            print(f"[{isaret}] {s['knowledge_file']}  <=  {', '.join(s['matched_sources'])}")
        if cozulmemis:
            print(f"\n{len(cozulmemis)} dosya için sonuç yazılmalı: updated / not-required (kanıtlı) / blocked.")
    return 1 if a.strict and cozulmemis else 0


if __name__ == "__main__":
    sys.exit(main())
