# Baut die Mod mit dem Bauprogramm des SDK, ganz ohne Editor, und legt sie fertig in den Mods-Ordner.
$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot -Parent
$mods = [IO.Path]::Combine([Environment]::GetFolderPath('MyDocuments'), 'SpaceEngineers2', 'Mods')
$mod  = [IO.Path]::Combine($mods, 'SE2Grader')
$log  = Join-Path $root 'Bau-Log.txt'
$stage = [IO.Path]::Combine([IO.Path]::GetTempPath(), 'SE2Grader-' + [guid]::NewGuid().ToString('N'), 'SE2Grader')
try {
    . "$PSScriptRoot/Pfade.ps1"
    $sdk = Find-SteamFolder 'Space Engineers 2 - Mod SDK'
    if (Get-Process -Name 'VRage.Editor', 'SpaceEngineers2' -ErrorAction SilentlyContinue) { throw 'Bitte zuerst den Editor und das Spiel schliessen.' }
    $builder = [IO.Path]::Combine($sdk, 'Editor', 'VRage.ContentPipeline.Builder.exe')
    if (-not (Test-Path -LiteralPath $builder)) { throw "Bauprogramm nicht gefunden: $builder" }

    & "$PSScriptRoot/Block-erstellen.ps1" -SdkPath $sdk
    New-Item -ItemType Directory -Force -Path (Split-Path $stage -Parent) | Out-Null
    Copy-Item -LiteralPath "$root/SE2Grader" -Destination $stage -Recurse     # ohne Scripts: die uebersetzt nur das Spiel
    $common = @('--project', (Join-Path $stage 'SE2Grader.vrgproj'), '--globalProjectDirs', (Join-Path $sdk 'GameData'), '--globalAssemblyDirs', (Join-Path $sdk 'Editor'))

    Set-Content -LiteralPath $log -Value "Bau vom $(Get-Date)"
    $step = 0
    foreach ($extra in @(@(), @('--generateCaches', '--metadata'))) {
        $step++
        Write-Host "Baue, Schritt $step von 2 ... (kann ein paar Minuten dauern)" -ForegroundColor Yellow
        $all = $common + $extra
        $ErrorActionPreference = 'Continue'
        $out = @(& $builder @all 2>&1 | ForEach-Object { [string]$_ })
        $code = $LASTEXITCODE
        $ErrorActionPreference = 'Stop'
        Add-Content -LiteralPath $log -Value (@("=== Schritt $step, Code $code") + $out)
        if ($code -ne 0) { Write-Host "  Bauprogramm meldet Code $code" -ForegroundColor Yellow }
    }

    $content = Join-Path $stage 'Content'
    $files = @(Get-ChildItem -LiteralPath $content -Recurse -File -ErrorAction SilentlyContinue | ForEach-Object { $_.Name })
    Add-Content -LiteralPath $log -Value (@('=== Gebaute Dateien') + $files)
    foreach ($need in 'SE2Grader_Schild.vrm', 'GraderSchild_BlockDefinition.def', 'GraderBlockKindDefinition.def', 'SE2Grader_Schild_200.png',
        'SE2Grader_Schild10.vrm', 'GraderSchild10_BlockDefinition.def', 'Grader10BlockKindDefinition.def', 'SE2Grader_Schild10_200.png',
        'SE2Grader_SchildH5.vrm', 'GraderSchildH5_BlockDefinition.def', 'GraderH5BlockKindDefinition.def', 'SE2Grader_SchildH5_200.png',
        'SE2Grader_SchildH10.vrm', 'GraderSchildH10_BlockDefinition.def', 'GraderH10BlockKindDefinition.def', 'SE2Grader_SchildH10_200.png',
        'contentcache.vrb', 'definitionsets.vrb') {
        if ($files -notcontains $need) { throw "Nicht gebaut: $need. Schick Claude die Datei $log" }
    }

    if (Test-Path -LiteralPath $mod) {
        $backup = Join-Path $root ('Alte-Mod-' + (Get-Date -Format 'yyyyMMdd-HHmmss'))
        Copy-Item -LiteralPath $mod -Destination $backup -Recurse
        Remove-Item -LiteralPath $mod -Recurse -Force
        Write-Host "Bisherige Fassung gesichert: $backup"
    }
    New-Item -ItemType Directory -Force -Path $mods | Out-Null
    Copy-Item -LiteralPath $stage -Destination $mod -Recurse
    Copy-Item -LiteralPath "$PSScriptRoot/Scripts" -Destination "$mod/Scripts" -Recurse
    Write-Host "Fertig: $($files.Count) Dateien gebaut. Mod liegt in $mod" -ForegroundColor Green
} catch { Write-Host "FEHLER: $($_.Exception.Message)" -ForegroundColor Red }
finally { Remove-Item -LiteralPath (Split-Path $stage -Parent) -Recurse -Force -ErrorAction SilentlyContinue }
