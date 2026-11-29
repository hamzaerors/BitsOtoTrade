"""kb-slice, kb-impact ve kb-audit'in ortak yardımcıları. Yalnız Python standart kütüphanesi (3.12+).

Bu projede üst veri (front matter) basit YAML alt kümesidir:
    anahtar: değer
    anahtar:
      - liste öğesi
Tam YAML gerekmez; bu ayrıştırıcı yalnız bu iki biçimi tanır.
"""
from __future__ import annotations

import re
import subprocess
import sys
from pathlib import Path, PurePosixPath


def konsolu_hazirla() -> None:
    """Windows konsolunda Türkçe karakterler yüzünden çökmemek için."""
    for akis in (sys.stdout, sys.stderr):
        try:
            akis.reconfigure(errors="replace")  # type: ignore[attr-defined]
        except (AttributeError, ValueError):
            pass


def oku(yol: Path) -> str:
    return yol.read_text(encoding="utf-8-sig")


def ust_veri(metin: str) -> dict[str, object] | None:
    """Dosya başındaki --- ... --- bloğunu sözlüğe çevirir. Blok yoksa None."""
    satirlar = metin.splitlines()
    if not satirlar or satirlar[0].strip() != "---":
        return None
    try:
        son = next(i for i in range(1, len(satirlar)) if satirlar[i].strip() == "---")
    except StopIteration:
        return None

    sonuc: dict[str, object] = {}
    anahtar: str | None = None
    for satir in satirlar[1:son]:
        if not satir.strip() or satir.lstrip().startswith("#"):
            continue
        liste = re.match(r"^\s+-\s+(.*)$", satir)
        if liste and anahtar is not None:
            deger = sonuc.setdefault(anahtar, [])
            if isinstance(deger, list):
                deger.append(_temizle(liste.group(1)))
            continue
        alan = re.match(r"^([A-Za-z_][\w-]*):\s*(.*)$", satir)
        if alan:
            anahtar = alan.group(1)
            sonuc[anahtar] = _temizle(alan.group(2)) if alan.group(2).strip() else []
    return sonuc


def _temizle(deger: str) -> str:
    deger = deger.strip()
    if len(deger) >= 2 and deger[0] == deger[-1] and deger[0] in "'\"":
        return deger[1:-1]
    return deger


def bolum(metin: str, baslik: str) -> str | None:
    """'## <baslik>' ile başlayan bölümü (bir sonraki aynı ya da üst seviye başlığa kadar) döndürür."""
    satirlar = metin.splitlines()
    for i, satir in enumerate(satirlar):
        m = re.match(r"^(#{1,6})\s+(.*?)\s*$", satir)
        if m and m.group(2) == baslik:
            seviye = len(m.group(1))
            j = i + 1
            while j < len(satirlar):
                n = re.match(r"^(#{1,6})\s", satirlar[j])
                if n and len(n.group(1)) <= seviye:
                    break
                j += 1
            return "\n".join(satirlar[i:j])
    return None


def tablo(metin: str) -> tuple[list[str], list[list[str]]]:
    """Bölümdeki ilk Markdown tablosunu (başlıklar, satırlar) olarak döndürür."""
    satirlar = [s for s in metin.splitlines() if s.strip().startswith("|")]
    if len(satirlar) < 2:
        return [], []
    hucre = lambda s: [h.strip() for h in s.strip().strip("|").split("|")]
    basliklar = hucre(satirlar[0])
    govde = [hucre(s) for s in satirlar[2:] if not re.match(r"^\|\s*:?-{3,}", s.strip())]
    return basliklar, govde


def kimlik(hucre: str) -> str:
    return hucre.strip().strip("`").strip()


def glob_regex(desen: str) -> re.Pattern[str]:
    """'src/**/X/*.cs' gibi deseni regex'e çevirir: ** dizin sınırını aşar, * aşmaz."""
    desen = desen.replace("\\", "/").strip()
    parca = []
    i = 0
    while i < len(desen):
        if desen.startswith("**/", i):
            parca.append("(?:.*/)?")
            i += 3
        elif desen.startswith("**", i):
            parca.append(".*")
            i += 2
        elif desen[i] == "*":
            parca.append("[^/]*")
            i += 1
        elif desen[i] == "?":
            parca.append("[^/]")
            i += 1
        else:
            parca.append(re.escape(desen[i]))
            i += 1
    return re.compile("^" + "".join(parca) + "$")


def eslesir(yol: str, desen: str) -> bool:
    return bool(glob_regex(desen).match(yol.replace("\\", "/")))


def goreli(yol: Path, kok: Path) -> str:
    return PurePosixPath(yol.resolve().relative_to(kok.resolve()).as_posix()).as_posix()


def git(kok: Path, *argumanlar: str) -> tuple[int, str]:
    try:
        p = subprocess.run(["git", "-C", str(kok), *argumanlar], capture_output=True, text=True, encoding="utf-8")
    except FileNotFoundError:
        return 127, "git bulunamadı"
    return p.returncode, (p.stdout if p.returncode == 0 else p.stderr).strip()


def bilgi_dosyalari(kok: Path) -> list[Path]:
    return sorted((kok / "ai-tools" / "knowledge").rglob("*.md"))
