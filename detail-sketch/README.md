# Atlantica BIM — Detail Sketch

Standalone technical preview extracted from the author’s earlier Revit reinforcement-detail renderer. Four original schematic layouts: L, unequal-leg U, two 180° pin hooks, and a rectangular tie with 135° hooks. A .NET Framework CLI reads explicit parameters and generates 1400 × 950 PNG sketches, `schedule.csv` and a static `schedule.html` detail table.

![Detail sketch and schedule demonstration](detail-preview.gif)

[Silent MP4](detail-preview.mp4) · [Русская документация](README.ru.md)

The original drawing helpers and 135° tie closure geometry are retained; corporate family and parameter names, model API dependencies and proprietary standards are not included. Text uses installed Arial. No model is read or written. Diagram graphics are not to scale; lengths and quantities are declared input, not calculated. Native Revit schedule integration is in development. This is not structural design or fabrication approval.

## Build and run

Windows, .NET Framework 4.8, no packages or Revit installation required.

```powershell
.\build.ps1
.\build\SketchBatch.exe example.csv demo-output
```

The output directory must be new. For tests only: `.\build.ps1 -TestsOnly`. Eight geometry/rendering/validation checks pass. Use `-Compiler` to specify another compatible C# compiler.

## Input

Strict UTF-8 semicolon-delimited CSV matching `example.csv`; no quoted fields or unit suffixes. A mark is 1–40 alphanumeric/underscore/hyphen characters, unique ignoring case. Dimensions are positive finite millimetres. Quantity is a positive integer. Blank unused fields are allowed. The declared length is not checked against the sketch; verify actual centerline length, bend rules, dimensions and quantities independently.

| Shape | Required dimensions | Bend input |
| --- | --- | --- |
| L | width_mm, height_mm | axis_radius_1_mm |
| U | width_mm (lower), height_mm, upper_mm | axis_radius_1_mm (top), axis_radius_2_mm (bottom) |
| PIN180 | width_mm, left_height_mm, right_height_mm, left_tail_mm, right_tail_mm | axis_radius_1_mm (shared mandrel) |
| TIE135 | width_mm, height_mm, tail_mm | axis_radius_1_mm (three corners), axis_radius_2_mm (hook closure) |

All rows also require mark, shape, bar_diameter_mm, declared_length_mm and quantity. `D_inside = 2 × R_axis − d_bar`, `R_inside = D_inside / 2`; invalid nonpositive internal diameter is rejected. The tie uses one Ø callout and a grey mandrel circle at the closure, not duplicate diameter callouts. A U bar has two independent radius callouts. The equal pin mandrels are depicted separately. Unsupported shapes are rejected rather than substituted.

See `example.csv`. Use synthetic examples only for issues.

MIT; [license](../LICENSE). Author: Бессмельцев Николай Николаевич.
