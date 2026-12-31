# Atlantica BIM — Schedule & Template Audit

Local, read-only QA for exported BIM schedules and template parameter manifests. Python 3.10+; no dependencies, no cloud upload, no Revit model writes.

## Schedule audit

![Reinforcement schedule comparison](schedule-preview.gif)

Compare marks, diameters, lengths, quantities and approximate row masses from two CSV or TSV exports. [Silent video](schedule-preview.mp4).

## Template manifest audit

![Parameter binding comparison](template-preview.gif)

Check missing, extra or changed category/parameter/scope/data type bindings in an exported manifest. [Silent video](template-preview.mp4).

## Run from this directory

```powershell
python audit.py audit reference.csv
python audit.py compare reference.csv candidate.csv
python audit.py template template-required.csv template-actual.csv
python -m unittest -v
```

The eight synthetic tests pass. Results are JSON; exit status 0 means no reported differences, 1 means differences detected, 2 means invalid input. Demo CSVs are synthetic. Exported schedules must have a single header and element rows, no group headers or subtotal rows. Units: mm, integer count, optional total row mass in kg. Approximate mass uses circular-section geometry and default density 7850 kg/m³; it is not normative steel mass.

This preview does not generate native Revit schedules, detail sketches, reinforcement models, drawings or construction approval. Native detail schedules and sketches are planned as separate modules.

[Русская документация](README.ru.md) · [License MIT](../LICENSE)
