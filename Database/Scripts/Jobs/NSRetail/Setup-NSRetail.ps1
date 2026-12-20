# Windows PowerShell 5.1. Run locally on the warehouse SQL Server.
#Requires -Version 5.1
[CmdletBinding()]
param([string]$Server, [switch]$PauseAtEnd)

$ErrorActionPreference = 'Stop'
Set-StrictMode -Version Latest

function Set-WarehouseFolder {
    param([string]$Path, [hashtable]$Grants)
    $new = !(Test-Path -LiteralPath $Path)
    if ($new) { New-Item -ItemType Directory -Path $Path | Out-Null }
    $folder = Get-Item -LiteralPath $Path -Force
    if (!$folder.PSIsContainer -or ($folder.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Expected a regular local directory at $Path."
    }
    $acl = Get-Acl -LiteralPath $Path
    if ($new) {
        # Do not inherit broad drive-root write access on new executable or backup directories.
        $acl.SetAccessRuleProtection($true, $false)
        $Grants['S-1-5-32-544'] = 'FullControl'
        $Grants['S-1-5-18'] = 'FullControl'
    }
    foreach ($sid in $Grants.Keys) {
        $rule = [Security.AccessControl.FileSystemAccessRule]::new(
            [Security.Principal.SecurityIdentifier]::new($sid), $Grants[$sid],
            'ContainerInherit, ObjectInherit', 'None', 'Allow')
        $acl.AddAccessRule($rule)
    }
    Set-Acl -LiteralPath $Path -AclObject $acl
    Write-Host "Configured $Path"
}

function Install-WarehouseJobs {
    param([System.Data.SqlClient.SqlConnection]$Connection, [System.Collections.IDictionary]$Installers)
    # Each installer is a single T-SQL batch. Keep Agent tokens literal.
    $tx = $Connection.BeginTransaction()
    $cmd = $Connection.CreateCommand()
    $cmd.Transaction = $tx
    $cmd.CommandTimeout = 120
    try {
        foreach ($name in $Installers.Keys) {
            $cmd.CommandText = 'SELECT COUNT(*) FROM msdb.dbo.sysjobs WHERE name=@jobName'
            $null = $cmd.Parameters.Add('@jobName', [Data.SqlDbType]::NVarChar, 128)
            $cmd.Parameters['@jobName'].Value = $name
            $exists = $cmd.ExecuteScalar()
            $cmd.Parameters.Clear()
            if ($exists) {
                Write-Host "Already installed, left unchanged: $name"
                continue
            }
            Write-Host "Installing $name"
            $cmd.CommandText = $Installers[$name]
            $null = $cmd.ExecuteNonQuery()
        }
        $tx.Commit()
    } catch {
        if ($tx.Connection) { $tx.Rollback() }
        throw
    } finally {
        $cmd.Dispose()
        $tx.Dispose()
    }
}

function Invoke-WarehouseSetup {
    $user = [Security.Principal.WindowsIdentity]::GetCurrent()
    $principal = [Security.Principal.WindowsPrincipal]::new($user)
    if (!$principal.IsInRole([Security.Principal.WindowsBuiltInRole]::Administrator)) {
        throw 'Run Setup-NSRetail.cmd as administrator.'
    }
    if (!$Server) {
        $Server = Read-Host "Local SQL Server [$env:COMPUTERNAME] or SERVER\INSTANCE"
    }
    if ([string]::IsNullOrWhiteSpace($Server)) { $Server = $env:COMPUTERNAME }
    $parts = $Server.Trim().Split('\')
    if ($parts.Count -gt 2 -or $parts[0] -notin @('.', '(local)', 'localhost', $env:COMPUTERNAME) -or
        ($parts.Count -eq 2 -and $parts[1] -notmatch '^[a-zA-Z_][a-zA-Z0-9_$]{0,15}$')) {
        throw 'Run on the SQL host and use its computer name or COMPUTER\INSTANCE.'
    }
    $instance = 'MSSQLSERVER'
    $target = '.'
    $engine = 'MSSQLSERVER'
    $agent = 'SQLSERVERAGENT'
    if ($parts.Count -eq 2) {
        $instance = $parts[1]
        $target = ".\$instance"
        $engine = 'MSSQL$' + $instance
        $agent = 'SQLAgent$' + $instance
    }
    $files = [ordered]@{
        'NSRetail - Average Cost Price Calculation' = 'AverageCostPrice-01-Install.sql'
        'NSRetail - Nightly backup and maintenance' = 'FullBackupAndMaintenance-01-Install.sql'
        'NSRetail - Transaction Log Backup' = 'TransactionLogBackup-01-Install.sql'
        'NSRetail - Transaction Log Upload' = 'TransactionLogUpload-01-Install.sql'
    }
    $installers = [ordered]@{}
    foreach ($name in $files.Keys) {
        $sql = Get-Content -LiteralPath (Join-Path $PSScriptRoot $files[$name]) -Raw -Encoding UTF8
        if (!$sql -or !$sql.Contains("N'$name'") -or $sql -match '(?im)^\s*GO\s*$') {
            throw "Unexpected installer format in $($files[$name])"
        }
        $installers[$name] = $sql
    }
    if ([IO.DriveInfo]::new('D:\').DriveType -ne 'Fixed') { throw 'A local D: drive is required.' }
    $builder = [System.Data.SqlClient.SqlConnectionStringBuilder]::new()
    $builder['Data Source'] = "lpc:$target"
    $builder['Initial Catalog'] = 'msdb'
    $builder['Integrated Security'] = $true
    $builder['TrustServerCertificate'] = $true
    Write-Host "Connecting to $target as $($user.Name) using Windows authentication."
    $db = [System.Data.SqlClient.SqlConnection]::new($builder.ConnectionString)
    try {
        $db.Open()
        $check = $db.CreateCommand()
        $check.CommandText = @'
IF ISNULL(IS_SRVROLEMEMBER('sysadmin'),0)<>1 THROW 51000,'Windows login needs SQL sysadmin.',1;
IF NOT EXISTS (SELECT 1 FROM sys.databases WHERE name=N'NSRetail' AND state=0 AND is_read_only=0)
    THROW 51000,'Restore NSRetail and make it online and writable first.',1;
IF OBJECT_ID(N'NSRetail.dbo.USP_P_CALCULATEAVGCP',N'P') IS NULL OR OBJECT_ID(N'NSRetail.dbo.AVGCOSTPRICE',N'U') IS NULL
    THROW 51000,'Average cost procedure or table missing. Check the restored warehouse database.',1;
SELECT CONVERT(nvarchar(128),SERVERPROPERTY('ComputerNamePhysicalNetBIOS')) + N'\' + @@SERVICENAME;
'@
        if ($check.ExecuteScalar() -ne "$env:COMPUTERNAME\$instance") { throw 'Local SQL instance mismatch.' }
        $check.Dispose()
        $engineSid = [Security.Principal.NTAccount]::new("NT SERVICE\$engine").Translate([Security.Principal.SecurityIdentifier]).Value
        $agentSid = [Security.Principal.NTAccount]::new("NT SERVICE\$agent").Translate([Security.Principal.SecurityIdentifier]).Value
        $svc = Get-Service -Name $agent
        if ($svc.StartType -ne 'Automatic') { Set-Service -Name $agent -StartupType Automatic }
        if ($svc.Status -ne 'Running') { Start-Service -Name $agent }
        Set-WarehouseFolder 'D:\Upload' @{$agentSid='ReadAndExecute'}
        Set-WarehouseFolder 'D:\DailyBackups' @{$engineSid='Modify'; $agentSid='ReadAndExecute'}
        Set-WarehouseFolder 'D:\DailyBackups\Logs' @{$engineSid='Modify'; $agentSid='Modify'}
        if (Test-Path -LiteralPath 'D:\Upload\UploadHistory') {
            Set-WarehouseFolder 'D:\Upload\UploadHistory' @{$agentSid='Modify'}
        }
        Install-WarehouseJobs $db $installers
    } finally { $db.Dispose() }

    Write-Host 'Setup complete. Schedules are active. No RunNow scripts were executed.' -ForegroundColor Green
    Write-Host "Deploy BackupUploadAPI into D:\Upload now, including DLLs and configuration. Set ProdSqlServer to '$target'." -ForegroundColor Yellow
    Write-Host 'Confirm FULL recovery and a valid initial full backup before the first scheduled log backup.'
}

$result = 0
try { Invoke-WarehouseSetup }
catch { Write-Host "Setup failed: $($_.Exception.Message)" -ForegroundColor Red; $result = 1 }
if ($PauseAtEnd) { $null = Read-Host 'Press Enter to close' }
exit $result
