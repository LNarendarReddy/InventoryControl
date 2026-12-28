# Installs the NSRetail web app as a Windows service, or updates it when it is already installed.
# It uses its own folder, service and port. It does not change the mobile API. Run it as administrator.
[CmdletBinding()]
param(
    [int]$Port = 443,
    [string]$HostName = 'nsoftsol.com',
    [string]$SqlServer = '.',
    [string]$Database = 'NSRetail',
    # The certificate file, when the certificate is not in the Windows store.
    [string]$PfxPath,
    [string]$Folder = 'C:\NSRetailWeb',
    [int]$MobileApiPort = 6002
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Security
$service = 'NSRetailWeb'
$account = "NT SERVICE\$service"
$app = Join-Path $Folder 'app'
$settings = Join-Path $Folder 'settings'
$settingsFile = Join-Path $settings 'appsettings.Local.json'
$exe = Join-Path $app 'NSRetail.Web.Api.exe'

function Invoke-Tool([string]$Name, [string[]]$Arguments) {
    $output = & $Name @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Name failed: $output" }
}
function Get-Listener([int]$Number) {
    $connection = Get-NetTCPConnection -State Listen -LocalPort $Number -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($connection) { Get-Process -Id $connection.OwningProcess }
}
function Get-PlainText([securestring]$Value) { (New-Object Net.NetworkCredential('', $Value)).Password }
# Encrypts with Windows, so the value can be read only on this computer. ProtectedSettings.cs reads it.
function Protect-Value([string]$Value) {
    'dpapi:' + [Convert]::ToBase64String([Security.Cryptography.ProtectedData]::Protect([Text.Encoding]::UTF8.GetBytes($Value), $null, 'LocalMachine'))
}
function Get-Address { "https://$HostName$(if ($Port -ne 443) { ":$Port" })" }

# Opens the page and tries a sign-in with a user that does not exist. "401" shows that the database answered.
function Test-Site([int]$Number, [string]$Name) {
    $address = "https://${Name}:$Number"
    $common = '--silent', '--ssl-no-revoke', '--max-time', '30', '--resolve', "${Name}:${Number}:127.0.0.1", '--output', 'NUL', '--write-out', '%{http_code}'
    for ($try = 1; $try -le 15; $try++) {
        $page = & curl.exe @common "$address/"
        if ($page -eq '200') { break }
        Start-Sleep -Seconds 2
    }
    $body = Join-Path $env:TEMP 'nsretailweb-check.json'
    [IO.File]::WriteAllText($body, '{"userName":"install-check","password":"x"}')
    $login = & curl.exe @common --header 'Content-Type: application/json' --header 'X-NSRetail: web' --data "@$body" "$address/api/auth/login"
    Remove-Item $body
    [pscustomobject]@{ Page = $page; Login = $login; Passed = $page -eq '200' -and $login -eq '401' }
}
function Copy-App {
    New-Item -ItemType Directory -Force $app | Out-Null
    Copy-Item (Join-Path $PSScriptRoot 'app\*') $app -Recurse -Force
}

if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole('Administrators')) { throw 'Open PowerShell as administrator.' }
if (-not (Test-Path (Join-Path $PSScriptRoot 'app\NSRetail.Web.Api.exe'))) { throw 'The app folder is missing beside this script. Extract the whole zip first.' }
$mobileBefore = Get-Listener $MobileApiPort

# Update: replace the program, keep the settings, and go back to the earlier version if the check fails.
if (Get-Service $service -ErrorAction SilentlyContinue) {
    $config = Get-Content $settingsFile -Raw | ConvertFrom-Json
    $Port = [int]($config.Kestrel.Endpoints.Https.Url -replace '^.*:', '')
    $HostName = ($config.AllowedHosts -split ';')[0]
    $previous = Join-Path $Folder 'app.previous'
    Stop-Service $service
    (Get-Service $service).WaitForStatus('Stopped', '00:01:00')
    if (Test-Path $previous) { Remove-Item $previous -Recurse -Force }
    Rename-Item $app $previous
    try {
        Copy-App
        Invoke-Tool 'icacls.exe' @($app, '/grant', "${account}:(OI)(CI)RX", '/Q')
        Start-Service $service
        $result = Test-Site $Port $HostName
        if (-not $result.Passed) { throw "The check failed (page $($result.Page), sign-in $($result.Login))." }
    }
    catch {
        Write-Warning "$_ Returning to the earlier version."
        Stop-Service $service -ErrorAction SilentlyContinue
        (Get-Service $service).WaitForStatus('Stopped', '00:01:00')
        Remove-Item $app -Recurse -Force
        Rename-Item $previous $app
        Start-Service $service
        throw 'The update was not installed. The earlier version is running again.'
    }
    "Updated. $(Get-Address)"
    return
}

$inUse = Get-Listener $Port
if ($inUse) { throw "Port $Port is used by $($inUse.Name). Nothing was changed. Run again with another port, such as -Port 6003." }

# Certificate
if ($PfxPath) {
    $pfxPassword = Get-PlainText (Read-Host 'Password of the certificate file' -AsSecureString)
    $cert = New-Object Security.Cryptography.X509Certificates.X509Certificate2 ((Resolve-Path $PfxPath).Path, $pfxPassword)
    $certificate = @{ Path = Join-Path $settings 'certificate.pfx'; Password = Protect-Value $pfxPassword }
}
else {
    $cert = Get-ChildItem Cert:\LocalMachine\My |
        Where-Object { $_.HasPrivateKey -and $_.NotAfter -gt (Get-Date) -and $_.DnsNameList.Unicode -contains $HostName } |
        Sort-Object NotAfter -Descending | Select-Object -First 1
    if (-not $cert) { throw "No valid certificate for $HostName is in the Windows store. Run again with -PfxPath and the certificate file of the mobile API." }
    $certificate = @{ Subject = $HostName; Store = 'My'; Location = 'LocalMachine'; AllowInvalid = $false }
}
if (-not $cert.HasPrivateKey -or $cert.NotAfter -lt (Get-Date) -or $cert.DnsNameList.Unicode -notcontains $HostName) { throw "The certificate is not valid for $HostName." }
"Certificate: $($cert.Subject), valid till $($cert.NotAfter.ToString('dd-MM-yyyy'))"

