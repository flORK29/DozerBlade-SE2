# Erstellt die Block-Definition "DozerBlade/Planierschild" als Kopie der Innenlampe aus deinem Mod SDK.
param([string]$SdkPath)
$ErrorActionPreference = 'Stop'

function Find-Sdk {
    $libs = @("${env:ProgramFiles(x86)}\Steam")
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    if ($steam) {
        $libs += $steam
        $vdf = [IO.Path]::Combine($steam, 'steamapps', 'libraryfolders.vdf')
        if (Test-Path $vdf) {
            foreach ($m in [regex]::Matches([IO.File]::ReadAllText($vdf), '"path"\s+"([^"]+)"')) { $libs += $m.Groups[1].Value.Replace('\\', '\') }
        }
    }
    foreach ($lib in $libs) {
        $p = [IO.Path]::Combine($lib, 'steamapps', 'common', 'Space Engineers 2 - Mod SDK')
        if (Test-Path -LiteralPath $p) { return $p }
    }
    return Read-Host 'Mod SDK nicht gefunden. Ordner eingeben'
}
function Write-Text($path, $text) { [IO.File]::WriteAllText($path, $text, (New-Object Text.UTF8Encoding($false))) }
function Write-Json($path, $obj) { Write-Text $path (ConvertTo-Json -InputObject $obj -Depth 100) }
function Write-Meta($path, $id) { Write-Text "$path.meta" ('{"$Bundles":{"System.Runtime":"1.0.0.0","VRage":"4.0.0.3165"},"$Type":"VRage:Keen.VRage.ContentPipeline.Metafiles.MetaData","$Value":{"AssetID":"' + $id + '","InternalItems":[]}}') }
function Set-Prop($obj, $name, $value) { $obj | Add-Member -NotePropertyName $name -NotePropertyValue $value -Force }

# Ids der Innenlampe im Spiel -> Ids des 5-m-Schilds
$ids5 = [ordered]@{
    Binding = @('ae376708-2630-45c3-b65d-9ee1fd408921', '84b9182f-54e1-5ba2-b578-212dc886fc2d')
    ServerPrefab = @('227454bb-268b-4326-b7f1-1dd127b72b83', 'f2623035-06db-5c1b-9b23-a729b8e4d4d7')
    ServerComp = @('4df599f7-dea6-4f5b-b517-91e0d4aacb95', 'e5902022-a6a0-5a8b-9e6b-8decf87b4df3')
    ClientPrefab = @('cf9f3f01-a3ed-41e5-9214-7cf1af215a42', '95c67b55-f91f-55ec-b20b-ffbf7383cfb2')
    ClientComp = @('f3fa7214-4c64-4f33-8b02-456f1b1f4eea', '4276a42a-39ea-5d00-8d9c-ecdcaf59216c')
    BlockModel = @('bbd37eed-757c-4dc6-8dc9-737384a5f0dd', 'b3ddd6ee-8621-5679-bcd8-0cb9372860bb')
    Powerable = @('a600b8a2-f57f-48e1-99e1-e4676da8cfd8', 'eff13005-c84a-5dcd-b9c0-8ef0aea34e76')
}
# Ids der Innenlampe im Spiel -> Ids des 10-m-Schilds
$ids10 = [ordered]@{
    Binding = @('ae376708-2630-45c3-b65d-9ee1fd408921', '3432566a-7668-5095-bd9c-1e15e238826a')
    ServerPrefab = @('227454bb-268b-4326-b7f1-1dd127b72b83', '9a04c3f5-7bb5-550f-9c6e-30170a3caa93')
    ServerComp = @('4df599f7-dea6-4f5b-b517-91e0d4aacb95', '3ea9a103-3b41-5ec0-b259-3ba6ff6f7cbb')
    ClientPrefab = @('cf9f3f01-a3ed-41e5-9214-7cf1af215a42', '0d8ef79b-c51d-5e36-8f53-abb9e1d0ab85')
    ClientComp = @('f3fa7214-4c64-4f33-8b02-456f1b1f4eea', '11d012ae-ed07-51c4-8d29-ac9af40a6a25')
    BlockModel = @('bbd37eed-757c-4dc6-8dc9-737384a5f0dd', '22fcf248-12c7-5bb6-ae8d-41842a53704f')
    Powerable = @('a600b8a2-f57f-48e1-99e1-e4676da8cfd8', '1eb326b1-a52e-5334-b939-8cd56e84413a')
}
# Ids der Innenlampe im Spiel -> Ids des schweren 5-m-Schilds
$idsH5 = [ordered]@{
    Binding = @('ae376708-2630-45c3-b65d-9ee1fd408921', '3f631772-eb0e-5b37-ae6a-68e387776f87')
    ServerPrefab = @('227454bb-268b-4326-b7f1-1dd127b72b83', 'b5851e14-187f-50c4-90f5-86c1bb4d2c29')
    ServerComp = @('4df599f7-dea6-4f5b-b517-91e0d4aacb95', '4f56a2c3-a97b-5f5a-810a-5d59d1786f65')
    ClientPrefab = @('cf9f3f01-a3ed-41e5-9214-7cf1af215a42', '392a0277-f886-53a0-b5ac-e04e72b2935b')
    ClientComp = @('f3fa7214-4c64-4f33-8b02-456f1b1f4eea', 'b076b60c-6065-5dd3-8b15-2d835397c676')
    BlockModel = @('bbd37eed-757c-4dc6-8dc9-737384a5f0dd', 'dc4432cc-73fb-55ec-8e14-bd669032e16f')
    Powerable = @('a600b8a2-f57f-48e1-99e1-e4676da8cfd8', '5647cf5b-bff0-5d45-a17c-90dbb2fe32f5')
}
# Ids der Innenlampe im Spiel -> Ids des schweren 10-m-Schilds
$idsH10 = [ordered]@{
    Binding = @('ae376708-2630-45c3-b65d-9ee1fd408921', '21ea886f-2ff1-56c8-83df-0594e92d3e42')
    ServerPrefab = @('227454bb-268b-4326-b7f1-1dd127b72b83', 'b1e66d1f-c64d-5b1a-90c2-ff2e8626e050')
    ServerComp = @('4df599f7-dea6-4f5b-b517-91e0d4aacb95', '6ade61d3-2fdd-5455-9c23-dc56416dad01')
    ClientPrefab = @('cf9f3f01-a3ed-41e5-9214-7cf1af215a42', '09eb7b1d-b0a7-5125-ab18-cf6fca80373f')
    ClientComp = @('f3fa7214-4c64-4f33-8b02-456f1b1f4eea', '56824b5c-7dee-5b81-9eba-36a009dc67db')
    BlockModel = @('bbd37eed-757c-4dc6-8dc9-737384a5f0dd', '8c1e3551-1bdd-5d3c-bc19-d232feebd29e')
    Powerable = @('a600b8a2-f57f-48e1-99e1-e4676da8cfd8', 'a1f211c1-9958-5001-aeec-c7b99f364eee')
}
$varianten = @(
    @{ Ids = $ids5; Datei = 'GraderSchild'; Name = 'DozerBlade/Planierschild'; Modell = 'SE2Grader_Schild.model'
       ModellId = 'd441e5ba-fc21-5292-8f63-2fc5bef3298f'; Icon = '7bc81b02-66ea-5a3f-8526-3f2e04b9a013'; Art = '472d00ae-2781-55e8-a680-65b038a9d22d' },
    @{ Ids = $ids10; Datei = 'GraderSchild10'; Name = 'DozerBlade/Planierschild 10 m'; Modell = 'SE2Grader_Schild10.model'
       ModellId = 'f610d1e1-a42f-5ef8-9839-f4beb21f05d5'; Icon = 'dc87d7b6-5162-52a7-91bd-528e4ed20259'; Art = '329a3a09-0dbb-5c66-8d88-5ceacee660c4' },
    @{ Ids = $idsH5; Datei = 'GraderSchildH5'; Name = 'DozerBlade/Planierschild Heavy 5 m'; Modell = 'SE2Grader_SchildH5.model'
       ModellId = 'c654abd5-aa8f-51f9-8f01-5ba333af4ef9'; Icon = '51a13ef6-8d8c-5402-955c-92801acd1c92'; Art = '2bfe0602-4564-5dd6-a54f-7ade9845752a' },
    @{ Ids = $idsH10; Datei = 'GraderSchildH10'; Name = 'DozerBlade/Planierschild Heavy 10 m'; Modell = 'SE2Grader_SchildH10.model'
       ModellId = 'ae90369f-8235-5171-b8bf-33e377063e1d'; Icon = '2a43dcbb-8f85-535f-8d36-d968cf0dc8cd'; Art = '91e83764-e215-5088-ac80-0c49e7bcec7e' }
)
if (-not $SdkPath) { $SdkPath = Find-Sdk }
$light = [IO.Path]::Combine($SdkPath, 'GameData', 'Vanilla', 'Assets', 'Blocks', 'Lights', 'Interior', '50')
if (-not (Test-Path -LiteralPath $light)) { throw "Innenlampe nicht gefunden: $light" }
$assets = [IO.Path]::Combine((Split-Path $PSScriptRoot -Parent), 'SE2Grader', 'Assets')
$out = [IO.Path]::Combine($assets, 'Block')

function Read-Source($name) {
    $text = [IO.File]::ReadAllText([IO.Path]::Combine($light, $name))
    foreach ($pair in $ids.Values) { $text = $text.Replace($pair[0], $pair[1]) }
    return $text
}
function Save($name, $content, $key) {
    $file = [IO.Path]::Combine($out, $name)
    if ($content -is [string]) { Write-Text $file $content } else { Write-Json $file $content }
    Write-Meta $file $ids[$key][1]
}

foreach ($v in $varianten) {
$ids = $v.Ids
foreach ($c in @(@('', 'Binding'), @('_Server', 'ServerPrefab'), @('_ServerComposition', 'ServerComp'), @('_Client', 'ClientPrefab'), @('_ClientComposition', 'ClientComp'))) {
    $src = 'InteriorLight50' + $c[0] + '.partialdef'
    $text = Read-Source $src
    if (-not $text.Contains($ids[$c[1]][1])) { throw "$src hat sich geaendert (Id nicht gefunden). Schick Claude diese Meldung." }
    Save ($v.Datei + $c[0] + '.partialdef') $text $c[1]
}

# Blockmodell: unser Schild in jedem Zustand, ohne Baustufen
$bm = Read-Source 'InteriorLight50_BlockModelDefinition.partialdef' | ConvertFrom-Json
$m = $bm.'$Value'.Manipulator
Set-Prop $m 'Guid' $ids['BlockModel'][1]
foreach ($p in 'Model', 'FractureModel', 'DamagedModel') { Set-Prop $m $p ('{G}' + $v.ModellId) }
foreach ($p in 'BuildProgressModels', 'DamagedReplacementModels', 'FractureReplacementModels') { $m.PSObject.Properties.Remove($p) }
foreach ($c in @($m.Dummies.Changed)) {
    if ($c.Value.Transform) {
        Set-Prop $c.Value.Transform.Transform 'Position' ([pscustomobject]@{ X = 0.125; Y = 0.125; Z = 0.125 })
        Set-Prop $c.Value 'SupportingFracture' $null
    }
}
Save ($v.Datei + '_BlockModelDefinition.partialdef') $bm 'BlockModel'

# Block: Name, Baumenue, Befestigungspunkte an der Rueckseite
$block = Read-Source 'InteriorLight50_PointLightPowerableBlockDefinition.partialdef' | ConvertFrom-Json
$m = $block.'$Value'.Manipulator
Set-Prop $m 'Guid' $ids['Powerable'][1]
if ($m.UIData) { Set-Prop $m.UIData 'Name' $v.Name } else { Set-Prop $m 'UIData' ([pscustomobject]@{ Name = $v.Name }) }
Set-Prop $m.UIData 'Icon' ('{G}' + $v.Icon)
Set-Prop $m 'BlockKind' $v.Art
Set-Prop $m 'MountPointGeneratorSettings' ([pscustomobject]@{ Enabled = $true; Sampler = 'Circular8'; Directions = 'All' })
Save ($v.Datei + '_BlockDefinition.partialdef') $block 'Powerable'

# Materialzustaende vom Lampenmodell uebernehmen
$vanilla = [IO.Path]::Combine($light, 'Models', 'NonFractured', 'InteriorLight.model')
if (Test-Path -LiteralPath $vanilla) {
    $file = [IO.Path]::Combine($assets, 'Models', $v.Modell)
    $model = [IO.File]::ReadAllText($file) | ConvertFrom-Json
    Set-Prop $model.'$Value' 'MaterialStateOverrides' @(([IO.File]::ReadAllText($vanilla) | ConvertFrom-Json).'$Value'.MaterialStateOverrides)
    Write-Json $file $model
}
}
Write-Host 'Fertig. Alle Block-Definitionen liegen in SE2Grader\Assets\Block.' -ForegroundColor Green
