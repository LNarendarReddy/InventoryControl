# NSRetail releases

Double-click **ReleasePOS.bat** or **ReleaseWarehouse.bat**. In the POS menu, option **4** builds and uploads the installer directly. For the other options, answer **N** at the upload prompt for a local build. To publish, choose **Y** and type **PUBLISH**. Cloud version changes remain manual.

| Launcher | Mode | Existing installations | Fresh installations |
| --- | --- | --- | --- |
| POS | UI | App EXE, updater and selected DLLs | Installer with the current database |
| POS | DB | Reviewed SQL and RunSQL.bat | Installer with the last released application |
| POS | Both | UI and DB files | Installer with both changes |
| POS | Installer | No counter update | Rebuild the solution in Release and package the current repository database |
| Warehouse | UI | NSRetail.exe installer | Same installer |
| Warehouse | Installer | Rebuild from current source at the same version | Same installer |

Prepare versions, dates and release notes separately when you decide to release. Both launchers read the application version from Utility.cs and use the exact version label in the Inno Setup script. Keep those app versions in sync. Warehouse packages the existing BuildInfo.txt unchanged. You can rebuild a beta repeatedly without incrementing its version or duplicating notes.

POS reads the DB target from NSRetail_POS.iss. For DB-only releases, keep the app version at the last released version. Reusing the same version will not trigger an automatic update on counters already running that version.

## Command line

From the Release folder, use Windows PowerShell or run the batch files. With an explicit mode, a local build is the default. Add -DryRun to preview only. Add -Publish for a confirmed upload. A local build never advances the release version.

~~~powershell
.\ReleasePOS.bat -Mode UI -DryRun
.\ReleasePOS.bat -Mode UI -AdditionalFiles "One.dll,Two.dll"
.\ReleasePOS.bat -Mode DB -Patch "D:\Patches\next.sql"
.\ReleasePOS.bat -Mode Both -Patch "D:\Patches\next.sql"
.\ReleasePOS.bat -Mode Installer
.\ReleasePOS.bat -Mode Installer -Publish
.\ReleaseWarehouse.bat -Mode UI
~~~

Use actual DLL names from the Release output. Review changed DLLs before publishing. The POS updater downloads all top-level files in ProdAppFiles. Existing remote files outside the manifest are left alone. Use -SkipInstaller only when intentionally deferring the POS fresh installation package.

## Database preparation

Provide the reviewed upgrade as a separate SQL file so the previous Prod_DB_Files\POS_update.sql remains available to bring the repository template up to the current version. The patch must target the usual counter database using USE [C:\Windows\NSRetailPOS\NSRETAILPOS.MDF] and run safely twice. Follow the existing transaction and version checks. Prepare explicit SQL versions that match the installer DB target. A header like -- POS 1.8.4 to 1.8.5 identifies the baseline for the cached template. The launcher copies the reviewed patch unchanged. The patch must set DBVersion after the changes succeed. Only run trusted, reviewed SQL.

For UI, DB and Both modes, the script stages the database through LocalDB, validates the database, and tests the patch twice when one is included. Installer mode packages the repository MDF/LDF as prepared and takes a LocalDB snapshot if the template is attached. It does not apply SQL patches. Keep the Artifacts directory private and preserve its current POS backup, app pointer and referenced build directory.

## Publishing and recovery

This setup uses Windows PowerShell 5.1, Visual Studio MSBuild, restored project dependencies, Inno Setup 6, SQLCMD and MSSQLLocalDB. Dropbox publishing uses the existing POS Release client libraries and configuration. Each run creates a private Artifacts subfolder with build output, manifest and backups. Share only the intended release files.

Uploads use Dropbox revision checks and content hashes. On failure the script attempts to restore files it changed. Check any warnings, the manifest and backups before retrying. Dropbox changes across files are not atomic. After successful verification, manually set only the released versions in Cloud. An installer-only rebuild requires no counter version change.
