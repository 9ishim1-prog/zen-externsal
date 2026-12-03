# Compiles src\**\*.cs into build\ZenExternal.dll targeting .NET Framework 4.8.
# Roslyn from the installed .NET SDK is used so modern C# works while the output
# stays loadable from a trusted host (see run.ps1).
param(
    [string]$Configuration = "Release"
)

$ErrorActionPreference = "Stop"
$root = $PSScriptRoot
$outDir = Join-Path $root "build"
if (!(Test-Path $outDir)) { New-Item -ItemType Directory -Path $outDir | Out-Null }

$sdkDir = Get-ChildItem (Join-Path $env:ProgramFiles "dotnet\sdk") -Directory |
    Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
if ($sdkDir -eq $null) { throw "no .NET SDK found" }

$csc = Join-Path $sdkDir.FullName "Roslyn\bincore\csc.dll"
if (!(Test-Path $csc)) { throw "Roslyn compiler not found at $csc" }

$refDir = Join-Path ${env:ProgramFiles(x86)} "Reference Assemblies\Microsoft\Framework\.NETFramework\v4.8"
if (!(Test-Path $refDir)) { throw "no .NET Framework 4.8 reference assemblies installed" }

$refs = @("mscorlib", "System", "System.Core", "System.Drawing", "System.Windows.Forms") |
    ForEach-Object { "/reference:$refDir\$_.dll" }

$sources = Get-ChildItem (Join-Path $root "src") -Recurse -Filter *.cs |
    ForEach-Object { $_.FullName }

$out = Join-Path $outDir "ZenExternal.dll"
$cscArgs = @(
    $csc,
    "-nologo",
    "-nostdlib+",
    "-langversion:latest",
    "-target:exe",
    "-platform:x64",
    "-optimize+",
    "-deterministic",
    "-debug-",
    "-warn:1",
    "-out:$out"
) + $refs + $sources

Write-Host "compiling $($sources.Count) files -> $out"
$output = & dotnet @cscArgs 2>&1
if ($LASTEXITCODE -ne 0) {
    $output | ForEach-Object { Write-Host $_ }
    throw "build failed"
}
$output | Where-Object { $_ -match "warning" } | ForEach-Object { Write-Host $_ }

$info = Get-Item $out
Write-Host ("built {0}  {1:n0} bytes  {2}" -f $info.Name, $info.Length, (Get-Date -Format "HH:mm:ss"))
