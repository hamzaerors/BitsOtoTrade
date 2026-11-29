"""kb-slice, kb-impact ve kb-audit birim testleri.

Çalıştırma (repo kökünde):
  py -3 -B -m unittest discover -s ai-tools/scripts/kb/tests -p "test_*.py"
"""
from __future__ import annotations

import contextlib
import importlib.util
import io
import json
import subprocess
import sys
import tempfile
import textwrap
import unittest
from pathlib import Path

KB = Path(__file__).resolve().parents[1]
sys.path.insert(0, str(KB))


def yukle(ad: str):
    spec = importlib.util.spec_from_file_location(ad.replace("-", "_"), KB / f"{ad}.py")
    modul = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(modul)  # type: ignore[union-attr]
    return modul


slice_ = yukle("kb-slice")
impact = yukle("kb-impact")
audit = yukle("kb-audit")
import kb_common  # noqa: E402


def calistir(fonk, *argumanlar: str) -> tuple[int, str, str]:
    out, err = io.StringIO(), io.StringIO()
    with contextlib.redirect_stdout(out), contextlib.redirect_stderr(err):
        kod = fonk(list(argumanlar))
    return kod, out.getvalue(), err.getvalue()


UST = textwrap.dedent("""\
    ---
    source_paths:
      - {kaynak}
    owner: architect
    last_verified_commit: {commit}
    last_verified_at: 2026-11-29
    staleness_policy: update-when-source-path-changes
    ---
    """)


class GeciciRepo:
    def __init__(self) -> None:
        self._dizin = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self.kok = Path(self._dizin.name)
        self.git("init", "-q", "-b", "main")

    def git(self, *a: str) -> str:
        return subprocess.run(["git", "-C", str(self.kok), "-c", "user.name=t", "-c", "user.email=t@t", *a],
                              check=True, capture_output=True, text=True, encoding="utf-8").stdout.strip()

    def yaz(self, yol: str, icerik: str) -> None:
        p = self.kok / yol
        p.parent.mkdir(parents=True, exist_ok=True)
        p.write_text(icerik, encoding="utf-8")

    def commit(self, mesaj: str = "c") -> str:
        self.git("add", "-A")
        self.git("commit", "-q", "-m", mesaj)
        return self.git("rev-parse", "--short", "HEAD")

    def kapat(self) -> None:
        self._dizin.cleanup()


class OrtakTestleri(unittest.TestCase):
    def test_ust_veri_liste_ve_deger(self):
        uv = kb_common.ust_veri("---\na: 1\nb:\n  - x\n  - 'y z'\n---\nmetin")
        self.assertEqual(uv, {"a": "1", "b": ["x", "y z"]})

    def test_ust_veri_yoksa_none(self):
        self.assertIsNone(kb_common.ust_veri("# Başlık"))

    def test_glob_cift_yildiz_dizinleri_asar_tek_yildiz_asmaz(self):
        self.assertTrue(kb_common.eslesir("src/A/B/C.cs", "src/**"))
        self.assertTrue(kb_common.eslesir("src/A/Risk/K.cs", "src/**/Risk/*.cs"))
        self.assertTrue(kb_common.eslesir("src/Risk/K.cs", "src/**/Risk/*.cs"))
        self.assertFalse(kb_common.eslesir("src/A/Risk/Alt/K.cs", "src/**/Risk/*.cs"))
        self.assertTrue(kb_common.eslesir("src\\A\\B.cs", "src/**"))  # Windows ayırıcısı


INDEX = textwrap.dedent("""\
    # X

    ## Routing

    | Route ID | Niyet | Primary | Named conditionals | Stop |
    |---|---|---|---|---|
    | alpha | Birinci | `a.md` | - | dur |
    | `beta` | İkinci | `b.md` | - | dur |

    ## Diğer

    metin
    """)


