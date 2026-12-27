$dir = $PSScriptRoot
$ps1 = Join-Path $dir "TopHitsIsland.ps1"
$programs = Join-Path $env:APPDATA "Microsoft\Windows\Start Menu\Programs"
$lnkPath = Join-Path $programs "Lesyevalist.lnk"

$ws = New-Object -ComObject WScript.Shell
$s = $ws.CreateShortcut($lnkPath)
$s.TargetPath = "C:\Windows\System32\WindowsPowerShell\v1.0\powershell.exe"
$s.Arguments = "-STA -NoProfile -ExecutionPolicy Bypass -WindowStyle Hidden -File `"$ps1`""
$s.WorkingDirectory = $dir
$s.WindowStyle = 7
$s.Description = "Lesyevalist - Touchpad Kenar Kontrolu + Turkiye Top 100 Muzik Calar"
$s.Save()

Write-Host "Baslat Menusu kisayolu olusturuldu: $lnkPath"
Write-Host "Artik Baslat Menusu'nden 'Lesyevalist' yazarak acabilirsin."
