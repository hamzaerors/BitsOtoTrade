#!/usr/bin/env python3
"""Bilgi tabanı denetimi: üst veri, bağlantılar, INDEX rotaları ve tazelik.

Kullanım (repo kökünde):
  py -3 ai-tools/scripts/kb/kb-audit.py
  py -3 ai-tools/scripts/kb/kb-audit.py --strict   # uyarılar da hata sayılır
  py -3 ai-tools/scripts/kb/kb-audit.py --json

HATA (çıkış 1): üst veri yok/eksik, tarih biçimi yanlış, yer tutucu kalmış, kırık bağlantı,
INDEX'te olmayan Primary dosyası, tekrar eden Route ID.
UYARI: last_verified_commit git'te yok, source_paths hiçbir dosyayla eşleşmiyor,
kaynak last_verified_commit'ten sonra değişmiş (eskimiş olabilir).
"""
from __future__ import annotations

import argparse
import json
import re
import sys
from pathlib import Path

from kb_common import bilgi_dosyalari, bolum, eslesir, git, goreli, kimlik, konsolu_hazirla, oku, tablo, ust_veri

ZORUNLU = ("source_paths", "owner", "last_verified_commit", "last_verified_at", "staleness_policy")
ATLANAN_KLASORLER = {".git", "bin", "obj", ".vs", "node_modules", ".temp", "__pycache__", ".claude", ".agents"}


def repo_dosyalari(kok: Path) -> list[str]:
    kod, cikti = git(kok, "ls-files", "--cached", "--others", "--exclude-standard")
    if kod == 0 and cikti:
        return [s for s in cikti.splitlines() if s]
    return [goreli(p, kok) for p in kok.rglob("*") if p.is_file() and not (set(p.relative_to(kok).parts) & ATLANAN_KLASORLER)]


def _son_commit(kok: Path, yol: str) -> str | None:
    kod, cikti = git(kok, "log", "-1", "--format=%H", "--", yol)
    return cikti if kod == 0 and cikti else None


def _commit_edilmemis(kok: Path, yol: str) -> bool:
    kod, cikti = git(kok, "status", "--porcelain", "--", yol)
    return kod == 0 and bool(cikti)


def _daha_yeni(kok: Path, a: str, b: str | None) -> str:
    if b is None:
        return a
    kod, _ = git(kok, "merge-base", "--is-ancestor", a, b)
    return b if kod == 0 else a


def denetle(kok: Path) -> tuple[list[str], list[str], int]:
    hatalar: list[str] = []
    uyarilar: list[str] = []
    dosyalar = repo_dosyalari(kok)
    bilgi = bilgi_dosyalari(kok)

    for dosya in bilgi:
        yol = goreli(dosya, kok)
        metin = oku(dosya)
        uv = ust_veri(metin)
        if uv is None:
            hatalar.append(f"{yol}: üst veri (--- ... ---) yok")
            continue

        gerekli = ZORUNLU + (("module",) if "/knowledge/modules/" in f"/{yol}" else ())
        for alan in gerekli:
            if not uv.get(alan):
                hatalar.append(f"{yol}: '{alan}' alanı eksik ya da boş")
        for alan, deger in uv.items():
            for d in deger if isinstance(deger, list) else [deger]:
                if re.search(r"<[^>]+>", str(d)):
                    hatalar.append(f"{yol}: '{alan}' yer tutucu içeriyor: {d}")
        tarih = str(uv.get("last_verified_at", ""))
        if tarih and not re.fullmatch(r"\d{4}-\d{2}-\d{2}", tarih):
            hatalar.append(f"{yol}: last_verified_at YYYY-AA-GG olmalı: {tarih}")

        desenler = [str(d) for d in (uv.get("source_paths") or [])] if isinstance(uv.get("source_paths"), list) else [str(uv.get("source_paths"))]
        kaynaklar = sorted({f for f in dosyalar for d in desenler if eslesir(f, d)})
        for d in desenler:
            if not any(eslesir(f, d) for f in dosyalar):
                uyarilar.append(f"{yol}: source_paths deseni hiçbir dosyayla eşleşmiyor: {d}")

        commit = str(uv.get("last_verified_commit", ""))
        if commit and not re.search(r"<[^>]+>", commit):
            kod, _ = git(kok, "cat-file", "-e", f"{commit}^{{commit}}")
            if kod != 0:
                uyarilar.append(f"{yol}: last_verified_commit git'te bulunamadı: {commit}")
            elif kaynaklar and not _commit_edilmemis(kok, yol):
                # Sayfa kaynağıyla aynı işte güncellendiyse eskimiş sayılmaz: karşılaştırma tabanı,
                # last_verified_commit ile sayfanın kendi son commit'inden hangisi daha yeniyse odur.
                taban = _daha_yeni(kok, commit, _son_commit(kok, yol))
                # Çalışma ağacıyla karşılaştırılır: commit edilmemiş (pre-commit'te sahnedeki) kaynak değişikliği de görünür.
                kod, cikti = git(kok, "diff", "--name-only", taban, "--", *kaynaklar)
                degisen = [s for s in cikti.splitlines() if s and s != yol] if kod == 0 else []
                if degisen:
                    uyarilar.append(f"{yol}: kaynak, sayfanın son doğrulamasından ({taban[:7]}) sonra değişti; eskimiş olabilir: {', '.join(degisen)}")

        for hedef in re.findall(r"\]\(([^)#\s]+)(?:#[^)]*)?\)", metin):
            if hedef.startswith(("http://", "https://", "mailto:")):
                continue
            if not (dosya.parent / hedef).exists():
                hatalar.append(f"{yol}: kırık bağlantı -> {hedef}")

        if dosya.name == "INDEX.md":
            rota = bolum(metin, "Routing")
            if rota is None:
                hatalar.append(f"{yol}: '## Routing' bölümü yok")
                continue
            basliklar, satirlar = tablo(rota)
            if "Primary" not in basliklar:
                hatalar.append(f"{yol}: Routing tablosunda 'Primary' sütunu yok")
                continue
            p = basliklar.index("Primary")
            gorulen: set[str] = set()
            for s in satirlar:
                rid = kimlik(s[0])
                if rid in gorulen:
                    hatalar.append(f"{yol}: tekrar eden Route ID: {rid}")
                gorulen.add(rid)
                for hedef in re.findall(r"`([^`]+)`", s[p] if p < len(s) else ""):
                    if not (dosya.parent / hedef).exists():
                        hatalar.append(f"{yol}: '{rid}' rotasının Primary dosyası yok: {hedef}")
    return hatalar, uyarilar, len(bilgi)


def main(argv: list[str] | None = None) -> int:
    konsolu_hazirla()
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    ap.add_argument("--base", default=".", help="Repo kökü")
    ap.add_argument("--strict", action="store_true")
    ap.add_argument("--json", action="store_true")
    a = ap.parse_args(argv)

    hatalar, uyarilar, sayi = denetle(Path(a.base))
    if a.json:
        print(json.dumps({"files": sayi, "errors": hatalar, "warnings": uyarilar}, ensure_ascii=False, indent=1))
    else:
        for h in hatalar:
            print(f"HATA  {h}")
        for u in uyarilar:
            print(f"UYARI {u}")
        print(f"{sayi} bilgi dosyası denetlendi: {len(hatalar)} hata, {len(uyarilar)} uyarı.")
    return 1 if hatalar or (a.strict and uyarilar) else 0


if __name__ == "__main__":
    sys.exit(main())