class SliceTestleri(unittest.TestCase):
    def setUp(self):
        self.d = tempfile.TemporaryDirectory(ignore_cleanup_errors=True)
        self.kok = Path(self.d.name)
        (self.kok / "INDEX.md").write_text(INDEX, encoding="utf-8")

    def tearDown(self):
        self.d.cleanup()

    def test_satir_listesi_json(self):
        kod, out, _ = calistir(slice_.main, "--base", str(self.kok), "--path", "INDEX.md", "--heading", "Routing", "--list-rows", "--summary-json")
        self.assertEqual(kod, 0)
        self.assertEqual([r["id"] for r in json.loads(out)["rows"]], ["alpha", "beta"])

    def test_tek_satir_ters_tirnakli_kimlikle(self):
        kod, out, _ = calistir(slice_.main, "--base", str(self.kok), "--path", "INDEX.md", "--heading", "Routing", "--row", "beta")
        self.assertEqual(kod, 0)
        self.assertIn("Primary: `b.md`", out)
        self.assertNotIn("alpha", out)

    def test_olmayan_satir_tam_indexe_dusmez(self):
        kod, out, err = calistir(slice_.main, "--base", str(self.kok), "--path", "INDEX.md", "--heading", "Routing", "--row", "gamma")
        self.assertEqual(kod, 2)
        self.assertEqual(out, "")
        self.assertIn("alpha, beta", err)

    def test_tekrar_eden_satir_3_doner(self):
        (self.kok / "INDEX.md").write_text(INDEX.replace("| `beta`", "| alpha"), encoding="utf-8")
        kod, _, _ = calistir(slice_.main, "--base", str(self.kok), "--path", "INDEX.md", "--heading", "Routing", "--row", "alpha")
        self.assertEqual(kod, 3)

    def test_bolum_sonraki_basliga_kadar(self):
        kod, out, _ = calistir(slice_.main, "--base", str(self.kok), "--path", "INDEX.md", "--heading", "Routing", "--section")
        self.assertEqual(kod, 0)
        self.assertIn("alpha", out)
        self.assertNotIn("Diğer", out)

    def test_summary_json_yalniz_list_rows_ile(self):
        kod, _, _ = calistir(slice_.main, "--base", str(self.kok), "--path", "INDEX.md", "--heading", "Routing", "--row", "alpha", "--summary-json")
        self.assertEqual(kod, 4)


class ImpactTestleri(unittest.TestCase):
    def setUp(self):
        self.r = GeciciRepo()
        self.r.yaz("src/Risk/Kural.cs", "class K {}")
        self.r.yaz("src/Web/Sayfa.razor", "x")
        self.r.yaz("ai-tools/knowledge/risk.md", UST.format(kaynak="src/Risk/**", commit="abc") + "# Risk")
        self.r.commit()

    def tearDown(self):
        self.r.kapat()

    def test_eslesen_kaynak_cozulmemis_etki_uretir(self):
        kod, out, _ = calistir(impact.main, "--base", str(self.r.kok), "--files", "src/Risk/Kural.cs", "--json", "--strict")
        etkiler = json.loads(out)["impacts"]
        self.assertEqual(kod, 1)
        self.assertEqual([e["knowledge_file"] for e in etkiler], ["ai-tools/knowledge/risk.md"])
        self.assertEqual(etkiler[0]["status"], "unresolved")

    def test_ilgisiz_degisiklik_etki_uretmez(self):
        kod, out, _ = calistir(impact.main, "--base", str(self.r.kok), "--files", "src/Web/Sayfa.razor", "--json", "--strict")
        self.assertEqual(kod, 0)
        self.assertEqual(json.loads(out)["impacts"], [])

    def test_bilgi_dosyasi_ayni_iste_guncellendiyse_cozulmus(self):
        kod, out, _ = calistir(impact.main, "--base", str(self.r.kok), "--files", "src/Risk/Kural.cs", "ai-tools/knowledge/risk.md", "--json", "--strict")
        self.assertEqual(kod, 0)
        self.assertEqual(json.loads(out)["impacts"][0]["status"], "updated-in-change")

    def test_is_dali_main_ayrilma_noktasindan_itibaren(self):
        self.r.git("switch", "-q", "-c", "is/DEV-0001-x")
        self.r.yaz("src/Risk/Kural.cs", "class K { int a; }")
        self.r.commit()
        kod, out, _ = calistir(impact.main, "--base", str(self.r.kok), "--json")
        self.assertEqual(json.loads(out)["changed"], ["src/Risk/Kural.cs"])