# Database
$connection = New-Object Data.SqlClient.SqlConnectionStringBuilder
$connection['Data Source'] = $SqlServer
$connection['Initial Catalog'] = $Database
# [string] is needed: the builder does not accept the wrapped values that Read-Host and functions return.
[string]$login = Read-Host 'SQL login (nsretail_web)'
$connection['User ID'] = $login
$connection['Password'] = [string](Get-PlainText (Read-Host "Password of $login" -AsSecureString))
$connection['TrustServerCertificate'] = $true
$sql = New-Object Data.SqlClient.SqlConnection $connection.ConnectionString
try {
    $sql.Open()
    $command = $sql.CreateCommand()
    $command.CommandText = "SELECT CASE WHEN HAS_PERMS_BY_NAME('dbo.USP_R_DASHBOARD', 'OBJECT', 'EXECUTE') = 1 AND HAS_PERMS_BY_NAME('dbo.USP_RPT_SALES', 'OBJECT', 'EXECUTE') = 1 THEN 1 ELSE 0 END"
    if ($command.ExecuteScalar() -ne 1) { throw "$login cannot run the dashboard and report procedures in $Database. Run the scripts in the sql folder first." }
}
finally { $sql.Dispose() }
'Database: connected'

# Files and settings. The connection string and the keys are stored encrypted.
$cipher = (Get-Content (Join-Path $PSScriptRoot 'password-cipher.json') -Raw | ConvertFrom-Json).PasswordCipher
Copy-App
New-Item -ItemType Directory -Force (Join-Path $settings 'keys') | Out-Null
if ($PfxPath) { Copy-Item $PfxPath $certificate.Path -Force }
[ordered]@{
    ConnectionStrings = @{ Warehouse = Protect-Value $connection.ConnectionString }
    PasswordCipher = @{ Passphrase = Protect-Value $cipher.Passphrase; SaltHex = Protect-Value $cipher.SaltHex }
    AllowedHosts = "$HostName;www.$HostName"
    Kestrel = @{ Endpoints = @{ Https = @{ Url = "https://*:$Port"; Certificate = $certificate } } }
} | ConvertTo-Json -Depth 6 | Set-Content $settingsFile -Encoding UTF8

# Service. Its own account can read only this folder and the key of the certificate.
if (-not [Diagnostics.EventLog]::SourceExists('NSRetail.Web.Api')) { New-EventLog -LogName Application -Source 'NSRetail.Web.Api' }
New-Service -Name $service -DisplayName 'NSRetail Web' -Description 'NSRetail web application' -StartupType Automatic `
    -BinaryPathName "`"$exe`" --settings `"$settings`"" | Out-Null
Invoke-Tool 'sc.exe' @('config', $service, 'obj=', $account, 'start=', 'delayed-auto')
Invoke-Tool 'sc.exe' @('failure', $service, 'reset=', '86400', 'actions=', 'restart/5000/restart/5000/restart/60000')
# S-1-5-18 is SYSTEM and S-1-5-32-544 is Administrators.
Invoke-Tool 'icacls.exe' @($app, '/grant', "${account}:(OI)(CI)RX", '/Q')
Invoke-Tool 'icacls.exe' @($settings, '/inheritance:r', '/grant', '*S-1-5-18:(OI)(CI)F', '/grant', '*S-1-5-32-544:(OI)(CI)F', '/grant', "${account}:(OI)(CI)RX", '/Q')
Invoke-Tool 'icacls.exe' @((Join-Path $settings 'keys'), '/grant', "${account}:(OI)(CI)M", '/Q')
if (-not $PfxPath) {
    $key = [Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
    $keyName = if ($key -is [Security.Cryptography.RSACng]) { $key.Key.UniqueName } else { $key.CspKeyContainerInfo.UniqueKeyContainerName }
    $keyFile = "$env:ProgramData\Microsoft\Crypto\Keys\$keyName", "$env:ProgramData\Microsoft\Crypto\RSA\MachineKeys\$keyName" |
        Where-Object { Test-Path $_ } | Select-Object -First 1
    if (-not $keyFile) { throw 'The key file of the certificate was not found. Run Uninstall.ps1, then install with -PfxPath.' }
    Invoke-Tool 'icacls.exe' @($keyFile, '/grant', "${account}:R", '/Q')
}
if (-not (Get-NetFirewallRule -Name $service -ErrorAction SilentlyContinue)) {
    New-NetFirewallRule -Name $service -DisplayName 'NSRetail Web' -Direction Inbound -Protocol TCP -LocalPort $Port -Action Allow | Out-Null
}

Start-Service $service
$result = Test-Site $Port $HostName
"Page: $($result.Page) (200 expected), sign-in check: $($result.Login) (401 expected)"
if ($mobileBefore) {
    $mobileAfter = Get-Listener $MobileApiPort
    "Mobile API on port ${MobileApiPort}: " + $(if ($mobileAfter -and $mobileAfter.Id -eq $mobileBefore.Id) { 'still running, not restarted' } else { 'CHANGED, check it now' })
}
if (-not $result.Passed) { throw 'The web app did not pass the check. See Event Viewer, Windows Logs, Application, source NSRetail.Web.Api. To start again, run Uninstall.ps1 and then this script.' }
"Installed. $(Get-Address)"
