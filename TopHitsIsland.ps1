param(
    [switch]$CompileCheck
)

$ErrorActionPreference = 'Stop'
try {
    Add-Type -AssemblyName PresentationFramework
    Add-Type -AssemblyName PresentationCore
    Add-Type -AssemblyName WindowsBase
    Add-Type -AssemblyName System.Windows.Forms
    Add-Type -AssemblyName System.Drawing
    Add-Type -AssemblyName System.Xaml

    $refs = @(
        [System.Windows.Application].Assembly.Location,
        [System.Windows.Media.MediaPlayer].Assembly.Location,
        [System.Windows.DependencyObject].Assembly.Location,
        [System.Windows.Forms.NotifyIcon].Assembly.Location,
        [System.Drawing.Bitmap].Assembly.Location,
        [System.Xaml.XamlServices].Assembly.Location
    )

    $code = Get-Content -LiteralPath (Join-Path $PSScriptRoot "TopHitsIsland.cs") -Raw -Encoding UTF8
    Add-Type -TypeDefinition $code -ReferencedAssemblies $refs

    if ($CompileCheck) {
        Write-Output "COMPILE_OK"
        exit 0
    }

    [TopHitsIsland.Program]::Run($PSScriptRoot, $PSCommandPath) | Out-Null
} catch {
    $_.Exception.ToString() | Out-File -FilePath (Join-Path $PSScriptRoot "error.log") -Encoding UTF8
    if ($CompileCheck) { Write-Error $_.Exception.ToString() }
    exit 1
}
