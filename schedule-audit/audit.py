#!/usr/bin/env python3
"""Read-only QA for exported BIM schedules and template parameter manifests."""
from __future__ import annotations

import argparse
import csv
import json
import io
import sys
from collections import defaultdict
from decimal import Decimal, InvalidOperation, ROUND_HALF_UP
from pathlib import Path

D = Decimal
PI = D("3.141592653589793238462643383279")
MM3_TO_M3 = D("1000000000")
DEFAULT_DENSITY = D("7850")
ALIASES = {
    "mark": ("mark", "position", "position mark", "марка", "позиция", "поз."),
    "diameter_mm": ("diameter_mm", "diameter", "диаметр", "диаметр, мм"),
    "length_mm": ("length_mm", "length", "bar length", "длина", "длина, мм"),
    "quantity": ("quantity", "count", "количество", "кол.", "кол-во"),
    "total_mass_kg": ("total_mass_kg", "total mass", "масса всего", "масса всего, кг"),
    "category": ("category", "категория"),
    "parameter": ("parameter", "parameter name", "параметр", "имя параметра"),
    "scope": ("scope", "binding", "привязка"),
    "data_type": ("data_type", "data type", "тип данных"),
}

def normalized(value):
    return " ".join(value.strip().casefold().split())

def read_table(path, required, optional=()):
    raw = Path(path).read_bytes()
    if raw.startswith((b"\xff\xfe", b"\xfe\xff")):
        content = raw.decode("utf-16")
    else:
        content = raw.decode("utf-8-sig")
    try:
        dialect = csv.Sniffer().sniff(content[:8192], delimiters=",;\t")
    except csv.Error:
        raise ValueError(f"{path}: cannot detect comma, semicolon or tab separator")
    reader = csv.DictReader(io.StringIO(content, newline=""), dialect=dialect)
    if not reader.fieldnames:
        raise ValueError(f"{path}: missing header")
    headers = [normalized(h) for h in reader.fieldnames]
    if len(set(headers)) != len(headers):
        raise ValueError(f"{path}: duplicate headers")
    mapping = {}
    for canonical in (*required, *optional):
        matches = [h for h in reader.fieldnames if normalized(h) in ALIASES[canonical]]
        if len(matches) > 1:
            raise ValueError(f"{path}: ambiguous {canonical} columns")
        if matches:
            mapping[canonical] = matches[0]
        elif canonical in required:
            raise ValueError(f"{path}: missing column {canonical}")
    for row in reader:
        if None in row or any(v is None for v in row.values()):
            raise ValueError(f"{path}: row {reader.line_num}: inconsistent column count")
        if not any(v.strip() for v in row.values()):
            continue
        yield reader.line_num, {key: row[h].strip() for key, h in mapping.items()}

def number(value, field, row, *, allow_zero=False):
    try:
        n = D(value.replace(" ", "").replace("\u00a0", "").replace(",", "."))
    except InvalidOperation:
        raise ValueError(f"row {row}: invalid number in {field}: {value!r}") from None
    if not n.is_finite() or n < 0 or (not allow_zero and n == 0):
        raise ValueError(f"row {row}: {field} must be finite and {'nonnegative' if allow_zero else 'positive'}")
    return n

def kg(value):
    return str(value.quantize(D("0.001"), rounding=ROUND_HALF_UP))

def schedule(path, density=DEFAULT_DENSITY, mass_tolerance=D("0.05")):
    groups = defaultdict(lambda: {"quantity": 0, "calculated": D(0), "declared": D(0), "declared_rows": 0, "rows": 0})
    issues = []
    geometry = defaultdict(set)
    for line, row in read_table(path, ("mark", "diameter_mm", "length_mm", "quantity"), ("total_mass_kg",)):
        mark = row["mark"]
        if not mark:
            raise ValueError(f"row {line}: missing mark")
        diameter = number(row["diameter_mm"], "diameter_mm", line)
        length = number(row["length_mm"], "length_mm", line)
        q = number(row["quantity"], "quantity", line)
        if q != q.to_integral_value():
            raise ValueError(f"row {line}: quantity must be an integer")
        quantity = int(q)
        mass = PI * diameter ** 2 / 4 * length / MM3_TO_M3 * density * quantity
        key = (mark, diameter, length)
        group = groups[key]
        group["quantity"] += quantity
        group["calculated"] += mass
        group["rows"] += 1
        geometry[mark].add((diameter, length))
        if row.get("total_mass_kg", ""):
            declared = number(row["total_mass_kg"], "total_mass_kg", line, allow_zero=True)
            group["declared"] += declared
            group["declared_rows"] += 1
            if abs(declared - mass) > mass_tolerance:
                issues.append({"type": "declared_mass_difference", "row": line, "mark": mark,
                               "declared_kg": kg(declared), "calculated_kg": kg(mass)})
    if not groups:
        raise ValueError(f"{path}: schedule contains no data")
    for mark, shapes in sorted(geometry.items()):
        if len(shapes) > 1:
            issues.append({"type": "mark_has_multiple_geometries", "mark": mark,
                           "geometries": [[str(d), str(l)] for d, l in sorted(shapes)]})
    lines = []
    for (mark, diameter, length), group in sorted(groups.items()):
        complete = group["rows"] == group["declared_rows"]
        if group["declared_rows"] and not complete:
            issues.append({"type": "partial_declared_mass", "mark": mark})
        lines.append({"mark": mark, "diameter_mm": format(diameter.normalize(), "f"),
                      "length_mm": format(length.normalize(), "f"), "quantity": group["quantity"],
                      "calculated_mass_kg": kg(group["calculated"]),
                      "declared_mass_kg": kg(group["declared"]) if complete else None})
    return {"rows": lines, "issues": issues, "total_quantity": sum(g["quantity"] for g in groups.values()),
            "total_calculated_mass_kg": kg(sum(g["calculated"] for g in groups.values())),
            "density_kg_m3": str(density), "mass_tolerance_kg": str(mass_tolerance)}

