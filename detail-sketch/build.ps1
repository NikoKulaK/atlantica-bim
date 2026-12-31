param([string]$Compiler="$env:WINDIR\Microsoft.NET\Framework64\v4.0.30319\csc.exe",[switch]$TestsOnly)
$ErrorActionPreference='Stop'
if(!(Test-Path -LiteralPath $Compiler)){throw 'Specify a C# compiler with -Compiler.'}
$dir=Join-Path $PSScriptRoot 'build'
New-Item -ItemType Directory -Force -Path $dir|Out-Null
& $Compiler /nologo /target:exe /r:System.Drawing.dll /r:System.dll /r:System.Core.dll /out:"$dir\SketchTest.exe" "$PSScriptRoot\DetailSketch.cs" "$PSScriptRoot\SketchTest.cs"
if($LASTEXITCODE -ne 0){throw 'Test compilation failed.'}
$test=Join-Path $dir ("test-" + [Guid]::NewGuid().ToString('N'))
& "$dir\SketchTest.exe" $test
if($LASTEXITCODE -ne 0){throw 'Tests failed.'}
if($TestsOnly){exit 0}
& $Compiler /nologo /target:exe /r:System.Drawing.dll /r:System.dll /r:System.Core.dll /out:"$dir\SketchBatch.exe" "$PSScriptRoot\DetailSketch.cs" "$PSScriptRoot\SketchBatch.cs"
if($LASTEXITCODE -ne 0){throw 'Batch compilation failed.'}
Write-Output 'Built SketchBatch.exe; run it with example.csv and a new output directory.'