class AuditTestleri(unittest.TestCase):
    def setUp(self):
        self.r = GeciciRepo()
        self.r.yaz("src/Risk/Kural.cs", "class K {}")
        self.r.yaz("ai-tools/knowledge/a.md", "")
        self.ilk = self.r.commit()

    def tearDown(self):
        self.r.kapat()

    def denetle(self, *ek: str):
        return calistir(audit.main, "--base", str(self.r.kok), "--json", *ek)

    def test_saglam_dosya_temiz(self):
        self.r.yaz("ai-tools/knowledge/a.md", UST.format(kaynak="src/Risk/**", commit=self.ilk) + "# A")
        kod, out, _ = self.denetle()
        self.assertEqual((kod, json.loads(out)["errors"], json.loads(out)["warnings"]), (0, [], []))

    def test_ust_veri_yok_hata(self):
        self.r.yaz("ai-tools/knowledge/a.md", "# A")
        kod, out, _ = self.denetle()
        self.assertEqual(kod, 1)
        self.assertIn("üst veri", json.loads(out)["errors"][0])

    def test_eksik_alan_ve_yer_tutucu_hata(self):
        metin = UST.format(kaynak="src/Risk/**", commit="<sonra>").replace("owner: architect\n", "")
        self.r.yaz("ai-tools/knowledge/a.md", metin)
        kod, out, _ = self.denetle()
        hatalar = " | ".join(json.loads(out)["errors"])
        self.assertEqual(kod, 1)
        self.assertIn("'owner'", hatalar)
        self.assertIn("yer tutucu", hatalar)

    def test_modul_sayfasi_module_alani_ister(self):
        self.r.yaz("ai-tools/knowledge/modules/risk/overview.md", UST.format(kaynak="src/Risk/**", commit=self.ilk))
        self.r.yaz("ai-tools/knowledge/a.md", UST.format(kaynak="src/Risk/**", commit=self.ilk))
        kod, out, _ = self.denetle()
        self.assertEqual(kod, 1)
        self.assertIn("'module'", " ".join(json.loads(out)["errors"]))

    def test_kirik_baglanti_ve_eksik_primary_hata(self):
        self.r.yaz("ai-tools/knowledge/a.md", UST.format(kaynak="src/Risk/**", commit=self.ilk) + "[x](yok.md)")
        self.r.yaz("ai-tools/knowledge/INDEX.md", UST.format(kaynak="src/Risk/**", commit=self.ilk) + INDEX)
        kod, out, _ = self.denetle()
        hatalar = " | ".join(json.loads(out)["errors"])
        self.assertEqual(kod, 1)
        self.assertIn("kırık bağlantı -> yok.md", hatalar)
        self.assertIn("'beta' rotasının Primary dosyası yok: b.md", hatalar)
        self.assertNotIn("'alpha' rotasının", hatalar)  # a.md var

    def test_kaynak_degisince_eskime_uyarisi_strict_hata(self):
        self.r.yaz("ai-tools/knowledge/a.md", UST.format(kaynak="src/Risk/**", commit=self.ilk))
        self.r.commit()
        self.r.yaz("src/Risk/Kural.cs", "class K { int degisti; }")
        self.r.commit()
        kod, out, _ = self.denetle()
        self.assertEqual(kod, 0)
        self.assertIn("eskimiş olabilir", " ".join(json.loads(out)["warnings"]))
        kod, _, _ = self.denetle("--strict")
        self.assertEqual(kod, 1)

    def test_sayfa_kaynakla_ayni_committe_guncellendiyse_eskimis_degil(self):
        self.r.yaz("ai-tools/knowledge/a.md", UST.format(kaynak="src/Risk/**", commit=self.ilk))
        self.r.commit()
        self.r.yaz("src/Risk/Kural.cs", "class K { int yeni; }")
        self.r.yaz("ai-tools/knowledge/a.md", UST.format(kaynak="src/Risk/**", commit=self.ilk) + "# yeni davranış")
        self.r.commit()
        kod, out, _ = self.denetle("--strict")
        self.assertEqual((kod, json.loads(out)["warnings"]), (0, []))

    def test_commit_edilmemis_kaynak_degisikligi_de_gorunur(self):
        self.r.yaz("ai-tools/knowledge/a.md", UST.format(kaynak="src/Risk/**", commit=self.ilk))
        self.r.commit()
        self.r.yaz("src/Risk/Kural.cs", "class K { int sahnede; }")
        self.r.git("add", "-A")
        kod, out, _ = self.denetle("--strict")
        self.assertEqual(kod, 1)
        self.assertIn("src/Risk/Kural.cs", " ".join(json.loads(out)["warnings"]))

    def test_commit_edilmemis_sayfa_guncelleniyor_sayilir(self):
        self.r.yaz("ai-tools/knowledge/a.md", UST.format(kaynak="src/Risk/**", commit=self.ilk))
        self.r.commit()
        self.r.yaz("src/Risk/Kural.cs", "class K { int degisti; }")
        self.r.commit()
        self.r.yaz("ai-tools/knowledge/a.md", UST.format(kaynak="src/Risk/**", commit=self.ilk) + "# düzeltiliyor")
        kod, out, _ = self.denetle("--strict")
        self.assertEqual((kod, json.loads(out)["warnings"]), (0, []))

    def test_eslesmeyen_desen_ve_bilinmeyen_commit_uyari(self):
        self.r.yaz("ai-tools/knowledge/a.md", UST.format(kaynak="src/Yok/**", commit="deadbee"))
        kod, out, _ = self.denetle()
        uyarilar = " | ".join(json.loads(out)["warnings"])
        self.assertEqual(kod, 0)
        self.assertIn("hiçbir dosyayla eşleşmiyor", uyarilar)
        self.assertIn("git'te bulunamadı", uyarilar)


if __name__ == "__main__":
    unittest.main()
