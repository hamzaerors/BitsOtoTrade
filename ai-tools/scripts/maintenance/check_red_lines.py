#!/usr/bin/env python3
"""Kırmızı çizgi taraması: commit'e giren satırlarda sır ve hesap yalıtımını aşan kalıpları arar.

Kullanım (repo kökünde):
  py -3 -B ai-tools/scripts/maintenance/check_red_lines.py --staged          # pre-commit: yalnız eklenen satırlar
  py -3 -B ai-tools/scripts/maintenance/check_red_lines.py --files a.cs b.json # dosyaların tamamı

Kurallar (AGENTS.md kırmızı çizgi 3 ve 4):
  secret-assignment  parola/sır ataması (Password=..., "apiKey": "...")
  private-key        özel anahtar bloğu
  rls-bypass         BYPASSRLS, DISABLE/NO FORCE ROW LEVEL SECURITY (yalnız src/ ve *.sql)
Bilinçli istisna: ai-tools/registry/red-line-policy.json (kural + yol + SHA-256 + gerekçe).
Çıkış 1: en az bir bulgu.
"""
from __future__ import annotations

import argparse
import hashlib
import json
import re
import subprocess
import sys
from pathlib import Path

POLITIKA = "ai-tools/registry/red-line-policy.json"
# Kuralları tanımlayan bu betik ve testi kalıpları bilerek içerir.
KENDI_DOSYALARI = {"ai-tools/scripts/maintenance/check_red_lines.py", "ai-tools/scripts/maintenance/tests/test_checks.py"}
YER_TUTUCU = re.compile(r"^(\$|<|\{|\*{3}|xxx|\.\.\.|dummy|ornek|örnek|changeme|degistir|değiştir)", re.IGNORECASE)

KURALLAR = [
    ("secret-assignment", re.compile(
        r"""(?ix)(?:password|passwd|pwd|parola|sifre|şifre|secret|api[_-]?key|access[_-]?token)
            ["']?\s*[:=]\s*["']?(?P<deger>[^\s"';,<>{}()]{4,})"""), None),
    ("private-key", re.compile(r"-----BEGIN [A-Z ]*PRIVATE KEY-----"), None),
    ("rls-bypass", re.compile(r"(?i)\bBYPASSRLS\b|DISABLE\s+ROW\s+LEVEL\s+SECURITY|NO\s+FORCE\s+ROW\s+LEVEL\s+SECURITY"),
     lambda yol: yol.startswith("src/") or yol.endswith(".sql")),
]


def git(*a: str) -> str:
    return subprocess.run(["git", *a], capture_output=True, text=True, encoding="utf-8", check=True).stdout


def eklenen_satirlar() -> dict[str, list[tuple[int, str]]]:
    sonuc: dict[str, list[tuple[int, str]]] = {}
    yol, no = None, 0
    for satir in git("diff", "--cached", "-U0", "--no-color", "--diff-filter=ACMR").splitlines():
        if satir.startswith("+++ "):
            yol = satir[6:] if satir.startswith("+++ b/") else None
        elif satir.startswith("@@"):
            m = re.search(r"\+(\d+)", satir)
            no = int(m.group(1)) if m else 0
        elif yol and satir.startswith("+"):
            sonuc.setdefault(yol, []).append((no, satir[1:]))
            no += 1
    return sonuc


def dosya_satirlari(dosyalar: list[str]) -> dict[str, list[tuple[int, str]]]:
    sonuc = {}
    for d in dosyalar:
        p = Path(d)
        if p.is_file():
            metin = p.read_text(encoding="utf-8", errors="replace")
            sonuc[d.replace("\\", "/")] = list(enumerate(metin.splitlines(), 1))
    return sonuc


def istisnalar(kok: Path) -> set[tuple[str, str, str]]:
    p = kok / POLITIKA
    if not p.is_file():
        return set()
    return {(e["rule"], e["path"], e["sha256"]) for e in json.loads(p.read_text(encoding="utf-8")).get("exceptions", [])}


def tara(satirlar: dict[str, list[tuple[int, str]]], kok: Path) -> list[str]:
    izinli = istisnalar(kok)
    bulgular = []
    for yol, liste in sorted(satirlar.items()):
        if yol in KENDI_DOSYALARI:
            continue
        ozet = None
        for kural, desen, kapsam in KURALLAR:
            if kapsam and not kapsam(yol):
                continue
            for no, metin in liste:
                m = desen.search(metin)
                if not m or ("deger" in desen.groupindex and YER_TUTUCU.match(m.group("deger"))):
                    continue
                if ozet is None:
                    p = kok / yol
                    ozet = hashlib.sha256(p.read_bytes()).hexdigest() if p.is_file() else ""
                if (kural, yol, ozet) in izinli:
                    continue
                bulgular.append(f"{yol}:{no} [{kural}] {metin.strip()[:80]}")
    return bulgular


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
    satirlar = eklenen_satirlar() if a.staged else dosya_satirlari(a.files)
    bulgular = tara(satirlar, Path("."))
    for b in bulgular:
        print(f"KIRMIZI ÇİZGİ {b}")
    if bulgular:
        print("Commit durduruldu. Sırrı kaldırın (user-secrets / kimlik kasası kullanın) ya da bilinçli istisnayı "
              f"{POLITIKA} dosyasına SHA-256 ve gerekçeyle ekleyin.")
    return 1 if bulgular else 0


if __name__ == "__main__":
    sys.exit(main())
