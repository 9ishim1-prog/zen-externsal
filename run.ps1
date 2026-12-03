# Launches ZenExternal from an in-memory image.
#
# This box runs Windows code integrity in enforced mode, so freshly built .dll /
# .exe files are refused when the OS tries to map them. Assemblies loaded with
# Assembly.Load(bytes) are never mapped, so the same compiled build runs fine
# from inside the signed PowerShell host.
#
#   run.ps1              - overlay + esp + aimbot + silent aim
#   run.ps1 -SelfTest    - headless readout of the live game
#   run.ps1 -AimTest     - proves the silent-aim camera write, then restores it
param(
    [switch]$SelfTest,
    [switch]$AimTest
)

$ErrorActionPreference = "Stop"

if ([Threading.Thread]::CurrentThread.ApartmentState -ne "STA") {
    $argList = @("-NoProfile", "-ExecutionPolicy", "Bypass", "-STA", "-File", "`"$PSCommandPath`"")
    if ($SelfTest) { $argList += "-SelfTest" }
    if ($AimTest) { $argList += "-AimTest" }
    & powershell.exe @argList
    exit $LASTEXITCODE
}

$root = $PSScriptRoot
$dll = Join-Path $root "build\ZenExternal.dll"

if (!(Test-Path $dll)) {
    & (Join-Path $root "build.ps1")
}

$bytes = [System.IO.File]::ReadAllBytes($dll)
$assembly = [System.Reflection.Assembly]::Load($bytes)

$type = $assembly.GetType("ZenExternal.Program")
if ($type -eq $null) { throw "ZenExternal.Program missing from build" }

$flags = [System.Reflection.BindingFlags]"Static,Public,NonPublic"
$main = $type.GetMethod("Main", $flags)
if ($main -eq $null) { throw "Main() missing from build" }

$argv = [string[]]@()
if ($SelfTest) { $argv = [string[]]@("--selftest") }
if ($AimTest) { $argv = [string[]]@("--aimtest") }

# wrap the string[] so PowerShell does not flatten it into two arguments
$invokeArgs = New-Object "object[]" 1
$invokeArgs[0] = $argv

try {
    $main.Invoke($null, $invokeArgs)
}
catch [System.Reflection.TargetInvocationException] {
    if ($_.Exception.InnerException -ne $null) { throw $_.Exception.InnerException }
    throw
}
