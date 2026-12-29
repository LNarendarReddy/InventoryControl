# Installs the mobile API or the warehouse sync as a Windows service that starts with the machine.
# The old folder is never changed, so the old program can be opened again at any time.
# Run it as administrator on the services VM. The steps are in INSTALL.md.
#
#   .\Install-Services.ps1 -Install Api  -OldFolder 'D:\NSoftSol\NSRetailAPI'
#   .\Install-Services.ps1 -Install Sync -OldFolder 'D:\NSoftSol\<current sync folder>'
[CmdletBinding()]
param(
    [Parameter(Mandatory)][ValidateSet('Api', 'Sync')][string]$Install,
    # The folder the program runs from today. Its settings are copied from here.
    [Parameter(Mandatory)][string]$OldFolder,
    [string]$NewRoot = 'D:\NSoftSol\Services',
    [string]$HostName = 'nsoftsol.com'
)
$ErrorActionPreference = 'Stop'

if ($Install -eq 'Api') {
    $service = 'NSRetailAPI'; $display = 'NSRetail Mobile API'; $exeName = 'NSRetailAPI.exe'; $arguments = ''
    $package = Join-Path $PSScriptRoot 'api'
}
else {
    $service = 'NSRetailWareHouseCloudSync'; $display = 'NSRetail Warehouse Sync'; $exeName = 'WarehouseCloudSync.exe'; $arguments = ' --service'
    $package = Join-Path $PSScriptRoot 'sync'
}
$account = "NT SERVICE\$service"
$newFolder = Join-Path $NewRoot $service
$processName = [IO.Path]::GetFileNameWithoutExtension($exeName)

function Invoke-Tool([string]$Name, [string[]]$Arguments) {
    $output = & $Name @Arguments
    if ($LASTEXITCODE -ne 0) { throw "$Name failed: $output" }
}

# The class, method, route and procedure names inside a program file, to compare two versions.
function Get-ProgramNames([string]$Path) {
    $text = [Text.Encoding]::ASCII.GetString([IO.File]::ReadAllBytes($Path))
    $names = @([regex]::Matches($text, '(?<=\0)[A-Za-z_]\w{5,}(?=\0)') | ForEach-Object { $_.Value })
    $names += @([regex]::Matches($text, '(?:[A-Za-z0-9_]\0){6,}') | ForEach-Object { $_.Value -replace '\0', '' })
    # Leaves out hash values, and two framework names that depend only on how the program was built.
    $names | Where-Object { $_ -notmatch '^[0-9A-Fa-f]+$' -and $_ -notin 'ConfigurationManager', '_CorExeMain' } | Sort-Object -Unique
}

