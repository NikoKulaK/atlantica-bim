# Atlantica BIM

[![Synthetic tests](https://github.com/NikoKulaK/atlantica-bim/actions/workflows/synthetic-tests.yml/badge.svg?branch=main)](https://github.com/NikoKulaK/atlantica-bim/actions/workflows/synthetic-tests.yml)

Independent, open-source BIM tools for structural engineers. Reinforcement support layout, bar detail sketches, and quality checks for schedules and template parameters.

![Atlantica BIM — 33-second overview of the published tools and pylon reinforcement roadmap](atlantica-overview.gif)

[Watch the complete 33-second video (MP4)](atlantica-overview.mp4) · [Русская документация](README.ru.md)

## Available technical previews

| Module | What works today | Demo / source |
| --- | --- | --- |
| Reinforcement support layout | Geometric candidate centres for rectangular reinforcement supports in polygonal slabs, with clearance, openings and stagger. Read-only Revit 2023 adapter, compiled but not live-verified. | [Video](atlantica-demo.mp4) · [Source](src/) |
| Detail sketch & schedule preview | Four original schematic layouts with R/Ø callouts; generates PNGs and a local CSV/HTML detail table from supplied parameters. | [Video](detail-sketch/detail-preview.mp4) · [Source, examples and tests](detail-sketch/) |
| Schedule revision audit | Compare exported marks, lengths, diameters, quantities and approximate masses, without changing models. | [Video](schedule-audit/schedule-preview.mp4) · [Source and tests](schedule-audit/) |
| Template manifest audit | Compare exported category, parameter, instance/type binding and data type. | [Video](schedule-audit/template-preview.mp4) · [Source and tests](schedule-audit/) |

**24 automated checks passed across three test suites.** The visual overview uses real outputs on synthetic test data; it is not a live Revit recording. All modules are technical previews, not engineering or construction approval.

## Coming next

- **Automatic pylon reinforcement in Revit — in development.** Parametric longitudinal and transverse reinforcement, geometric checks, schedules and drawing views. No production release yet.
- Native Revit bar bending schedules with associative lengths and linked detail sketches. The renderer is available as a standalone preview today.
- Reinforcement material summaries, quantities and drawing-sheet documentation.
- Native support family placement with independent checks of real mesh contact and constructability.

## Support layout: build and test

The initial geometry engine is extracted from the author’s earlier Revit automation project. On Windows, use .NET Framework 4.8 and a C# 7.3-compatible compiler (e.g. Roslyn).

```powershell
.\build.ps1 -Compiler 'C:\path\to\csc.exe' -TestsOnly
.\build.ps1 -Compiler 'C:\path\to\csc.exe' -RevitDir 'C:\Program Files\Autodesk\Revit 2023'
```

The first command requires no Revit installation; the second compiles against your own installed Autodesk Revit API. Output stays in the local build folder. No proprietary Revit DLL is distributed.

Manual preview installation (only after independent testing): rename a copy of `Atlantica.Bim.addin.example` to `Atlantica.Bim.addin`, insert the absolute path of your built DLL, place it in your per-user Revit 2023 Addins folder with Revit closed, and start an isolated test model. Select a single horizontal floor with straight boundaries and use Add-Ins → External Tools → Atlantica BIM — Support Preview. Enter dimensions in mm, review candidate count and export CSV if desired. The command creates no elements.

The 2D engine accepts simple polygon loops with non-touching, non-crossing openings, no curves or self-intersecting boundaries. The adapter checks planar horizontal faces and matching vertical boundaries. Layout is axis-aligned in the local slab frame; it is not a globally optimal search. In the demo, the same synthetic slab yields 33 centres without an opening, 29 with an opening, 18 after increasing pitch. Footprint 400 × 260 mm and clearance 100 mm are illustrative. No load capacity, required quantity, code compliance or physical contact with meshes is established. CSV coordinates use the slab local frame and Revit internal coordinates.

## Contributions

Follow the repository for updates. Please report issues with synthetic geometry and data only. Do not upload confidential models, files, company/client names or proprietary standards. Project is new; adoption or external contributors have not been established. This independent project is not affiliated with any company or Autodesk.

## License

[MIT](LICENSE). Author: Bessmeltsev Nikolai.
