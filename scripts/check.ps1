# Project check: builds the plugin (with Core) and runs the unit tests. No `make` on this machine, so this stands in for `make check`.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
function Run($what, $dotnetArgs) {
    $p = Start-Process dotnet -ArgumentList $dotnetArgs -PassThru -NoNewWindow
    $null = $p.Handle
    if (-not $p.WaitForExit(280000)) { & taskkill /PID $p.Id /T /F | Out-Null; throw "$what timeout" }
    if ($p.ExitCode -ne 0) { throw "$what failed ($($p.ExitCode))" }
}
Run 'build'  @('build', "$root\src\SkyFlat.Plugin", '-c', 'Release', '--nologo', '-v', 'q')
Run 'tests'  @('test', "$root\tests\SkyFlat.Core.Tests", '--nologo', '-v', 'q')
'check passed'

