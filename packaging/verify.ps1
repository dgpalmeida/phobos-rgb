# Only on an ephemeral Windows runner.
$ErrorActionPreference = 'Stop'
if ($env:GITHUB_ACTIONS -ne 'true') { throw 'CI only' }
$target = Join-Path $env:RUNNER_TEMP 'Phobos verify'
$entry = 'HKCU:\Software\Microsoft\Windows\CurrentVersion\Uninstall\PhobosRGB.Mars_is1'
$shortcut = Join-Path ([Environment]::GetFolderPath('Programs')) 'Phobos RGB.lnk'
function Invoke-SetupCheck($file,$options) {
    $p = Start-Process -FilePath $file -ArgumentList "/VERYSILENT /SUPPRESSMSGBOXES /NORESTART $options" -Wait -PassThru -WindowStyle Hidden
    if ($p.ExitCode) { throw "Setup exit $($p.ExitCode)" }
}
Invoke-SetupCheck '.\dist\Phobos-RGB-Setup-win-x64.exe' ('/DIR="' + $target + '"')
foreach ($path in $entry,$shortcut,"$target\Phobos.exe","$target\coreclr.dll") {
    if (!(Test-Path -LiteralPath $path)) { throw "Missing $path" }
}
Invoke-SetupCheck "$target\unins000.exe" ''
foreach ($path in $entry,$shortcut,"$target\Phobos.exe","$target\unins000.exe") {
    if (Test-Path -LiteralPath $path) { throw "Uninstall left $path" }
}
