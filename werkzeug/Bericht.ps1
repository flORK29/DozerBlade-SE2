# Packt alles, was zur Fehlersuche noetig ist, in Spiel-Bericht.zip.
$ErrorActionPreference = 'Continue'
$root = Split-Path $PSScriptRoot -Parent
$mod  = [IO.Path]::Combine([Environment]::GetFolderPath('MyDocuments'), 'SpaceEngineers2', 'Mods', 'SE2Grader')
$tmp  = Join-Path $root 'Bericht-Dateien'
$zip  = Join-Path $root 'Spiel-Bericht.zip'
if (Test-Path -LiteralPath $tmp) { Remove-Item -LiteralPath $tmp -Recurse -Force }
New-Item -ItemType Directory -Path $tmp | Out-Null

# 1) Die zwei letzten Hauptlogs von Spiel und Editor, vollstaendig
foreach ($app in 'SpaceEngineers2', 'VRAGE3.ModEditor') {
    Get-ChildItem "$env:APPDATA/$app/Temp/Logs" -Filter '*.log' -ErrorAction SilentlyContinue |
        Where-Object { $_.Name -notmatch '_(Render12|Stats|Mission)\.log$' } | Sort-Object LastWriteTime -Descending | Select-Object -First 4 |
        ForEach-Object { try { Copy-Item -LiteralPath $_.FullName -Destination $tmp } catch { } }
}
# 2) Was der Editor aus der Mod gebaut hat
$list = @("Ordner: $mod")
$list += Get-ChildItem -LiteralPath $mod -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object { '{0,10}  {1:yyyy-MM-dd HH:mm:ss}  {2}' -f $_.Length, $_.LastWriteTime, $_.FullName.Substring($mod.Length) }
[IO.File]::WriteAllLines((Join-Path $tmp 'Mod-Dateien.txt'), [string[]]$list)
if (Test-Path -LiteralPath (Join-Path $root 'Bau-Log.txt')) { Copy-Item -LiteralPath (Join-Path $root 'Bau-Log.txt') -Destination $tmp }
$ws = @()
try { . "$PSScriptRoot/Pfade.ps1"; $lib = Split-Path (Split-Path (Find-SteamFolder 'SpaceEngineers2') -Parent) -Parent } catch { $lib = $null }
if ($lib) { $ws = Get-ChildItem "$lib/workshop/content/1133870" -Recurse -File -ErrorAction SilentlyContinue | Where-Object { $_.FullName -match 'Grader|vrgproj|Scripts' } | ForEach-Object { $_.FullName } }
[IO.File]::WriteAllLines((Join-Path $tmp 'Workshop-Dateien.txt'), [string[]]@($ws))
# 3) Block-Definitionen (klein, nur Text)
Get-ChildItem -LiteralPath "$mod/Assets/Block" -ErrorAction SilentlyContinue | Where-Object { $_.Name -like 'Grader*' } | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $tmp }
Get-ChildItem -LiteralPath "$mod/Assets/Models" -Filter '*.model*' -ErrorAction SilentlyContinue | ForEach-Object { Copy-Item -LiteralPath $_.FullName -Destination $tmp }

if (Test-Path -LiteralPath $zip) { Remove-Item -LiteralPath $zip -Force }
Compress-Archive -Path (Join-Path $tmp '*') -DestinationPath $zip
Remove-Item -LiteralPath $tmp -Recurse -Force
$content = @(Get-ChildItem -LiteralPath "$mod/Content" -Recurse -File -ErrorAction SilentlyContinue)
Write-Host "Gebaute Dateien im Ordner Content: $($content.Count)"
Write-Host "Bericht gespeichert: $zip" -ForegroundColor Green
