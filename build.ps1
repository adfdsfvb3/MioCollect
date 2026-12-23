param([string]$Game=$env:MIO_GAME_DIR)
$ErrorActionPreference='Stop'
Set-Location -LiteralPath $PSScriptRoot
$csc=Get-ChildItem 'C:\Program Files*\Microsoft Visual Studio\2022\*\MSBuild\Current\Bin\Roslyn\csc.exe' | Select-Object -First 1
$rt=Get-ChildItem 'C:\Program Files\dotnet\shared\Microsoft.NETCore.App\8.0.*' | Sort-Object { [version]$_.Name } -Descending | Select-Object -First 1
if(!$csc -or !$rt){throw 'Requires VS2022 Roslyn and .NET 8 x64'}
$manifest=Get-Content -Raw src/runtime-compatibility.json | ConvertFrom-Json
$libs=@(Get-ChildItem "$($rt.FullName)\System*.dll","$($rt.FullName)\netstandard.dll","$($rt.FullName)\mscorlib.dll")
foreach($entry in $manifest.files | Select-Object -Skip 1) {
    if ($Game) {
        $path=Join-Path $Game $entry.path
    } elseif ($entry.path.StartsWith('mods/')) {
        $path='research/mio-modding-api-203/MioModdingApi.dll'
    } else {
        $path=Join-Path 'research/mod-loader-203' $entry.path
    }
    if (!(Test-Path -LiteralPath $path)) {throw "Missing $path. Supply -Game with the MIO directory containing Loader/API 2.0.3."}
    if ((Get-FileHash -LiteralPath $path).Hash -ne $entry.sha256) {throw "Unsupported dependency $path"}
    $libs+=Get-Item -LiteralPath $path
}
$refs=$libs | Where-Object Name -NotLike "*.Native.dll" | ForEach-Object { "/r:$($_.FullName)" }
$files=Get-ChildItem src\*.cs | ForEach-Object FullName
& $csc.FullName /nologo /noconfig /nostdlib /unsafe /target:library /optimize+ /deterministic /langversion:12 /nullable:enable /utf8output /codepage:65001 /resource:catalog.tsv,catalog.tsv /resource:regions.tsv,regions.tsv /resource:zones.tsv,zones.tsv /resource:src\runtime-compatibility.json,MioCollect.runtime-compatibility.json /out:dist\MioCollect\MioCollect.dll @refs @files
if($LASTEXITCODE){throw 'Compilation failed'}
Get-FileHash .\dist\MioCollect\MioCollect.dll
