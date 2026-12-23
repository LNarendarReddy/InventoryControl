[CmdletBinding()]
param(
    [ValidateSet('UI','Installer')][string]$Mode,
    [Alias('Preview')][switch]$DryRun, [switch]$Publish
)
. "$PSScriptRoot\Release.Common.ps1"
$product = 'NSRetail'
$source = "$root\NSRetail\NSRetail"
$utility = "$source\Utilities\Utility.cs"
$setup = "$root\Setup\NSRetail\NSRetail.iss"
$installer = 'NSRetail.exe'
$uploads = [ordered]@{ 'NSRetail.exe' = 'output\NSRetail.exe' }
$currentApp = Read-Field (Read-Text $utility) 'AppVersion = "([\d.]+)"'
$interactive = !$Mode -and !$DryRun
if (!$Mode) {
    $Mode = 'UI'
    if ($interactive) {
        $choice = Read-Host "Warehouse $currentApp | 1 New release | 2 Rebuild installer | Enter to cancel"
        if ($choice -eq '2') { $Mode = 'Installer' } elseif ($choice -ne '1') { return }
    }
}
$label = Get-InstallerLabel
if (!(Confirm-Plan)) { return }
Start-Staging
Build-Application
if ((Get-FileHash "$source\BuildInfo.txt").Hash -ne (Get-FileHash "$bin\BuildInfo.txt").Hash) {
    throw 'The packaged Warehouse release notes differ from BuildInfo.txt.'
}
Build-Installer
Complete-Release