def compare(reference, candidate, density=DEFAULT_DENSITY, mass_tolerance=D("0.05")):
    old = schedule(reference, density, mass_tolerance)
    new = schedule(candidate, density, mass_tolerance)
    def index(report):
        return {(r["mark"], D(r["diameter_mm"]), D(r["length_mm"])): r for r in report["rows"]}
    a, b = index(old), index(new)
    changes = []
    for key in sorted(a.keys() | b.keys()):
        before, after = a.get(key), b.get(key)
        if before == after:
            continue
        changes.append({"mark": key[0], "diameter_mm": format(key[1], "f"), "length_mm": format(key[2], "f"),
                        "status": "added" if before is None else "removed" if after is None else "changed",
                        "before": before, "after": after})
    return {"changes": changes, "reference_issues": old["issues"], "candidate_issues": new["issues"],
            "reference_total_quantity": old["total_quantity"], "candidate_total_quantity": new["total_quantity"],
            "reference_calculated_mass_kg": old["total_calculated_mass_kg"],
            "candidate_calculated_mass_kg": new["total_calculated_mass_kg"]}

def template_manifest(path):
    records = {}
    for line, row in read_table(path, ("category", "parameter", "scope", "data_type")):
        if not all(row.values()):
            raise ValueError(f"row {line}: manifest fields cannot be blank")
        scope = normalized(row["scope"])
        scope = {"экземпляр": "instance", "тип": "type"}.get(scope, scope)
        if scope not in {"instance", "type"}:
            raise ValueError(f"row {line}: scope must be instance or type")
        key = (normalized(row["category"]), normalized(row["parameter"]))
        if key in records:
            raise ValueError(f"row {line}: duplicate parameter binding {key}")
        records[key] = {"scope": scope, "data_type": normalized(row["data_type"])}
    if not records:
        raise ValueError(f"{path}: manifest contains no parameters")
    return records

def template_check(reference, candidate):
    a, b = template_manifest(reference), template_manifest(candidate)
    changes = []
    for key in sorted(a.keys() | b.keys()):
        if a.get(key) != b.get(key):
            changes.append({"category": key[0], "parameter": key[1],
                            "status": "missing" if key not in b else "extra" if key not in a else "changed",
                            "expected": a.get(key), "actual": b.get(key)})
    return {"changes": changes, "expected_bindings": len(a), "actual_bindings": len(b)}

def main():
    parser = argparse.ArgumentParser(description=__doc__)
    sub = parser.add_subparsers(dest="command", required=True)
    for command in ("audit", "compare", "template"):
        p = sub.add_parser(command)
        p.add_argument("reference")
        if command != "audit":
            p.add_argument("candidate")
        if command != "template":
            p.add_argument("--density", default="7850", help="kg/m³ (default 7850)")
            p.add_argument("--mass-tolerance", default="0.05", help="absolute kg per row (default 0.05)")
    args = parser.parse_args()
    try:
        if args.command == "template":
            report = template_check(args.reference, args.candidate)
        else:
            density = number(args.density, "density", 0)
            tolerance = number(args.mass_tolerance, "mass_tolerance", 0, allow_zero=True)
            report = (schedule(args.reference, density, tolerance) if args.command == "audit"
                      else compare(args.reference, args.candidate, density, tolerance))
        print(json.dumps(report, ensure_ascii=False, indent=2))
    except (OSError, UnicodeError, ValueError, InvalidOperation, csv.Error) as exc:
        print(f"Input error: {exc}", file=sys.stderr)
        return 2
    return 1 if any(report.get(k) for k in ("issues", "changes", "reference_issues", "candidate_issues")) else 0

if __name__ == "__main__":
    sys.exit(main())
