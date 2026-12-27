$ErrorActionPreference = 'Stop'
$framework = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319'
$compiler = Join-Path $framework 'csc.exe'
$gac = Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_MSIL'
$core = Get-ChildItem (Join-Path $env:WINDIR 'Microsoft.NET\assembly\GAC_64\PresentationCore') -Filter PresentationCore.dll -Recurse | Select-Object -First 1 -ExpandProperty FullName
$base = Get-ChildItem (Join-Path $gac 'WindowsBase') -Filter WindowsBase.dll -Recurse | Select-Object -First 1 -ExpandProperty FullName
$presentation = Join-Path $framework 'WPF\PresentationFramework.dll'
$xaml = Get-ChildItem (Join-Path $gac 'System.Xaml') -Filter System.Xaml.dll -Recurse | Select-Object -First 1 -ExpandProperty FullName
$output = Join-Path $PSScriptRoot 'RaizkinOptimizer-v1.1.exe'
$manifest = Join-Path $PSScriptRoot 'RaizkinOptimizer.manifest'
$icon = Join-Path $PSScriptRoot 'Raizkin.ico'
if (!(Test-Path -LiteralPath $icon)) { & (Join-Path $PSScriptRoot 'Build-Icon.ps1') }
$sources = @('RaizkinCore.cs', 'RaizkinPerformance.cs', 'RaizkinMotion.cs', 'RaizkinCleanup.cs', 'RaizkinGpu.cs', 'RaizkinChrome.cs', 'RaizkinDashboard.cs', 'RaizkinTheme.cs', 'RaizkinUtilities.cs', 'RaizkinTweaks.cs', 'RaizkinDescriptions.cs') | ForEach-Object { Join-Path $PSScriptRoot $_ }
& $compiler /nologo /target:winexe "/out:$output" "/win32manifest:$manifest" "/win32icon:$icon" /reference:System.dll /reference:System.Core.dll /reference:System.Management.dll /reference:System.Drawing.dll "/reference:$core" "/reference:$presentation" "/reference:$base" "/reference:$xaml" @sources
if ($LASTEXITCODE -ne 0) { throw "Compilation failed: $LASTEXITCODE" }
Get-Item -LiteralPath $output
