# Connects the installed web app to the cloud database, or changes that connection. Run it as administrator, after CloudLogin.sql.
# The connection is tested first and stored encrypted, like the warehouse connection. Only the service NSRetailWeb is restarted.
[CmdletBinding()]
param(
    [Parameter(Mandatory)][string]$SqlServer,
    [string]$Database = 'NSRetail_Cloud',
    [string]$Folder = 'C:\NSRetailWeb'
)
$ErrorActionPreference = 'Stop'
Add-Type -AssemblyName System.Security
$service = 'NSRetailWeb'
$settingsFile = Join-Path $Folder 'settings\appsettings.Local.json'
if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole('Administrators')) { throw 'Open PowerShell as administrator.' }
if (-not (Test-Path $settingsFile)) { throw "$settingsFile was not found. Give the folder of the web app with -Folder." }

$connection = New-Object Data.SqlClient.SqlConnectionStringBuilder
$connection['Data Source'] = $SqlServer
$connection['Initial Catalog'] = $Database
[string]$login = Read-Host 'SQL login (nsretail_web_cloud)'
$connection['User ID'] = $login
$connection['Password'] = [string](New-Object Net.NetworkCredential('', (Read-Host "Password of $login" -AsSecureString))).Password
$connection['TrustServerCertificate'] = $true
$sql = New-Object Data.SqlClient.SqlConnection $connection.ConnectionString
try {
    $sql.Open()
    $command = $sql.CreateCommand()
    $command.CommandText = "SELECT ISNULL(HAS_PERMS_BY_NAME('dbo.USP_R_SHOWSYNC', 'OBJECT', 'EXECUTE') * HAS_PERMS_BY_NAME('dbo.USP_U_POS_RELEASEBUILD', 'OBJECT', 'EXECUTE'), 0)"
    if ($command.ExecuteScalar() -ne 1) { throw "$login cannot run the Admin procedures in $Database. Run CloudLogin.sql on that server first." }
}
finally { $sql.Dispose() }
'Cloud database: connected'

$before = [IO.File]::ReadAllText($settingsFile)
$config = $before | ConvertFrom-Json
$value = 'dpapi:' + [Convert]::ToBase64String([Security.Cryptography.ProtectedData]::Protect([Text.Encoding]::UTF8.GetBytes($connection.ConnectionString), $null, 'LocalMachine'))
$config.ConnectionStrings | Add-Member -NotePropertyName Cloud -NotePropertyValue $value -Force
$config | ConvertTo-Json -Depth 10 | Set-Content $settingsFile -Encoding UTF8
try {
    Restart-Service $service
    Start-Sleep -Seconds 5
    if ((Get-Service $service).Status -ne 'Running') { throw 'The service stopped again.' }
}
catch {
    Write-Warning "$_ Returning to the earlier settings."
    [IO.File]::WriteAllText($settingsFile, $before)
    Start-Service $service
    throw 'The cloud connection was not stored. The web app runs with its earlier settings.'
}
'Stored. Open Admin, Sync, Sync Status in the web app to check it.'