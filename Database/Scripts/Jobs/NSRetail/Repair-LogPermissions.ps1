# Run once in elevated Windows PowerShell on the warehouse SQL Server.
#Requires -RunAsAdministrator
$ErrorActionPreference = 'Stop'
$folder = 'D:\DailyBackups\Logs'
$account = 'NT SERVICE\SQLSERVERAGENT'
$service = Get-CimInstance Win32_Service -Filter "Name='SQLSERVERAGENT'"
if ($service.StartName -ne $account) {
    throw "Expected the default SQL Server Agent service running as $account. No permissions changed."
}
foreach ($path in 'D:\DailyBackups', $folder) {
    $directory = Get-Item -LiteralPath $path -Force
    if (!$directory.PSIsContainer -or ($directory.Attributes -band [IO.FileAttributes]::ReparsePoint)) {
        throw "Expected a regular directory at $path."
    }
}

# Preserve existing grants and let the directory ACL propagate to inheriting files.
& icacls.exe $folder /grant "$($account):(OI)(CI)M"
if ($LASTEXITCODE -ne 0) { throw 'Failed to grant Modify on the transaction log backup folder.' }
foreach ($file in Get-ChildItem -LiteralPath $folder -Filter 'NSRetail_LOG_*.trn' -File -Force) {
    if ($file.IsReadOnly -or ($file.Attributes -band [IO.FileAttributes]::ReparsePoint) -or
        (Get-Acl -LiteralPath $file.FullName).AreAccessRulesProtected) {
        Write-Warning "Check explicit permissions and attributes before cleanup for $($file.FullName)"
    }
}
Write-Output "Granted $account Modify on $folder. Check the cleanup result after the next nightly job."