# ---- Checks. Nothing is changed until all of them pass. ----
if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole('Administrators')) { throw 'Open PowerShell as administrator.' }
if (-not (Test-Path (Join-Path $package $exeName))) { throw "The program files are missing beside this script. Extract the whole zip first." }
$OldFolder = (Resolve-Path $OldFolder).Path.TrimEnd('\')
$oldExe = Join-Path $OldFolder $exeName
if (-not (Test-Path $oldExe)) { throw "$exeName is not in $OldFolder. Give the folder the program runs from today." }
if (Get-Service $service -ErrorAction SilentlyContinue) { throw "The service $service is already installed. Nothing was changed." }
if (Test-Path $newFolder) { throw "$newFolder already exists. Nothing was changed. Rename that folder first, then run this again." }

$ports = @()
$certificateFiles = @()
$certificateSubjects = @()
if ($Install -eq 'Api') {
    $runtime = Get-ChildItem "$env:ProgramFiles\dotnet\shared\Microsoft.AspNetCore.App" -Directory -Filter '9.0.*' -ErrorAction SilentlyContinue
    if (-not $runtime) { throw 'The ASP.NET Core 9.0 Runtime (x64) is not installed on this machine. Install it from Microsoft, then run this again. Nothing was changed.' }

    $oldDll = Join-Path $OldFolder 'NSRetailAPI.dll'
    if (-not (Test-Path $oldDll)) { throw "NSRetailAPI.dll is not in $OldFolder, so the running version could not be checked. Nothing was changed." }
    $oldNames = Get-ProgramNames $oldDll
    $newNames = Get-ProgramNames (Join-Path $package 'NSRetailAPI.dll')
    $missing = @($oldNames | Where-Object { $newNames -notcontains $_ })
    if ($missing) {
        "In the running API but not in this package: $($missing -join ', ')"
        throw 'The API running here has parts that this package does not have. Nothing was changed. Send the line above for checking.'
    }
    'Everything in the running API is also in this package.'
    $newProcedures = @($newNames | Where-Object { $_ -match 'USP_' -and $oldNames -notcontains $_ })
    "Database procedures that only this package uses: $(if ($newProcedures) { $newProcedures -join ', ' } else { 'none' })"
    # A Windows service does not get the settings of the logged-in user, only those of the machine.
    $userSettings = @([Environment]::GetEnvironmentVariables('User').Keys | Where-Object { $_ -match '^(ASPNETCORE_|DOTNET_|Kestrel|ConnectionStrings|MobikwikCallback|Logging)' })
    if ($userSettings) { throw "These settings are stored for the logged-in Windows user, so the service would not get them: $($userSettings -join ', '). Nothing was changed." }
    "Program running today is dated $((Get-Item $oldDll).LastWriteTime.ToString('dd-MM-yyyy HH:mm'))"

    # Read the ports and the certificate from the settings that are live now.
    foreach ($name in 'appsettings.json', 'appsettings.Production.json') {
        $file = Join-Path $OldFolder $name
        if (-not (Test-Path $file)) { continue }
        $json = ((Get-Content $file -Raw) -replace '(?m)^\s*//.*$', '') | ConvertFrom-Json
        if (-not $json.Kestrel) { continue }
        $certificates = @()
        if ($json.Kestrel.Endpoints) {
            foreach ($endpoint in $json.Kestrel.Endpoints.PSObject.Properties.Value) {
                if ("$($endpoint.Url)" -match ':(\d+)/?$') { $ports += [pscustomobject]@{ Port = [int]$Matches[1]; Https = "$($endpoint.Url)" -like 'https*' } }
                if ($endpoint.Certificate) { $certificates += $endpoint.Certificate }
            }
        }
        if ($json.Kestrel.Certificates.Default) { $certificates += $json.Kestrel.Certificates.Default }
        foreach ($certificate in $certificates) {
            if ($certificate.Path) { $certificateFiles += $certificate.Path }
            if ($certificate.KeyPath) { $certificateFiles += $certificate.KeyPath }
            if ($certificate.Subject) { $certificateSubjects += $certificate.Subject }
        }
    }
    if (-not ($ports | Where-Object { $_.Port -eq 6002 -and $_.Https })) {
        throw "https on port 6002 was not found in the settings in $OldFolder. The ports may be set in another place. Nothing was changed."
    }
    foreach ($path in $certificateFiles) {
        $full = if ([IO.Path]::IsPathRooted($path)) { $path } else { Join-Path $OldFolder $path }
        if (-not (Test-Path $full)) { throw "The certificate file $full was not found. Nothing was changed." }
    }
    "Ports: $(($ports.Port | Sort-Object -Unique) -join ', ')"
}
elseif (-not (Test-Path "$oldExe.config")) { throw "$exeName.config is not in $OldFolder. Nothing was changed." }

# ---- Prepare the new folder while the old program is still running. ----
New-Item -ItemType Directory -Force $newFolder | Out-Null
Copy-Item (Join-Path $package '*') $newFolder -Recurse -Force
New-Item -ItemType Directory -Force (Join-Path $newFolder 'logs') | Out-Null
if ($Install -eq 'Api') {
    Copy-Item (Join-Path $OldFolder 'appsettings*.json') $newFolder -Force
    foreach ($path in $certificateFiles | Where-Object { -not [IO.Path]::IsPathRooted($_) }) {
        $target = Join-Path $newFolder $path
        New-Item -ItemType Directory -Force (Split-Path $target) | Out-Null
        Copy-Item (Join-Path $OldFolder $path) $target -Force
    }
}
else { Copy-Item "$oldExe.config" $newFolder -Force }

New-Service -Name $service -DisplayName $display -Description "$display. Starts with the machine." -StartupType Automatic `
    -BinaryPathName "`"$(Join-Path $newFolder $exeName)`"$arguments" | Out-Null
$oldStopped = $false
$finished = $false
try {
    # The service has its own limited Windows account, which can change only its logs folder.
    Invoke-Tool 'sc.exe' @('config', $service, 'obj=', $account, 'start=', 'delayed-auto')
    # Starts again after a crash: after 10 seconds, 30 seconds, then every minute.
    Invoke-Tool 'sc.exe' @('failure', $service, 'reset=', '86400', 'actions=', 'restart/10000/restart/30000/restart/60000')
    Invoke-Tool 'sc.exe' @('failureflag', $service, '1')
    Invoke-Tool 'icacls.exe' @($newFolder, '/grant', "${account}:(OI)(CI)RX", '/Q')
    Invoke-Tool 'icacls.exe' @((Join-Path $newFolder 'logs'), '/grant', "${account}:(OI)(CI)M", '/Q')
    if ($Install -eq 'Api' -and -not [Diagnostics.EventLog]::SourceExists('NSRetailAPI')) { New-EventLog -LogName Application -Source 'NSRetailAPI' }
    foreach ($path in $certificateFiles | Where-Object { [IO.Path]::IsPathRooted($_) }) { Invoke-Tool 'icacls.exe' @($path, '/grant', "${account}:R", '/Q') }
    foreach ($subject in $certificateSubjects) {
        $cert = Get-ChildItem Cert:\LocalMachine\My | Where-Object { $_.HasPrivateKey -and $_.Subject -like "*$subject*" } | Sort-Object NotAfter -Descending | Select-Object -First 1
        if (-not $cert) { throw "The certificate $subject is not in the machine's certificate store." }
        $key = [Security.Cryptography.X509Certificates.RSACertificateExtensions]::GetRSAPrivateKey($cert)
        $keyName = if ($key -is [Security.Cryptography.RSACng]) { $key.Key.UniqueName } else { $key.CspKeyContainerInfo.UniqueKeyContainerName }
        $keyFile = "$env:ProgramData\Microsoft\Crypto\Keys\$keyName", "$env:ProgramData\Microsoft\Crypto\RSA\MachineKeys\$keyName" | Where-Object { Test-Path $_ } | Select-Object -First 1
        if (-not $keyFile) { throw "The key of the certificate $subject was not found." }
        Invoke-Tool 'icacls.exe' @($keyFile, '/grant', "${account}:R", '/Q')
    }

    # ---- Switch over. This script never closes the old program itself. ----
    if (Get-Process $processName -ErrorAction SilentlyContinue) {
        ''
        if ($Install -eq 'Api') { Write-Host 'Everything is ready. Close the black window of the mobile API now.' -ForegroundColor Yellow }
        else {
            Write-Host 'Everything is ready. Look at the last line in the black window of the warehouse sync.' -ForegroundColor Yellow
            Write-Host 'Close it only when the last line is "Warehouse sync completed". You then have 5 minutes.' -ForegroundColor Yellow
        }
        'Waiting for it to close. To cancel, press Ctrl+C.'
        while (Get-Process $processName -ErrorAction SilentlyContinue) { Start-Sleep -Milliseconds 500 }
    }
    $oldStopped = $true
    Start-Service $service

    if ($Install -eq 'Api') {
        # Checks 6002 with the real name and certificate. curl refuses a wrong or expired certificate.
        $code = ''
        for ($try = 1; $try -le 30 -and $code -ne '200'; $try++) {
            Start-Sleep -Seconds 2
            $code = & curl.exe --silent --ssl-no-revoke --max-time 15 --resolve "${HostName}:6002:127.0.0.1" --output NUL --write-out '%{http_code}' "https://${HostName}:6002/swagger/v1/swagger.json"
        }
        if ($code -ne '200') { throw "https://${HostName}:6002 did not answer correctly (result $code)." }
        "https://${HostName}:6002 answers and the certificate is valid."
        foreach ($port in $ports.Port | Sort-Object -Unique) {
            if (-not (Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue)) { throw "Port $port is not open." }
        }
    }
    else {
        $log = Join-Path $newFolder "logs\WarehouseSync-$(Get-Date -Format yyyyMMdd).log"
        for ($try = 1; $try -le 30; $try++) {
            Start-Sleep -Seconds 2
            if ((Test-Path $log) -and (Select-String -Path $log -Pattern 'Proccesing stock move started' -Quiet)) { break }
        }
        if (-not (Test-Path $log) -or -not (Select-String -Path $log -Pattern 'Proccesing stock move started' -Quiet)) { throw "The sync did not begin its first run. See $log." }
        'The sync has started its first run and reached the cloud database.'
    }
    if ((Get-Service $service).Status -ne 'Running') { throw 'The service is not running.' }
    $finished = $true
}
catch {
    Write-Warning "$_"
    Write-Warning 'Removing the service and going back to the old program.'
    # The API can be ended at once. The sync is asked to stop and may need some minutes to finish its step.
    if ((Get-Service $service).Status -ne 'Stopped') {
        Stop-Service $service -ErrorAction SilentlyContinue
        try { (Get-Service $service).WaitForStatus('Stopped', '00:11:00') } catch { Write-Warning 'The service is still stopping.' }
    }
    & sc.exe delete $service | Out-Null
    $finished = $true
    if ($oldStopped -and -not (Get-Process $processName -ErrorAction SilentlyContinue)) {
        Start-Process $oldExe -WorkingDirectory $OldFolder
        Write-Warning "The old program was opened again from $OldFolder."
    }
    # Renamed, so the script can be run again and the logs are kept.
    $failedName = "$service.failed-$(Get-Date -Format yyyyMMdd-HHmmss)"
    try { Rename-Item $newFolder $failedName; $newFolder = Join-Path $NewRoot $failedName } catch { Write-Warning "Rename $newFolder before the next try." }
    throw "The service was not installed. The logs are in $newFolder\logs. Send them for checking."
}
finally {
    # Ctrl+C while waiting: the old program is still running, so only the new parts are removed.
    if (-not $finished) {
        & sc.exe delete $service | Out-Null
        Remove-Item $newFolder -Recurse -Force -ErrorAction SilentlyContinue
        Write-Warning 'Cancelled. The service was removed.'
    }
}

''
Write-Host "$display is installed and running as a Windows service." -ForegroundColor Green
"Program and settings: $newFolder"
"Logs: $newFolder\logs"
"Keep $OldFolder for now. It is the way back."

# Something may open the old program at logon or at startup. It is only listed here, not removed.
$starters = @(Get-ScheduledTask -ErrorAction SilentlyContinue | Where-Object { "$($_.Actions.Execute) $($_.Actions.Arguments)" -like "*$processName*" } | ForEach-Object { "Scheduled task: $($_.TaskPath)$($_.TaskName)" })
$starters += @(Get-ChildItem "$env:ProgramData\Microsoft\Windows\Start Menu\Programs\StartUp", "$env:APPDATA\Microsoft\Windows\Start Menu\Programs\Startup" -File -ErrorAction SilentlyContinue |
    Where-Object { $_.Name -ne 'desktop.ini' } | ForEach-Object { "Startup folder: $($_.FullName)" })
if ($starters) { 'Check these. Remove the ones that open the old program:'; $starters }
