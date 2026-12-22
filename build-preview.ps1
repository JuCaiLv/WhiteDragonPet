$ErrorActionPreference = 'Stop'
Push-Location $PSScriptRoot
try {
    $fx = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
    $libs = @('PresentationCore','PresentationFramework','WindowsBase') | ForEach-Object { "/reference:$fx\WPF\$_.dll" }
    & "$fx\csc.exe" /nologo /target:winexe /optimize+ /codepage:65001 /out:WhiteDragonPreview.exe @libs "/reference:$fx\System.Xaml.dll" /resource:art\reference\gpt.png,reference /resource:art\candidates\front-v1.png,front src\Preview.cs
    if ($LASTEXITCODE) { throw "Build failed ($LASTEXITCODE)" }
} finally { Pop-Location }
