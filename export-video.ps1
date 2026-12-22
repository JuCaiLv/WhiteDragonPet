param([string]$Executable="WhiteDragonPet.exe",[string]$VideoPath="preview\Shuangli.mp4",[switch]$NewMoves)
$ErrorActionPreference='Stop'
Push-Location $PSScriptRoot
try {
    $ffmpeg = Get-ChildItem -Path '.\tools\encoder\imageio_ffmpeg\binaries\ffmpeg*.exe' | Select-Object -First 1
    if(!$ffmpeg){ throw "Install imageio-ffmpeg into tools/encoder first" }
    $target = Join-Path $PSScriptRoot $VideoPath
    $encoder = New-Object System.Diagnostics.Process
    $encoder.StartInfo.FileName = $ffmpeg.FullName
    $encoder.StartInfo.Arguments = '-v error -f rawvideo -pix_fmt bgra -s 528x816 -r 60 -i pipe:0 -an -c:v libx264 -threads 4 -preset veryfast -crf 16 -pix_fmt yuv420p -movflags +faststart -y "' + $target + '"'
    $encoder.StartInfo.RedirectStandardInput = $true
    $encoder.StartInfo.UseShellExecute=$false
    $encoder.StartInfo.CreateNoWindow=$true
    $proc=New-Object System.Diagnostics.Process
    $proc.StartInfo.FileName = Join-Path $PSScriptRoot $Executable
    $proc.StartInfo.Arguments = if($NewMoves){'--video new'}else{'--video'}
    $proc.StartInfo.RedirectStandardOutput=$true
    $proc.StartInfo.UseShellExecute=$false
    $proc.StartInfo.CreateNoWindow=$true
    [void]$encoder.Start()
    try {
        [void]$proc.Start()
        $proc.StandardOutput.BaseStream.CopyTo($encoder.StandardInput.BaseStream)
        $proc.WaitForExit()
    } finally {
        $encoder.StandardInput.Close()
        $encoder.WaitForExit()
    }
    if($encoder.ExitCode -ne 0 -or $proc.ExitCode -ne 0){throw 'Video export failed'}
    Get-Item -LiteralPath $target
} finally {Pop-Location}
