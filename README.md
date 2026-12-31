# Atlantica BIM

**Independent BIM automation toolkit for structural engineers.** Open-source technical previews based on practical reinforcement and documentation workflows.

## Available modules

| Module | What is available today | Demo |
| --- | --- | --- |
| Reinforcement support layout | Geometric candidate centres for slab reinforcement supports, openings, clearance and stagger; read-only Revit 2023 adapter | [25-second video](atlantica-demo.mp4) |
| Detail schedule audit | Compare exported reinforcement schedules: marks, lengths, diameters, quantities and approximate masses | [15-second video](schedule-audit/schedule-preview.mp4) · [Code & tests](schedule-audit/) |
| Template manifest audit | Check exported parameter names, categories, instance/type bindings and data types | [15-second video](schedule-audit/template-preview.mp4) · [Code & tests](schedule-audit/) |

## Roadmap — coming next

- **Automatic pylon reinforcement in Revit — in development.** Parametric longitudinal and transverse reinforcement, geometry checks, schedules and drawing views. Work in progress; no production release yet.
- **Native bar bending schedules and detail sketches.** Associative lengths, separate bend radii and mandrel diameters, position marks and quantities.
- **Reinforcement material summaries and drawing documentation.** Schedule consistency, quantities, sheet layout and verification on synthetic Revit models.
- **Reinforcement support placement.** Extend the current geometric preview to native family placement and independently verify physical contact with reinforcement meshes.

Follow the repository for updates. Please report issues using synthetic examples; no confidential model or company data is needed.

## Reinforcement support layout demo

![Atlantica BIM — 25-second synthetic geometry demonstration](atlantica-preview.gif)

*Demo: computed candidate centres from the published geometry engine, not a live Revit recording. Rectangular footprints 400 × 260 mm with 100 mm clearance. The same synthetic slab yields 33 centres without an opening, 29 with an opening, and 18 after increasing pitch.*

[Документация на русском](README.ru.md)

Independent open-source BIM tools for structural engineers. The initial module is the real geometric support-layout planner extracted from a separately maintained Revit automation project, with a new read-only Revit adapter. It is not affiliated with any company or Autodesk.

## What v0.2.0 does

- Plans candidate centres for rectangular reinforcement-support footprints within straight polygonal slab boundaries, with edge clearance, stagger and openings.
- Checks invalid spacing and intersecting footprints and rejects incompatible layouts rather than silently accepting a partial layout.
- Provides an external command for Revit 2023: select one horizontal slab, specify the footprint dimensions, pitch and margin, preview the count, then optionally export a CSV of candidate centres in local and project coordinates. The command is read-only and creates no elements.
- The eight synthetic geometry checks passed and the add-in assembly compiled against installed Revit 2023 API assemblies. Live command execution in Revit has not yet been verified. This is a technical preview, not production release.

It does **not** calculate required reinforcement supports, steel class, load capacity, constructability, physical contact with the actual reinforcement meshes or compliance with codes. All input dimensions must be supplied by a qualified engineer. It does not contain existing project models, proprietary family files, company templates, source standards, institutional logos or company data. No proprietary Revit DLL is distributed.

## Build and test

Windows, Revit 2023, .NET Framework 4.8 and a C# compiler supporting C# 7.3 (e.g. Roslyn). Specify the absolute path to the compiler installed on your own computer.

```powershell
.\build.ps1 -Compiler 'C:\path\to\csc.exe' -TestsOnly
.\build.ps1 -Compiler 'C:\path\to\csc.exe' -RevitDir 'C:\Program Files\Autodesk\Revit 2023'
```

The first command requires no Revit installation. The second compiles the add-in against your own installed Autodesk Revit API. Output stays in the local build folder; the script does not copy files into Revit or change settings.

## Manual preview installation (only after independent testing)

1. Rename a copy of `Atlantica.Bim.addin.example` to `Atlantica.Bim.addin`. Replace the placeholder inside with the absolute path of your built DLL.
2. With Revit closed, place that copy in your own per-user Revit 2023 Addins folder. No other add-in should be changed.
3. Start Revit in an isolated test project, select a single horizontal floor with straight edges and optional openings, and use Add-Ins → External Tools → Atlantica BIM — Support Preview.
4. Input dimensions (millimetres), review count, and export if desired. Candidate positions are not places approved for physical installation. Confirm on synthetic geometry before any real workflow.

## Assumptions

The 2D engine accepts simple polygon loops (outer contour and non-touching, non-crossing openings; no curves or self-intersecting boundaries). The adapter checks planar horizontal faces and matching vertical boundaries. Layout is axis-aligned in the local slab frame and isn't a search for a globally optimal count. Pitch is not a structural recommendation; displayed defaults are illustrative only. Units are millimetres. CSV is semicolon-delimited UTF-8, coordinates relative to the slab local frame and Revit's internal coordinate system.

## Contributions

Please use synthetic geometry for bug reports. Never include confidential models, files, company/client names or proprietary standards. Project is new; adoption or external contributors have not been established. Contributions and reviews are welcome.

## License

MIT. Author: Бессмельцев Николай Николаевич.
