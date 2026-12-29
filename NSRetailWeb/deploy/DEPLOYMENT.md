# Install the NSRetail web app on the VM

The web pages and their API run as one Windows service, `NSRetailWeb`, in `C:\NSRetailWeb`. They share one address and one port, so the API is not opened separately. The mobile API keeps its own program, service, folder and port 6002. No step changes or restarts it.

Only one new port is opened. This guide uses 443, so the address is `https://nsoftsol.com`. If 443 is not free, use 6003 and the address `https://nsoftsol.com:6003`.

Do steps 2 and 3 outside business hours.

## Before you start

- An administrator sign-in on the VM.
- A sysadmin sign-in on the production SQL Server.
- An administrator (sysadmin) sign-in to SQL Server, to run the scripts. The web app gets its own SQL login, `nsretail_web`, which can only read.
- If the certificate is a file: the `.pfx` file used by the mobile API, and its password.
- A fresh backup of the NSRetail database.

## 1. Copy the package and check the VM

1. Copy `NSRetailWeb-0.5.0.zip` to the VM. Right-click it, choose Properties, tick Unblock if it is shown, and press OK.
2. Extract it to `C:\Install\NSRetailWeb-0.5.0`.
3. Open PowerShell as administrator and run:

```powershell
Set-Location C:\Install\NSRetailWeb-0.5.0
Set-ExecutionPolicy -Scope Process Bypass -Force
.\Check.ps1
```

This only reads. Note three things from the result:

| Result | What to do |
|---|---|
| 443 is free | Use port 443 |
| 443 is used | Use port 6003 in steps 3 and 4 |
| A certificate for nsoftsol.com is listed with "private key: True" | Nothing. The installer finds it |
| No certificate is listed | Use `-PfxPath` in step 3 with the `.pfx` file of the mobile API |

## 2. Prepare the database

In SQL Server Management Studio, connected to the production server, run these files from the `sql` folder in this order:

1. `1-Dashboard.sql` on the NSRetail database. It adds five tables and five procedures for the dashboard. It changes no existing table or procedure.
2. `2-DashboardJob-Install.sql`. It adds the job "NSRetail - Dashboard Data", daily at 05:00.
3. `3-DashboardJob-RunNow.sql`. It fills the tables from 1 April. This took about 8 minutes on the local copy.
4. `4-DashboardJob-Status.sql`. Repeat it until the job shows Succeeded.

Then create the login of the web app: open `5-WebLogin.sql`, enter a password of at least 14 characters between the quotes at the top, run it, and close it **without saving**. It should say `NSRetail: ready`. The login can read the data and run only the procedures of the web app.

## 3. Install the web app

In the same PowerShell window, run one of these. It asks for the SQL login (`nsretail_web`) and its password. They are stored encrypted by Windows and can be decrypted only on this VM. Nobody has to type them in a file.

Certificate in the Windows store, port 443:

```powershell
.\Install.ps1
```

Certificate as a file. It also asks for the password of that file:

```powershell
.\Install.ps1 -PfxPath 'C:\path\to\certificate.pfx'
```

Add `-Port 6003` if 443 is used. Add `-SqlServer 'name'` if SQL Server is on another computer or is a named instance, such as `.\SQLEXPRESS`.

The end must show:

```
Page: 200 (200 expected), sign-in check: 401 (401 expected)
Mobile API on port 6002: still running, not restarted
Installed. https://nsoftsol.com
```

The installer also opens the port in the Windows firewall. The service starts by itself after a restart of the VM.

When the warehouse database is on another server, add `-SqlServer 'address'` with the warehouse address that the mobile API uses. Run the scripts of step 2 on that server.

## 4. Open the port to the internet

`Install.ps1` already opened the port in the Windows firewall of the VM. First try step 5 from a phone. If the page opens, nothing more is needed.

If it does not open, the router or the VM provider must also let the port through. Find the entry of port 6002 there and add the same entry for TCP 443 (or 6003). Do not change the entry of 6002. Do not open 1433 or 5180.

## 5. Check

1. On a phone with Wi-Fi off, open `https://nsoftsol.com`. Type the `https://`.
2. Sign in with a Warehouse user. Open the dashboard and one report.
3. Open the Swagger page or the mobile app and check that it works as before.

If it opens on the VM but not on the phone, see step 4.

## Security

- Every Warehouse user can now sign in from anywhere, so change weak passwords and remove users who have left.
- After 5 wrong passwords from one place, that user waits 5 minutes. There is also a limit of 20 for a user and 50 for an address in 15 minutes.
- Delete the extracted folder and the zip from the VM after the check, and keep the zip on your own computer. They hold the password key of NSRetail. Copy the zip again when a later step needs a script.

## Later

**New version:** extract the new zip and run `.\Install.ps1` with the same `-Folder` as the first time (`D:\NSRetailWeb` on the VM). It keeps the settings, checks the new version and returns to the earlier one if the check fails. Run the new files in `sql` first when the release has any, and `5-WebLogin.sql` again when it has new reports (no password is needed then).

**Admin (from version 0.7.0):** run `20261229_Admin.sql` and then `5-WebLogin.sql` on the warehouse server before the update. Four things in Admin also use the cloud database: Sync Status, POS Release Management, Clear HDD SNo and Initiate Stock Counting. For these:

1. On the server of the cloud database, open `6-CloudLogin.sql`, enter a new password of at least 14 characters at the top, run it, and close it **without saving**. It should say `NSRetail_Cloud: ready`.
2. On the VM, after the update, run this with the cloud server address of the Windows app. It asks for `nsretail_web_cloud` and its password, and restarts only the web app.

```powershell
.\Set-CloudDatabase.ps1 -SqlServer 'address of the cloud server' -Folder 'D:\NSRetailWeb'
```

Without these two steps everything else works, and the four show a message that the cloud database is not set up.

**New certificate:** the current one ends on 26 February 2027. The web app and the mobile API both need the new one. Run `.\Uninstall.ps1` and then step 3 again with the new certificate.

**Restart:** `Restart-Service NSRetailWeb`

**Errors:** Event Viewer, Windows Logs, Application, source `NSRetail.Web.Api`.

**Remove:** `.\Uninstall.ps1`. The mobile API and the database stay as they are.
