# Build the plugin and copy it and Core to NINA's per-user plugin folder. NINA must be closed (it locks the DLLs).
param([string]$Config = 'Release', [string]$Dest = "$env:LOCALAPPDATA\NINA\Plugins\3.0.0\Sky Flat Planner")
$ErrorActionPreference = 'Stop'
if (Get-Process NINA -ErrorAction SilentlyContinue) { throw 'Close NINA first' }
$root = Split-Path $PSScriptRoot -Parent
$p = Start-Process dotnet -ArgumentList 'build', "$root\src\SkyFlat.Plugin", '-c', $Config, '--nologo', '-v', 'q' -PassThru -NoNewWindow
$null = $p.Handle
if (-not $p.WaitForExit(280000)) { & taskkill /PID $p.Id /T /F | Out-Null; throw 'build timeout' }
if ($p.ExitCode -ne 0) { throw "build failed ($($p.ExitCode))" }
$out = "$root\src\SkyFlat.Plugin\bin\$Config\net8.0-windows"
New-Item -ItemType Directory -Force $Dest | Out-Null
Copy-Item "$out\SkyFlat.Plugin.dll", "$out\SkyFlat.Core.dll" -Destination $Dest -Force
Get-ChildItem $Dest -Recurse | Select-Object FullName, Length
