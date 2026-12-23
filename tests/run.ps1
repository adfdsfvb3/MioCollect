param([string]$Game=$env:MIO_GAME_DIR)
$ErrorActionPreference='Stop'
Push-Location -LiteralPath (Join-Path $PSScriptRoot '..')
try {
    . .\build.ps1 -Game $Game
    & $csc.FullName /nologo /noconfig /nostdlib /unsafe /target:exe /langversion:12 /nullable:enable /utf8output /codepage:65001 /resource:catalog.tsv,catalog.tsv /resource:regions.tsv,regions.tsv /resource:zones.tsv,zones.tsv /out:tests\Checks.dll @refs src\Tracker.cs src\Controls.cs tests\Checks.cs
    if($LASTEXITCODE){throw 'Test compilation failed'}
    '{"runtimeOptions":{"tfm":"net8.0","framework":{"name":"Microsoft.NETCore.App","version":"8.0.0"}}}' | Set-Content tests\Checks.runtimeconfig.json -Encoding utf8NoBOM
    dotnet .\tests\Checks.dll
    if($LASTEXITCODE){throw 'Checks failed'}
} finally { Pop-Location }
