import json
import subprocess
import sys
import tempfile
import unittest
from pathlib import Path
from audit import schedule, compare, template_check

HERE = Path(__file__).parent
EX = HERE

class AuditTests(unittest.TestCase):
    def test_baseline(self):
        report = schedule(EX / "reference.csv")
        self.assertEqual(report["total_quantity"], 20)
        self.assertEqual(report["issues"], [])
        self.assertEqual(report["rows"][0]["calculated_mass_kg"], "8.878")

    def test_compare(self):
        r = compare(EX / "reference.csv", EX / "candidate.csv")
        self.assertEqual(len(r["changes"]), 4)
        self.assertEqual(r["candidate_total_quantity"], 22)

    def test_template(self):
        self.assertEqual({r["status"] for r in template_check(EX / "template-required.csv", EX / "template-actual.csv")["changes"]},
                         {"changed", "missing", "extra"})

    def test_quoted_utf16_tsv_and_decimal_comma(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / "export.txt"
            p.write_text('"Позиция"\t"Диаметр"\t"Длина, мм"\t"Кол."\nA\t12\t1000,5\t2\n', encoding="utf-16")
            self.assertEqual(schedule(p)["total_quantity"], 2)

    def test_reject_bad_inputs(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / "export.csv"
            for value in ("0", "-1", "nan", "1.5"):
                p.write_text(f"mark;diameter_mm;length_mm;quantity\nA;12;1000;{value}\n", encoding="utf8")
                with self.assertRaises(ValueError):
                    schedule(p)

    def test_conflicting_mark_and_mass(self):
        with tempfile.TemporaryDirectory() as d:
            p = Path(d) / "export.csv"
            p.write_text("mark;diameter_mm;length_mm;quantity;total_mass_kg\nA;12;1000;1;0\nA;12;1500;1;1.331\n")
            self.assertEqual({i["type"] for i in schedule(p)["issues"]},
                             {"declared_mass_difference", "mark_has_multiple_geometries"})

    def test_reorder_split_rows_and_one_mm(self):
        with tempfile.TemporaryDirectory() as d:
            a = Path(d) / "a.csv"
            b = Path(d) / "b.csv"
            header = "mark;diameter_mm;length_mm;quantity\n"
            a.write_text(header + "A;12;1000;2\nB;8;250;1\n")
            b.write_text(header + "B;8;250;1\nA;12;1000;1\nA;12;1000;1\n")
            self.assertEqual(compare(a,b)["changes"], [])
            b.write_text(header + "B;8;251;1\nA;12;1000;2\n")
            self.assertEqual({r["status"] for r in compare(a,b)["changes"]}, {"added","removed"})

    def test_cli_exit_codes(self):
        def run(*args):
            return subprocess.run([sys.executable, str(HERE / "audit.py"), *map(str, args)], capture_output=True, text=True)
        passed = run("audit", EX / "reference.csv")
        self.assertEqual(passed.returncode, 0)
        self.assertEqual(json.loads(passed.stdout)["total_quantity"], 20)
        self.assertEqual(run("compare", EX / "reference.csv", EX / "candidate.csv").returncode, 1)
        self.assertEqual(run("audit", EX / "missing.csv").returncode, 2)

if __name__ == "__main__":
    unittest.main()
