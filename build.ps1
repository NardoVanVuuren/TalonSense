# SPDX-License-Identifier: GPL-3.0-only
# Build from a normal Windows PowerShell prompt. Only the GUI needs elevation.
[CmdletBinding()]
param(
    [switch] $Test,
    [switch] $Demo
)

$ErrorActionPreference = 'Stop'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (!(Test-Path -LiteralPath $compiler -PathType Leaf)) {
    throw 'The x64 .NET Framework C# compiler is required.'
}
$common = @('/nologo', '/optimize+', '/warnaserror+', '/platform:x64', '/codepage:65001',
            '/r:System.Management.dll', '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll')
$core = @('..\src\Hardware.cs', '..\src\Control.cs')
$window = $core + @('..\src\Brand.cs', '..\src\Skin.cs', '..\src\Panel.cs', '..\src\Tray.cs',
                    '..\src\AssemblyInfo.cs')
$bin = Join-Path $PSScriptRoot 'build'
[void][IO.Directory]::CreateDirectory($bin)
Push-Location -LiteralPath $bin
try {
    & $compiler @common /target:exe /out:IconBuild.exe ..\src\Brand.cs ..\tools\IconBuild.cs
    if ($LASTEXITCODE) { throw 'Could not compile the icon generator.' }
    & .\IconBuild.exe
    if ($LASTEXITCODE) { throw 'Icon generation failed.' }

    & $compiler @common /target:winexe /main:TalonSense.Program /out:TalonSense.exe /win32icon:TalonSense.ico /win32manifest:..\src\app.manifest @window
    if ($LASTEXITCODE) { throw 'App build failed.' }
    Write-Output "Built $bin\TalonSense.exe"
    if ($Test -or $Demo) {
        & $compiler @common /target:exe /out:Tests.exe @core ..\tests\Tests.cs
        if ($LASTEXITCODE) { throw 'Could not compile the firmware simulation.' }
        & .\Tests.exe
        if ($LASTEXITCODE) { throw 'Firmware simulation failed.' }

        & $compiler @common /target:exe /main:TalonSense.QA /win32icon:TalonSense.ico /out:WindowTests.exe @window ..\tests\Tests.cs ..\tests\QA.cs
        if ($LASTEXITCODE) { throw 'Could not compile the window tests.' }
        & .\WindowTests.exe
        if ($LASTEXITCODE) { throw 'Window tests failed.' }
    }
    if ($Demo) {
        $ffmpeg = (Get-Command ffmpeg.exe -CommandType Application -ErrorAction Stop | Select-Object -First 1).Source
        & $compiler @common /target:exe /out:Preview.exe ..\src\Brand.cs ..\src\Skin.cs ..\tools\Preview.cs
        if ($LASTEXITCODE) { throw 'Could not compile the demo renderer.' }
        & .\Preview.exe $ffmpeg
        if ($LASTEXITCODE) { throw 'Video encoding failed.' }
        Write-Output "Demo saved to $bin\evidence\TalonSense.mp4"
    }
} finally {
    Pop-Location
}
