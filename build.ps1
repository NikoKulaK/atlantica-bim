param(
  [Parameter(Mandatory=$true)][string]$Compiler,
  [string]$RevitDir = 'C:\Program Files\Autodesk\Revit 2023',
  [switch]$TestsOnly
)
$ErrorActionPreference='Stop'
$root=$PSScriptRoot
$build=Join-Path $root 'build'
New-Item -ItemType Directory -Force -Path $build|Out-Null
$grid=Join-Path $root 'src\GridPlan.cs'
$test=Join-Path $build 'GridTest.exe'
& $Compiler /nologo /target:exe /langversion:7.3 "/out:$test" $grid (Join-Path $root 'tests\GridTest.cs')
if($LASTEXITCODE -ne 0){throw 'Geometry test compilation failed'}
& $test
if($LASTEXITCODE -ne 0){throw 'Geometry tests failed'}
if($TestsOnly){return}
$dll=Join-Path $build 'Atlantica.Bim.dll'
& $Compiler /nologo /target:library /platform:x64 /langversion:7.3 "/out:$dll" "/r:$RevitDir\RevitAPI.dll" "/r:$RevitDir\RevitAPIUI.dll" /r:System.Windows.Forms.dll /r:System.Drawing.dll $grid (Join-Path $root 'src\SupportPreview.cs')
if($LASTEXITCODE -ne 0){throw 'Add-in compilation failed'}
Write-Host "Built $dll. No Revit or installation settings were changed."
