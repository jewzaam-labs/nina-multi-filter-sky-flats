# Project check: builds the plugin (with Core) and runs the unit tests; -Coverage also enforces the Core line-coverage gate.
param([switch]$Coverage)
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
function Run($what, $dotnetArgs) {
    $p = Start-Process dotnet -ArgumentList $dotnetArgs -PassThru -NoNewWindow
    $null = $p.Handle
    if (-not $p.WaitForExit(280000)) { & taskkill /PID $p.Id /T /F | Out-Null; throw "$what timeout" }
    if ($p.ExitCode -ne 0) { throw "$what failed ($($p.ExitCode))" }
}
if ($Coverage) {
    Run 'coverage' @('test', "$root\tests\NinaMultiFilterSkyFlats.Core.Tests", '--nologo', '-v', 'q', '-p:CollectCoverage=true', '-p:Include=[NinaMultiFilterSkyFlats.Core]*', '-p:Threshold=90', '-p:ThresholdType=line', "-p:CoverletOutput=$root\tests\NinaMultiFilterSkyFlats.Core.Tests\coverage.json")
    'coverage passed'
    return
}
Run 'build'  @('build', "$root\src\NinaMultiFilterSkyFlats", '-c', 'Release', '--nologo', '-v', 'q')
Run 'tests'  @('test', "$root\tests\NinaMultiFilterSkyFlats.Core.Tests", '--nologo', '-v', 'q')
'check passed'