# Run with PowerShell 7.6+ after building the Release package. No running game needed.
param([string]$Package)

$ErrorActionPreference = 'Stop'
$root = Split-Path $PSScriptRoot
if (!$Package) {
    $version = (Get-Content "$root/Plugin/VERSION.txt" -Raw).Trim()
    $Package = "$root/Plugin/release/DynamicMaps-$version.zip"
}

function Read-PackageText($entry) {
    $reader = [IO.StreamReader]::new($entry.Open())
    try { $reader.ReadToEnd() } finally { $reader.Dispose() }
}

$archive = [IO.Compression.ZipFile]::OpenRead((Resolve-Path $Package))
try {
    $client = 'BepInEx/plugins/mpstark-dynamicmaps/'
    $server = 'SPT_Runtime/user/mods/mpstark-dynamicmaps/'
    foreach ($path in @("${client}DynamicMaps.dll", "${server}mpstark-dynamicmaps.dll", "${server}config.json")) {
        if (!$archive.GetEntry($path)) { throw "Missing $path" }
    }
    $stream = $archive.GetEntry("${client}DynamicMaps.dll").Open()
    $bytes = [IO.MemoryStream]::new()
    try {
        $stream.CopyTo($bytes)
        $assembly = [Reflection.Assembly]::Load($bytes.ToArray())
    } finally {
        $stream.Dispose()
        $bytes.Dispose()
    }

    $type = $assembly.GetType('DynamicMaps.MapText', $true)
    $langEnum = $assembly.GetType('DynamicMaps.ELanguageMode', $true)
    $flags = [Reflection.BindingFlags]'Static,NonPublic'
    $setCulture = $type.GetMethod('SetCulture', $flags)
    $setLanguageMode = $type.GetMethod('SetLanguageMode', $flags)
    $get = $type.GetMethod('Get', $flags)
    $reader = [IO.StreamReader]::new($assembly.GetManifestResourceStream('DynamicMaps.Chinese.json'))
    try { $catalog = $reader.ReadToEnd() | ConvertFrom-Json -AsHashtable } finally { $reader.Dispose() }

    $null = $setLanguageMode.Invoke($null, @([Enum]::Parse($langEnum, 'Auto')))
    foreach ($code in @('ch', 'CH', 'zh', 'zh-CN', 'zh_Hans', 'zh-TW')) {
        $null = $setCulture.Invoke($null, @($code))
        if ($get.Invoke($null, @('Select a Map')) -cne '选择地图') { throw "Chinese failed for $code" }
        if ($get.Invoke($null, @('Unlisted addon')) -cne 'Unlisted addon') { throw 'Missing-key fallback failed' }
    }
    foreach ($key in $catalog.Keys) {
        if (!$catalog[$key] -or $get.Invoke($null, @($key)) -cne $catalog[$key]) { throw "Translation failed for $key" }
    }
    foreach ($code in @('en', 'ru', 'fr', 'jp', 'kr', 'de', 'es-mx', 'unknown', '', $null)) {
        $null = $setCulture.Invoke($null, @('ch'))
        $null = $setCulture.Invoke($null, @($code))
        foreach ($key in $catalog.Keys) {
            if ($get.Invoke($null, @($key)) -cne $key) { throw "English fallback failed for $code and $key" }
        }
    }

    $null = $setCulture.Invoke($null, @('en'))
    $null = $setLanguageMode.Invoke($null, @([Enum]::Parse($langEnum, 'Chinese')))
    if ($get.Invoke($null, @('Enabled')) -cne '已启用') { throw 'Manual Chinese override failed' }
    $null = $setCulture.Invoke($null, @('ch'))
    $null = $setLanguageMode.Invoke($null, @([Enum]::Parse($langEnum, 'English')))
    if ($get.Invoke($null, @('Enabled')) -cne 'Enabled') { throw 'Manual English override failed' }
    $null = $setLanguageMode.Invoke($null, @([Enum]::Parse($langEnum, 'Auto')))

    $maps = @($archive.Entries | Where-Object FullName -like "${client}Maps/*.jsonc")
    if ($maps.Count -ne (Get-ChildItem "$root/Plugin/Resources/Maps" -Recurse -Filter '*.jsonc').Count) {
        throw 'Unexpected number of bundled maps'
    }
    $count = 0
    foreach ($entry in $maps) {
        $map = Read-PackageText $entry | ConvertFrom-Json -AsHashtable
        foreach ($name in @($map.DisplayName) + $map.MapInternalNames) {
            if (!$catalog.ContainsKey($name)) { throw "Missing map name $name" }
        }
        foreach ($item in $map.Labels + $map.StaticMarkers) {
            if (!$catalog.ContainsKey($item.Text)) { throw "Missing map text $($item.Text)" }
            $count++
        }
        foreach ($image in $map.Layers.Values + $map.StaticMarkers) {
            if (!$archive.GetEntry($client + $image.ImagePath)) { throw "Missing image $($image.ImagePath)" }
        }
    }

    $source = Get-Content "$root/Plugin/Config/Settings.cs" -Raw
    $settings = [regex]::Matches($source, 'config\.Bind\(\s*\w+,\s*"([^"]+)"')
    $descriptions = [regex]::Matches($source, 'new ConfigDescription\(\s*"([^"]+)"')
    $sections = [regex]::Matches($source, 'private const string \w+ = "([^"]+)"')
    foreach ($match in @($settings) + @($descriptions) + @($sections)) {
        $key = $match.Groups[1].Value
        if (!$catalog.ContainsKey($key)) { throw "Missing setting text $key" }
    }
    foreach ($uiKey in @('Auto', 'Chinese', 'English', 'Enabled', 'Disabled', 'Clear', 'Reset', 'Cancel', 'Not set', 'Press any key combination', 'Red', 'Green', 'Blue', 'Alpha', 'Plugin / mod settings', 'Normal settings', 'Keyboard shortcuts', 'Advanced settings', 'Debug info', 'Open Log', 'Close', 'Search: ', 'Collapse All', 'Expand All')) {
        if (!$catalog.ContainsKey($uiKey)) { throw "Missing F12 UI text $uiKey" }
    }
    Write-Output "Passed: $($maps.Count) maps, $count labels and markers, $($settings.Count) fixed settings, $($catalog.Count) entries."
} finally {
    $archive.Dispose()
}
