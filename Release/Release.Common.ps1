$ErrorActionPreference = 'Stop'
if ($PSVersionTable.PSEdition -eq 'Desktop') {
    Import-Module "$PSHOME\Modules\Microsoft.PowerShell.Utility\Microsoft.PowerShell.Utility.psd1"
}
Set-StrictMode -Version Latest
$root = Split-Path $PSScriptRoot
$posSource = "$root\NSRetailPOS\NSRetailPOS\NSRetailPOS"
$dropRoot = '/NSRetail/NSRetail_Build_Drops/ProdWANBuilds'

$pf = [Environment]::GetFolderPath('ProgramFilesX86')

function Read-Text($file) { [IO.File]::ReadAllText($file) }
function Write-Text($file, $text, $original = $null) {
    $bom = $original -and [IO.File]::ReadAllBytes($original)[0] -eq 239
    [IO.File]::WriteAllText($file, $text, [Text.UTF8Encoding]::new($bom))
}
function Read-Field($text, $pattern) {
    $hits = [regex]::Matches($text, $pattern)
    if ($hits.Count -ne 1) { throw "Expected one match for $pattern" }
    $hits[0].Groups[1].Value
}
function Get-InstallerLabel {
    $value = Read-Field (Read-Text $setup) '(?m)^#define MyAppVersion "([^"]+)"'
    if ($value -notmatch ('^' + [regex]::Escape($currentApp) + '(?=\s|\()')) {
        throw "Prepared setup version '$value' does not match app version $currentApp. Check $setup."
    }
    $value
}
function Confirm-Plan {
    Write-Host "$product $Mode | $label"
    Write-Host "Dropbox destinations under $dropRoot"
    $uploads.Keys | ForEach-Object { Write-Host "  $_" }
    Write-Host 'Cloud version updates are manual.'
    if ($DryRun) { return $false }
    if ($interactive -and !$Publish) {
        $script:Publish = (Read-Host 'Upload after validation? [y/N]') -eq 'y'
    }
    if ($Publish) {
        return (Read-Host 'Type PUBLISH to build, update local files and upload to Dropbox') -ceq 'PUBLISH'
    }
    if ($interactive) { return (Read-Host 'Build locally without changing release versions? [y/N]') -eq 'y' }
    return $true
}
function Start-Staging {
    $script:stage = "$PSScriptRoot\Artifacts\$product-$(Get-Date -Format yyyyMMdd-HHmmss)-$([guid]::NewGuid().ToString('N').Substring(0,6))"
    $script:bin = "$stage\bin"
    New-Item -ItemType Directory -Path $bin,"$stage\backup","$stage\output" | Out-Null
    Write-Host "Build directory: $stage"
    $script:changes = @{}
    $script:hashes = @{}
}
function Register-Change($destination, $sourceFile) {
    $changes[$destination] = $sourceFile
    if (Test-Path -LiteralPath $destination) {
        $hashes[$destination] = (Get-FileHash -LiteralPath $destination).Hash
        Copy-Item -LiteralPath $destination -Destination "$stage\backup\$(Split-Path $destination -Leaf)"
    }
}
function Build-Application([string]$Solution) {
    $msbuild = & "$pf\Microsoft Visual Studio\Installer\vswhere.exe" -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\**\Bin\MSBuild.exe' | Select-Object -First 1
    if (!$msbuild) { throw 'MSBuild not found' }
    Write-Host "Compiling $product in Release configuration"
    $project = if ($Solution) { $Solution } else { "$source\$product.csproj" }
    $platform = if ($Solution) { 'Any CPU' } else { 'AnyCPU' }
    & $msbuild $project /t:Rebuild /nologo /v:quiet /p:Configuration=Release "/p:Platform=$platform" /p:PostBuildEvent= "/p:OutDir=$bin" "/p:RetailProduct=$product" "/p:CustomAfterMicrosoftCommonTargets=$PSScriptRoot\Release.targets" *> "$stage\msbuild.log"
    if ($LASTEXITCODE -or !(Test-Path "$bin\$product.exe")) {
        Get-Content "$stage\msbuild.log" -Tail 10 | Out-Host
        throw "Build failed. See $stage\msbuild.log"
    }
    if (!$Solution -and $product -eq 'NSRetailPOS' -and (Read-Text "$bin\$product.exe.config") -notmatch 'SQLEXPRESS') {
        throw 'Expected the SQLEXPRESS Release configuration'
    }
}
function Build-Installer([switch]$UsePreparedVersion) {
    $iss = Read-Text $setup
    $relative = Read-Field $iss '(?im)^source: "([^"]+\\bin\\Release\\\*)"'
    Write-Text "$stage\staging.iss" ($iss.Replace($relative,"$bin\*")) $setup
    Write-Host "Building $installer"
    & "$pf\Inno Setup 6\ISCC.exe" /Q "/O$stage\output" "$stage\staging.iss" *> "$stage\installer.log"
    $output = "$stage\output\$installer"
    if ($LASTEXITCODE -or !(Test-Path -LiteralPath $output -PathType Leaf) -or
        (!$UsePreparedVersion -and (Get-Item -LiteralPath $output).VersionInfo.ProductVersion.Trim() -ne $label)) {
        throw "Installer build failed. See $stage\installer.log"
    }
    Register-Change "$(Split-Path $setup)\Output\$installer" $output
}

function Complete-Release {
    $summary = foreach ($entry in $uploads.GetEnumerator()) {
        $file = "$stage\$($entry.Value)"
        [pscustomobject]@{ Destination = "$dropRoot/$($entry.Key)"; SHA256 = (Get-FileHash -LiteralPath $file).Hash; File = $file }
    }
    $summary | Export-Csv "$stage\manifest.csv" -NoTypeInformation
    if ($Publish) {
        . "$PSScriptRoot\Release.Dropbox.ps1"
        Publish-Release $summary
        if ($product -eq 'NSRetailPOS' -and $Mode -eq 'Installer') {
            Write-Host "Published $dropRoot/$installer"
        } else {
            Write-Host "Published $label. Update Cloud manually after rollout checks."
        }
    } else {
        Write-Host "Local build only. No uploads or version changes. See $stage\manifest.csv"
    }
}
