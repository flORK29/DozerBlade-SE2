# Sucht einen Ordner in allen Steam-Bibliotheken. / Finds a folder in all Steam libraries.
function Find-SteamFolder([string]$Name) {
    $libs = @()
    $steam = (Get-ItemProperty 'HKCU:\Software\Valve\Steam' -ErrorAction SilentlyContinue).SteamPath
    foreach ($s in @($steam, "${env:ProgramFiles(x86)}\Steam")) {
        if (-not $s) { continue }
        $libs += $s
        $vdf = [IO.Path]::Combine($s, 'steamapps', 'libraryfolders.vdf')
        if (Test-Path -LiteralPath $vdf) {
            foreach ($m in [regex]::Matches([IO.File]::ReadAllText($vdf), '"path"\s+"([^"]+)"')) { $libs += $m.Groups[1].Value.Replace('\\', '\') }
        }
    }
    foreach ($lib in $libs) {
        $p = [IO.Path]::Combine($lib, 'steamapps', 'common', $Name)
        if (Test-Path -LiteralPath $p) { return $p }
    }
    throw "In Steam nicht gefunden / not found in Steam: $Name"
}
