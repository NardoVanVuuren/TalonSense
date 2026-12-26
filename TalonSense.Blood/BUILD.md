# Build and test on Windows x64

Use a **non-elevated** x64 developer PowerShell session in the repository's `TalonSense.Blood` directory. The following commands build the controller and run offline tests. They never launch the packaged controller. No supported laptop or running Acer provider is needed for the tests.

## Prerequisites

- BLOOD 0.0.21, tested with compiler revision `8cbab21a`. Put the actual `blood.exe` on PATH. Wrappers that change into a different project directory will build the wrong package.
- A Windows x64 native toolchain. The tested environment had LLVM tools including `clang`, `llvm-ar` and `lld-link`, Visual Studio 2022 Build Tools with the MSVC x64 libraries, and Windows SDK 10.0.26100.0 with the x64 UM and UCRT libraries. Make `editbin.exe` and `mt.exe` available on PATH. Use the x64 developer environment's LIB settings.
- A Windows desktop session with Segoe UI and Segoe UI Semibold. One test creates a non-activating, offscreen window. Run only trusted toolchains and build in a private local directory.

For just the app tests, change into `app` and run `blood test --engine native --release`. There is no firmware test flag.

## Full build

```powershell
$ErrorActionPreference = 'Stop'
$root = (Get-Location).Path
$build = Join-Path $root 'build'
New-Item -ItemType Directory -Path $build -Force | Out-Null
try {
    foreach ($part in 'app', 'branding') {
        Set-Location -LiteralPath (Join-Path $root $part)
        blood check
        if ($LASTEXITCODE) { throw "Check failed in $part" }
        blood lint
        if ($LASTEXITCODE) { throw "Lint failed in $part" }
        blood test --engine native
        if ($LASTEXITCODE) { throw "Debug tests failed in $part" }
        blood test --engine native --release
        if ($LASTEXITCODE) { throw "Release tests failed in $part" }
        $name = if ($part -eq 'app') { 'TalonSense' } else { 'IconTool' }
        blood build --release -o "$build\$name.exe"
        if ($LASTEXITCODE) { throw "Build failed in $part" }
    }
    Set-Location -LiteralPath $build
    Copy-Item -LiteralPath "$root\..\assets\TalonSense.ico" -Destination .\TalonSense.ico
    editbin.exe /NOLOGO /SUBSYSTEM:WINDOWS TalonSense.exe
    if ($LASTEXITCODE) { throw 'GUI subsystem failed' }
    .\IconTool.exe
    if ($LASTEXITCODE) { throw 'Resource update failed' }
    mt.exe -nologo -manifest "$root\..\src\app.manifest" '-outputresource:TalonSense.exe;#1'
    if ($LASTEXITCODE) { throw 'Manifest update failed' }
    mt.exe -nologo '-inputresource:TalonSense.exe;#1' '-out:embedded.manifest'
    if ($LASTEXITCODE) { throw 'Manifest extraction failed' }
    $manifest = Get-Content .\embedded.manifest -Raw
    if ($manifest -notmatch 'requireAdministrator' -or $manifest -notmatch 'PerMonitorV2') {
        throw 'Wrong execution level or DPI setting'
    }
    $file = Get-Item -LiteralPath .\TalonSense.exe
    if ($file.VersionInfo.ProductName -ne 'TalonSense' -or $file.VersionInfo.FileVersion -ne '0.2.1.0') {
        throw 'Version resource failed'
    }
    $file | Select-Object Name,Length
    Get-FileHash -LiteralPath .\TalonSense.exe -Algorithm SHA256
} finally {
    Set-Location -LiteralPath $root
}
```

The controller is `build\TalonSense.exe`. The BLOOD resource writer `IconTool.exe` updates the icon and version of that file in the build folder. The app has no dependency on the writer after packaging. The local build uses the Windows Universal CRT and `VCRUNTIME140.dll`. Inspect dependencies with `dumpbin.exe /DEPENDENTS build\TalonSense.exe`.

The executable is unsigned. Confirm its provenance, location and execution manifest before any authorized physical test. The packaged controller requests elevation through Windows and can perform actual hardware operations. Do not run the two editions together. Read [validation and recovery limits](VALIDATION.md) first.
