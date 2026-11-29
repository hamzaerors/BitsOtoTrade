"""build_pano.py testleri: durum kuralı, defter okuma, yüzde ve güvenli gömme."""
from __future__ import annotations

import sys
import tempfile
import textwrap
import unittest
from pathlib import Path

REPO = Path(__file__).resolve().parents[4]
sys.path.insert(0, str(REPO / "ai-tools/scripts/pano"))
import build_pano as bp  # noqa: E402

DEFTER = textwrap.dedent("""\
    # Deneme projesi

    ## Durum Ledger
    | # | Alt madde | Ön koşul | Kabul kriteri / doğrulama | Risk | A | T | K | D |
    |---|---|---|---|---|---|---|---|---|
    | T01 | Bitmiş iş | - | `dotnet test` | Düşük | [x] | [x] | [x] | [x] |
    | T02 | Kanıt bekleyen | - | x | Düşük | [x] | [x] | [x] | [ ] |
    | T03 | Onay bekleyen | - | x | Düşük | [x] | [ ] | [x] | [ ] |
    | T04 | Başlamamış | - | x | Düşük | [ ] | [ ] | [ ] | [ ] |
    | T05 | (ertelendi) Sonraya | - | x | Düşük | [ ] | [ ] | [ ] | [ ] |
    """)


class PanoTestleri(unittest.TestCase):
    def setUp(self):
        self.d = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self.kok = Path(self.d.name)
        p = self.kok / "ai-tools/projects/PRJ-0009-deneme/README.md"
        p.parent.mkdir(parents=True)
        p.write_text(DEFTER, encoding="utf-8")

    def tearDown(self):
        self.d.cleanup()

    def test_durum_kurali(self):
        self.assertEqual(bp.satir_durumu("x", True, True, True, True), "bitti")
        self.assertEqual(bp.satir_durumu("x", True, True, True, False), "dogrulama")
        self.assertEqual(bp.satir_durumu("x", True, False, True, True), "dogrulama")  # onaysız iş bitti sayılmaz
        self.assertEqual(bp.satir_durumu("x", True, True, False, False), "gelistirme")
        self.assertEqual(bp.satir_durumu("(Ertelendi) x", True, True, True, True), "ertelendi")

    def test_defter_sayimi_ve_yuzde_ertelenmisi_disarida_tutar(self):
        d = bp.defter_oku(self.kok / "ai-tools/projects/PRJ-0009-deneme/README.md")
        self.assertEqual((d["id"], d["ad"], d["B"], d["D"], d["G"], d["E"]), ("PRJ-0009", "Deneme projesi", 1, 2, 1, 1))
        self.assertEqual(d["yuzde"], 25)  # 1 / (5 - 1)
        self.assertEqual(d["satirlar"][4]["madde"], "Sonraya")
        self.assertEqual(d["satirlar"][0]["kanit"], "dotnet test")

    def test_ozet_ve_gercek_sablonla_uretim(self):
        (self.kok / "ai-tools/templates/progress-board").mkdir(parents=True)
        (self.kok / bp.SABLON).write_text((REPO / bp.SABLON).read_text(encoding="utf-8"), encoding="utf-8")
        (self.kok / "ai-tools/projects/PRJ-0009-deneme/README.md").write_text(
            DEFTER.replace("Bitmiş iş", "Bitmiş </script> iş"), encoding="utf-8")
        import contextlib, io
        with contextlib.redirect_stdout(io.StringIO()):
            self.assertEqual(bp.main(["--base", str(self.kok), "--cikti", "pano.html"]), 0)
        html = (self.kok / "pano.html").read_text(encoding="utf-8")
        self.assertNotIn(bp.YER, html)
        self.assertEqual(html.count("</script>"), 1)  # gömülü veri script'i erken kapatamaz
        v = bp.veri(self.kok)
        self.assertEqual((v["ozet"]["toplam"], v["ozet"]["kod"]), (5, 3))


if __name__ == "__main__":
    unittest.main()
