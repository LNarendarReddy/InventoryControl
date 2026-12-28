[CmdletBinding()]
param(
    [ValidateSet('UI','DB','Both','Installer')][string]$Mode,
    [string]$Patch,
    [string[]]$AdditionalFiles, [switch]$SkipInstaller,
    [Alias('Preview')][switch]$DryRun, [switch]$Publish
)
. "$PSScriptRoot\Release.Common.ps1"
. "$PSScriptRoot\Release.Database.ps1"
$product = 'NSRetailPOS'
$source = $posSource
$utility = "$source\Utility.cs"
$setup = "$root\Setup\NSRetailPOS\NSRetail_POS.iss"
$installer = 'NSRetailPOSInstaller.exe'
$releasedSql = "$PSScriptRoot\Prod_DB_Files\POS_update.sql"
$currentApp = Read-Field (Read-Text $utility) 'AppVersion = "([\d.]+)"'
$label = Read-Field (Read-Text $setup) '(?m)^#define MyAppVersion "([^"]+)"'
$interactive = !$Mode -and !$DryRun
if (!$Mode) {
    if ($DryRun) { $Mode = 'Installer' } else {
        Write-Host "POS $label"
        $choice = Read-Host '1 UI | 2 DB | 3 Both | 4 Build and upload installer | Enter to cancel'
        if ($choice -notmatch '^[1-4]$') { return }
        $Mode = @('UI','DB','Both','Installer')[[int]$choice-1]
    }
}
if ($Mode -eq 'Installer') {
    if ($Patch -or $AdditionalFiles -or $SkipInstaller) { throw 'Installer mode only accepts -DryRun or -Publish' }
    $uploads = [ordered]@{ $installer = "output\$installer" }
    Write-Host "$product Installer | $label"
    if ($DryRun) {
        Write-Host "Dropbox destination: $dropRoot/$installer"
        return
    }
    if ($interactive) { $Publish = $true }
    Start-Staging
    Build-Application -Solution "$root\NSRetailPOS\NSRetailPOS\NSRetailPOS.sln"
    Copy-PosInstallerTemplate
    Build-Installer -UsePreparedVersion
    Complete-Release
    return
}
$label = Get-InstallerLabel
$DBVersion = Read-Field $label '\|\|\s*([\d.]+)\s*\('
$includeUi = $Mode -in 'UI','Both'
$includeDb = $Mode -in 'DB','Both'
$uploads = [ordered]@{}
if ($includeUi) {
    $uploads['ProdAppFiles/UpdateEXEScript.bat'] = 'UpdateEXEScript.bat'
    if ($interactive) { $AdditionalFiles = (Read-Host 'Extra DLL names, comma separated (Enter for none)') -split ',' }
    foreach ($dll in @($AdditionalFiles -split ',')) {
        $dll = ([string]$dll).Trim()
        if (!$dll) { continue }
        if ($dll -notmatch '^[\w.-]+\.dll$') { throw "Expected a DLL filename, got $dll" }
        $uploads["ProdAppFiles/$dll"] = "bin\$dll"
    }
    $uploads['ProdAppFiles/NSRetailPOS.exe'] = 'bin\NSRetailPOS.exe'
} else {
    if ($AdditionalFiles) { throw 'App changes require UI or Both' }
}
if ($includeDb) {
    if ($interactive) { $Patch = Read-Host 'Reviewed SQL patch path (Enter for Prod_DB_Files\POS_update.sql)' }
    if (!$Patch) { $Patch = $releasedSql }
    $Patch = (Resolve-Path -LiteralPath $Patch).Path
    $uploads['ProdDBFiles/RunSQL.bat'] = 'RunSQL.bat'
    $uploads['ProdDBFiles/POS_update.sql'] = 'POS_update.sql'
} else {
    if ($Patch) { throw 'Database changes require DB or Both' }
}
if ($interactive) { $SkipInstaller = (Read-Host 'Include fresh installer? [Y/n]') -eq 'n' }
if (!$SkipInstaller) { $uploads[$installer] = "output\$installer" }
if (!(Confirm-Plan)) { return }
Start-Staging
if ($includeDb) {
    $sql = Read-Text $Patch
    if ($sql -match '{{(From|To)Version}}' -or !$sql.Contains("'$DBVersion'")) {
        throw "Prepare the SQL patch with explicit versions for DB $DBVersion before building."
    }
    Copy-Item -LiteralPath $Patch -Destination "$stage\POS_update.sql"
    if ($Patch -ne $releasedSql) { Register-Change $releasedSql "$stage\POS_update.sql" }
    Copy-Item "$PSScriptRoot\Prod_DB_Files\RunSQL.bat" $stage
}
$prior = "$source\bin\Release"
$pointer = "$PSScriptRoot\Artifacts\POS-$currentApp.txt"
if (Test-Path $pointer) { $prior = Read-Text $pointer }
if ($includeUi) {
    Build-Application
    # Every top-level file in ProdAppFiles is installed. Require review of changed DLLs.
    $missing = foreach ($file in Get-ChildItem -LiteralPath $bin -Filter '*.dll' -File) {
        $old = Join-Path $prior $file.Name
        if (!$uploads.Contains("ProdAppFiles/$($file.Name)") -and
            (!(Test-Path -LiteralPath $old) -or (Get-FileHash $file.FullName).Hash -ne (Get-FileHash $old).Hash)) {
            $file.Name
        }
    }
    if ($missing) {
        Write-Warning "New or changed DLLs not selected: $($missing -join ', ')"
        if ($Publish) { throw 'Review and select the required DLLs before publishing.' }
    }
    Copy-Item "$PSScriptRoot\ProdAppFiles\UpdateEXEScript.bat" $stage
    Register-Change "$PSScriptRoot\ProdAppFiles\NSRetailPOS.exe" "$bin\NSRetailPOS.exe"
    foreach ($dll in $uploads.Keys | Where-Object { $_ -like '*.dll' }) {
        Register-Change "$PSScriptRoot\$dll" "$stage\$($uploads[$dll])"
    }
} elseif (!$SkipInstaller) {
    if ((Get-FileHash "$prior\NSRetailPOS.exe").Hash -ne (Get-FileHash "$PSScriptRoot\ProdAppFiles\NSRetailPOS.exe").Hash) {
        throw 'Last Release binary differs from ProdAppFiles. Restore the released binaries first.'
    }
    Get-ChildItem -LiteralPath $prior | Where-Object { $_.Extension -notin '.mdf','.ldf' } | Copy-Item -Destination $bin -Recurse
}
if ($includeUi) {
    Write-Text "$stage\POS-$currentApp.txt" $bin
    Register-Change "$PSScriptRoot\Artifacts\POS-$currentApp.txt" "$stage\POS-$currentApp.txt"
}
if ($includeDb -or !$SkipInstaller) { New-PosDatabase }
if (!$SkipInstaller) { Build-Installer }
Complete-Release
