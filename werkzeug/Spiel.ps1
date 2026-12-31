$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$mods = [IO.Path]::Combine([Environment]::GetFolderPath('MyDocuments'), 'SpaceEngineers2', 'Mods')
$mod  = [IO.Path]::Combine($mods, 'SE2Grader')

function Remove-Scripts { if (Test-Path -LiteralPath "$mod/Scripts") { Remove-Item -LiteralPath "$mod/Scripts" -Recurse -Force } }
function Add-Scripts { Remove-Scripts; Copy-Item -LiteralPath "$PSScriptRoot/Scripts" -Destination "$mod/Scripts" -Recurse }

# Das Spiel findet lokale Mods nur ueber diese Liste (sonst traegt sie der Mod Hub ein).
function Register-Mod {
    $id = 'e7c56b4e-2156-402c-b7d3-9beb44556a7e'
    $index = [IO.Path]::Combine($env:APPDATA, 'SpaceEngineers2', 'Temp', 'LocalMods', 'ModIndex')
    $doc = $null
    if (Test-Path -LiteralPath $index) {
        $text = [IO.File]::ReadAllText($index)
        try { $doc = $text | ConvertFrom-Json } catch { throw "Die Mod-Liste hat ein unbekanntes Format: $index" }
        if (-not $doc.'$Value') { throw "Die Mod-Liste hat einen unbekannten Aufbau: $index" }
        Copy-Item -LiteralPath $index -Destination (Join-Path $root 'ModIndex-Sicherung.txt') -Force
    } else {
        $doc = '{"$Bundles":{"System.Runtime":"1.0.0.0","VRage":"4.1.1.97"},"$Type":"VRage:Keen.VRage.Core.Project.ModIndex","$Value":{"Projects":{}}}' | ConvertFrom-Json
        New-Item -ItemType Directory -Force -Path (Split-Path $index -Parent) | Out-Null
    }
    # Aufbau im Spiel: "Projects": { "<Mod-Id>": "<Ordner>" }
    $list = [ordered]@{}
    foreach ($e in @($doc.'$Value'.Projects | Where-Object { $_ })) {
        $names = @($e.PSObject.Properties | ForEach-Object { $_.Name })
        if ($names -contains '$Key') { $list[[string]$e.'$Key'] = $e.'$Value' }
        elseif ($names -contains 'Key') { $list[[string]$e.Key] = $e.Value }   # beschaedigte Liste der ersten Fassung
        else { foreach ($n in $names) { $list[$n] = $e.$n } }
    }
    if ($list.Contains($id)) { Write-Host "Bisher eingetragen: $($list[$id])" }
    $list[$id] = $mod
    $doc.'$Value' | Add-Member -NotePropertyName 'Projects' -NotePropertyValue ([pscustomobject]$list) -Force
    [IO.File]::WriteAllText($index, (ConvertTo-Json -InputObject $doc -Depth 20), (New-Object Text.UTF8Encoding($false)))
    Write-Host "Mod angemeldet: $mod  (Mods in der Liste: $($list.Count))"
}

try {
    . "$PSScriptRoot/Pfade.ps1"
    $game = [IO.Path]::Combine((Find-SteamFolder 'SpaceEngineers2'), 'Game2')
    if (-not (Test-Path -LiteralPath "$mod/SE2Grader.vrgproj")) { throw 'Zuerst 1-Mod-bauen.bat ausfuehren.' }
    if (Get-Process -Name 'VRage.Editor', 'SpaceEngineers2' -ErrorAction SilentlyContinue) { throw 'Bitte zuerst den Editor und das Spiel schliessen.' }
    if (-not (Get-ChildItem -LiteralPath "$mod/Content" -Recurse -Filter 'SE2Grader_Schild.vrm' -ErrorAction SilentlyContinue)) { throw 'Die Mod ist nicht vollstaendig gebaut. Zuerst 1-Mod-bauen.bat ausfuehren.' }
    Add-Scripts
    Register-Mod
    # Die Mod wird direkt mit dem Spiel geladen, zusammen mit den Spieldaten. Sie muss dann in keiner Mod-Liste stehen.
    $vanilla = [IO.Path]::Combine((Split-Path $game -Parent), 'GameData', 'Vanilla', 'Vanilla.vrgproj')
    if (-not (Test-Path -LiteralPath $vanilla)) { throw "Spieldaten nicht gefunden: $vanilla" }
    $arguments = '-loadScripts "-projectPaths:{0};{1}\SE2Grader.vrgproj"' -f $vanilla, $mod
    Start-Process -FilePath "$game\SpaceEngineers2.exe" -ArgumentList $arguments -WorkingDirectory $game
    Write-Host 'Spiel startet mit Skripten.' -ForegroundColor Green
} catch { Write-Host "FEHLER: $($_.Exception.Message)" -ForegroundColor Red }
