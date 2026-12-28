# Removes the web app's service and firewall rule. The folder C:\NSRetailWeb stays. Delete it by hand if it is not needed.
$ErrorActionPreference = 'Stop'
if (-not ([Security.Principal.WindowsPrincipal][Security.Principal.WindowsIdentity]::GetCurrent()).IsInRole('Administrators')) { throw 'Open PowerShell as administrator.' }
$service = Get-Service NSRetailWeb -ErrorAction SilentlyContinue
if ($service) {
    Stop-Service NSRetailWeb
    $service.WaitForStatus('Stopped', '00:01:00')
    & sc.exe delete NSRetailWeb
}
Get-NetFirewallRule -Name NSRetailWeb -ErrorAction SilentlyContinue | Remove-NetFirewallRule
'Removed the service and the firewall rule.'
