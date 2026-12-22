param([string]$OutputExe='WhiteDragonPet.exe')
$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    if(!(Test-Path -LiteralPath .\art\shuangli.ico)){ & .\pack-icon.ps1 }
    $assets = @("/resource:art\candidates\front-v1.png,main","/resource:art\expressions.png,expressions","/resource:art\limbs.png,limbs","/resource:art\tail.png,tail","/resource:art\disgust.png,disgust","/resource:art\turn.png,turn")
    $files = Get-ChildItem -Path 'src\*.cs' -Exclude 'Preview.cs' | ForEach-Object { $_.FullName }
    & "$fx\csc.exe" /nologo /target:winexe /unsafe+ /platform:x64 /optimize+ /codepage:65001 /win32icon:art\shuangli.ico "/out:$OutputExe" @assets /reference:System.Drawing.dll /reference:System.Windows.Forms.dll @files
    if ($LASTEXITCODE) { throw "Build failed ($LASTEXITCODE)" }
} finally { Pop-Location }
