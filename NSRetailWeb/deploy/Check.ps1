# Read-only. Shows what is needed to choose the port and the certificate. Run it on the server as administrator.
param([string]$HostName = 'nsoftsol.com', [int]$MobileApiPort = 6002)

"Computer      : $env:COMPUTERNAME, $((Get-CimInstance Win32_OperatingSystem).Caption)"
"Free on C:    : $([math]::Round((Get-PSDrive C).Free / 1GB)) GB (1 GB is enough)"
$addresses = (Get-NetIPAddress -AddressFamily IPv4 | Where-Object { $_.IPAddress -notmatch '^(127|169\.254)\.' }).IPAddress
$public = (Resolve-DnsName $HostName -Type A -ErrorAction SilentlyContinue).IPAddress
"Addresses     : $($addresses -join ', ')"
"$HostName : $($public -join ', ')"
if ($addresses | Where-Object { $_ -in $public }) { 'This computer has the public address itself, so there is no router entry to make.' }
else { 'The public address is on another device (router or provider), which passes the ports to this computer.' }
''
'Ports'
foreach ($port in 443, 6003, $MobileApiPort) {
    $listener = Get-NetTCPConnection -State Listen -LocalPort $port -ErrorAction SilentlyContinue | Select-Object -First 1
    if ($listener) {
        $process = Get-CimInstance Win32_Process -Filter "ProcessId = $($listener.OwningProcess)"
        "  $port : used by $($process.Name) $($process.ExecutablePath)"
        if ($port -eq $MobileApiPort -and $process.ExecutablePath) { $apiFolder = Split-Path $process.ExecutablePath }
    }
    else { "  $port : free" }
}
''
"Certificates for $HostName in the Windows store"
$found = Get-ChildItem Cert:\LocalMachine\My | Where-Object { $_.DnsNameList.Unicode -contains $HostName }
if ($found) { $found | ForEach-Object { "  $($_.Subject), valid till $($_.NotAfter.ToString('dd-MM-yyyy')), private key: $($_.HasPrivateKey)" } }
else { '  None. Use the certificate file (.pfx) of the mobile API.' }
if ($apiFolder -and $apiFolder -notlike "$env:windir*" -and $apiFolder -notlike "$env:ProgramFiles\dotnet*") {
    $files = Get-ChildItem $apiFolder -Recurse -Depth 2 -Filter *.pfx -ErrorAction SilentlyContinue
    if ($files) { 'Certificate files beside the mobile API'; $files | ForEach-Object { "  $($_.FullName)" } }
}
''
'SQL Server on this computer'
$sql = Get-Service 'MSSQLSERVER', 'MSSQL$*' -ErrorAction SilentlyContinue
if ($sql) { $sql | ForEach-Object { "  $($_.Name): $($_.Status)" } } else { '  None. Use the name or address of the database server.' }
