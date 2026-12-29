# Mobile API and warehouse sync as Windows services

Both programs start with the machine, even when nobody logs in, and start again after a crash. Ports 6001 and 6002, the certificate and the database logins stay the same. The mobile app needs no update.

The script does not change the old folders. They are the way back.

## Before you start

1. Copy the zip to the services VM and extract it, for example to `D:\NSoftSol\ServiceInstall`.
2. Open PowerShell as administrator in that folder.
3. Do the mobile API first, and the sync on its own after that.

## 1. Mobile API

Pick a quiet time. The mobile app is down for about a minute or two.

```powershell
powershell -ExecutionPolicy Bypass -File .\Install-Services.ps1 -Install Api -OldFolder 'D:\NSoftSol\NSRetailAPI'
```

The script checks everything first. When it says so, close the black window of the mobile API. It then starts the service and checks `https://nsoftsol.com:6002` with the certificate.

After that, log in from the mobile app on a phone, using mobile data and not the shop network.

## 2. Warehouse sync

Do this in the daytime, not while day closures are processing.

Use the folder the sync runs from today. Its name is in the title of the black window.

```powershell
powershell -ExecutionPolicy Bypass -File .\Install-Services.ps1 -Install Sync -OldFolder 'D:\NSoftSol\<current sync folder>'
```

When the script says so, close the black window only if its last line is `Warehouse sync completed`.

## 3. After both

1. If the script lists a scheduled task or startup entry that opens the old programs, remove that entry.
2. Restart the VM once, when no day closures are processing. Do not open anything. Wait 5 minutes, then check the mobile app and today's sync log.

## Daily use

| Need | Where |
| --- | --- |
| Start, stop, restart | Windows Services: `NSRetail Mobile API` and `NSRetail Warehouse Sync` |
| Mobile API log | `D:\NSoftSol\Services\NSRetailAPI\logs` |
| Sync log (same lines as the black window) | `D:\NSoftSol\Services\NSRetailWareHouseCloudSync\logs` |
| Settings | `appsettings.json` and `WarehouseCloudSync.exe.config` in the same two folders under `D:\NSoftSol\Services` |

- One log file is written per day and kept for 30 days.
- Stopping the sync waits for its current step, which can take some minutes.
- A new certificate must be set in the new folder, and the API restarted.
- Do not open the old program while its service is running.

## Going back

If the install fails, the script removes the service and opens the old program by itself. To go back later, run these for the API (for the sync, use `NSRetailWareHouseCloudSync`), then open the old program as before:

```powershell
Stop-Service NSRetailAPI
```

```powershell
sc.exe delete NSRetailAPI
```
