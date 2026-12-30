param([Parameter(Mandatory)][string]$Folder)
$ErrorActionPreference = 'Stop'
if (Test-Path -LiteralPath $Folder) { throw "Use an empty destination path" }
$installer = Join-Path $env:TEMP 'innosetup-6.7.4.exe'
Invoke-WebRequest 'https://github.com/jrsoftware/issrc/releases/download/is-6_7_4/innosetup-6.7.4.exe' -OutFile $installer
if ((Get-FileHash $installer).Hash -ne 'a549929319f9120716677c685535ca4671e4b937b5fdc87e2585f32d8eb30e8c') { throw 'Inno Setup digest mismatch' }
if ((Get-AuthenticodeSignature $installer).Status -ne 'Valid') { throw 'Signature validation failed' }
$options = '/VERYSILENT /SUPPRESSMSGBOXES /NORESTART /CURRENTUSER /NOICONS /PORTABLE=1 /DIR="' + $Folder + '"'
$proc = Start-Process -FilePath $installer -ArgumentList $options -Wait -PassThru -WindowStyle Hidden
if ($proc.ExitCode -or !(Test-Path (Join-Path $Folder 'ISCC.exe'))) { throw "Inno Setup error $($proc.ExitCode)" }
