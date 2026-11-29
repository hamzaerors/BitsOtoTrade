#!/usr/bin/env python3
"""Geçici ve yerel dosyaların commit'e girmesini engeller.

Kullanım (repo kökünde):
  py -3 -B ai-tools/scripts/maintenance/check_transient_artifacts.py --staged
  py -3 -B ai-tools/scripts/maintenance/check_transient_artifacts.py --files ai-tools/.temp/x.json
Çıkış 1: en az bir yasak dosya.
"""
from __future__ import annotations

import argparse
import subprocess
import sys
from pathlib import Path

sys.path.insert(0, str(Path(__file__).resolve().parents[1] / "kb"))
from kb_common import eslesir  # noqa: E402

YASAK = [
    ("ai-tools/.temp/**", "geçici çalışma alanı"),
    ("**/bin/**", "derleme çıktısı"),
    ("**/obj/**", "derleme çıktısı"),
    (".vs/**", "Visual Studio yerel ayarı"),
    ("**/*.user", "IDE kullanıcı ayarı"),
    ("**/__pycache__/**", "Python önbelleği"),
    ("**/*.patch", "teslim yaması (repoya değil, git am ile uygulanır)"),
    ("**/*.zip", "arşiv"),
    ("**/.env", "yerel ortam/sır dosyası"),
    ("**/appsettings.*.local.json", "yerel ayar"),
    (".claude/skills/**", "setup.ps1 keşif bağlantısı"),
    (".agents/skills/**", "setup.ps1 keşif bağlantısı"),
]
SECRETS_IZINLI = ("ai-tools/.secrets/README.md",)


def neden(yol: str) -> str | None:
    yol = yol.replace("\\", "/")
    if yol.startswith("ai-tools/.secrets/") and not (yol.endswith(".template.json") or yol in SECRETS_IZINLI):
        return "gerçek sır dosyası (.secrets altında yalnız *.template.json)"
    for desen, aciklama in YASAK:
        if eslesir(yol, desen):
            return aciklama
    return None


def main(argv: list[str] | None = None) -> int:
    for akis in (sys.stdout, sys.stderr):
        try:
            akis.reconfigure(errors="replace")  # type: ignore[attr-defined]
        except (AttributeError, ValueError):
            pass
    ap = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    g = ap.add_mutually_exclusive_group(required=True)
    g.add_argument("--staged", action="store_true")
    g.add_argument("--files", nargs="+")
    a = ap.parse_args(argv)
    dosyalar = (subprocess.run(["git", "diff", "--cached", "--name-only", "--diff-filter=ACMR"], capture_output=True,
                               text=True, encoding="utf-8", check=True).stdout.splitlines() if a.staged else a.files)
    bulgular = [(d, n) for d in dosyalar if (n := neden(d))]
    for d, n in bulgular:
        print(f"GEÇİCİ DOSYA {d}: {n}")
    if bulgular:
        print("Commit durduruldu: bu dosyaları sahneden çıkarın (git restore --staged <dosya>).")
    return 1 if bulgular else 0


if __name__ == "__main__":
    sys.exit(main())
