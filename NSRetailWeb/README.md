# NSRetail Web

The web version of the NSRetail Windows application. Reports come first. The other modules will be added to the same application.

## Structure

| Folder | What it holds |
|---|---|
| `api/NSRetail.Web.Api/Core` | Sign-in, access rights, database, shared lists. Used by every module. |
| `api/NSRetail.Web.Api/Controllers` | One controller for each module, and `AuthController` and `AppController` for sign-in and the header. A controller only takes the request and returns the answer. |
| `api/NSRetail.Web.Api/Models` | The classes that are received from and sent to the browser. |
| `api/NSRetail.Web.Api/Modules/<Module>` | The work of each module, such as `DashboardService`, `ReportService` and the report definitions. |
| `web/src/app` | Sign-in page, header, status bar, theme, build info. Shown on every page. |
| `web/src/components` | Shared controls. |
| `web/src/modules/<module>` | The screens of one module, such as `reports`. |

The API calls the existing stored procedures. The browser never sees the connection string, and the API checks access and branches on every request.

## Run on a development computer

Needs the .NET 8 SDK and Node 20.19 or later. The start script also finds the Node copy that comes with Visual Studio 2022.

1. Copy `api/NSRetail.Web.Api/appsettings.Local.example.json` to `appsettings.Local.json` in the same folder and fill it in. Git ignores this file. Never commit it.
2. Run `powershell -ExecutionPolicy Bypass -File start.ps1` in this folder.
3. Open http://127.0.0.1:5173 and sign in with a Warehouse user. Press Ctrl+C in the window to stop.

## Install on the server

Run `publish.ps1`. It makes `package\NSRetailWeb-<version>.zip` with the program, the scripts and the steps (`deploy/DEPLOYMENT.md`). One Windows service serves the pages and the API on one HTTPS port. The settings stay in `C:\NSRetailWeb\settings` and an update does not replace them. The package holds the password key, so never commit or share it.

## Dashboard

The first page after sign-in, for users who can open the Purchases, Store Stock Inward and Sales reports. Other users start on Reports.

- The job `NSRetail - Dashboard Data` (05:00 daily) stores the figures till yesterday. "Data till" is the last date stored. Install steps are in `Database/Scripts/Jobs/NSRetail/README.md`.
- Only "Today's running sales" reads the live tables. It shows all bills closed today, before and after day closure: total bill amount with tax, net amount, tax, and the customer refunds made today. Refunds are shown apart and not deducted.
- The Branch list selects all branches or one. "Sales of the 67 branches", "Needs attention" and "Top 10 and bottom 10 branches" always cover all branches. "Stock received and sales" lists the branches, or the days of the selected branch. The items of one branch come from `DASHBOARDBRANCHITEM`.
- A section that waits for its figures shows its own progress bar (`busy` on `Card`).
- Cost values are without tax, as in the Stock Register. Sale values are with tax, as in the Sales report. Customer returns are not deducted.
- Wastage (category 18) and locations 91, 92, 97, 100 and 103 are left out, as in the default selection of the reports. The warehouse counts in the company totals and is not one of the 67 branches.
- Average cost for an older month stays as it was when last stored. Each run stores the previous and current month again.
- Every section can be expanded to fill the page under the header and dates (`expand.tsx`). A new section needs an `id` on its `Card`.
- It always reads the main database, whichever financial year is selected.
- Branches, days and categories open the Sales report. A row in "Stock received and sales by branch" opens the Stock Register, which can take over 30 seconds for a month.

## User Access

Users and Roles, as `frmUserList`, `frmUser`, `frmRoleList` and `frmAccessList` in the Windows app, with the same stored procedures and access keys (`UserAccessKeys.cs`). It always uses the main database.

- Deleting makes a user in-active. A new role replaces the access of the user.
- Changes of rights and deleted users count at once in the web app. A signed-in Windows app sees them at its next refresh.
- Different from the Windows app: Reset Password needs the right to edit users, nobody can delete the own user, editing also checks that the user name is unique, and the stored password is never sent to the browser.
- The web SQL login needs the procedures listed for NSRetail in `deploy/WebLogin.sql`.

## Admin

All screens of the Admin tab of the Windows app, with the same stored procedures and access keys (`AdminKeys.cs`). It always uses the main database. The simple lists share `ListPage` and `MasterForm`.

- Sync Status, POS Release Management, Clear HDD SNo and the second half of Initiate Stock Counting use the cloud database (`ConnectionStrings:Cloud`, `CloudDatabase.cs`). Without that setting only these show a message.
- Gateway passwords are never sent to the browser. An empty password keeps the stored one.
- Different from the Windows app: Initiate Stock Counting and the stock dispatch status need the right to edit branches, names are also checked for duplicates, a printer name is typed because a web page cannot read the printers, and Clear Procedure Cache clears only the NSRetail database (`USP_P_CLEARPROCEDURECACHE`).
- Process WH Dispatch is left out, because its button does nothing in the Windows app.
- A sync status is deleted by location number, as in the Windows app. A branch and a counter can have the same number, and then both are deleted.

## Add a report

1. Add a class in `Modules/Reports/Definitions`, based on `Report`. List its filters, F3 options and column titles, and call its stored procedure. Use `Sales.cs` as the example, and the id of its entry in `ReportMenu.json`. Base a transaction report on `TransactionReport`, as `Purchases.cs` does. For a list such as suppliers or a report mode, use the filter kind `Choice` (one entry) or `Choices` (any number) and return its entries from `OptionsAsync`.
2. Compare its totals with the stored procedure, following the quick check in `AGENTS.md`.

The screen, totals, layout, grouping and Excel export need no new code.

## Add a module

1. Menu: the left menu of every module is in `Core/ModuleMenus.json`, with the access keys of the Windows ribbon. Add the id of a finished screen to `Available` in `Core/ModuleMenus.cs`.
1. API: add `Controllers/<Module>Controller.cs`, based on `SignedInController`, with `[Route("api/<module>")]` and `[RequireModule("<id>", "<title>")]`. The id is in `Core/ModuleAccess.cs`. Put its classes in `Models`, its work in `Modules/<Module>/<Module>Service.cs`, and list the service in `Program.cs`.
1. Web: add `src/modules/<id>` with a `ModulePage` that returns the page of each entry, as `user-access`, and list it in `src/app/modules.ts` in place of the one from `other-modules.tsx`.

For each release, update the version in `web/package.json`, and the date and notes in `web/src/app/build-info.ts`.

## Status on 29-12-2026

Working: Admin, User Access (Users and Roles), the dashboard, Stock As On Date and Stock Register (Warehouse, Branch, Damage & Wastage) and all ten Transaction Reports. The other reports are in the menu and point to the Windows app.

Compared with the stored procedures on the local database, not with the Windows screens:

| Report | Compared |
|---|---|
| Sales | Malkipuram, 22 to 24 Dec 2026. Default options, each F3 option alone, and Hourly, Monthly and Fin. Yearly. |
| Stock As On Date | 24 Dec 2026. Malkipuram with each F3 option alone. Warehouse and Damage & Wastage with latest and average cost. |
| Dashboard | Stored figures against the reports. Malkipuram, 24 to 27 Dec 2026: sales, stock inward, dispatch and sales at average cost, bill count of 24 Dec. Whole company: purchases of the same days, sales by category on 26 Dec. Sales at latest cost: Malkipuram, 24 Dec, against a separate query. One branch selected: Malkipuram, 24 to 27 Dec: sales, stock received and direct purchases by day, sales by category and top 20 items. Today's running sales: its query run for 27 Dec gave the stored sales plus the bills awaiting closure, and customer refunds equal to the Customer Refunds report plus the refunds awaiting closure. Tax was not compared, and there were no bills of the current day to test with. |
| Stock Register | Malkipuram, 22 to 24 Dec 2026, daily and monthly. Each F3 option alone and Warehouse on 24 Dec. |
| Purchases | Warehouse, 24 to 26 Dec 2026. Total at average cost matches the Stock Register. One item and one supplier alone. |
| Dispatches | Malkipuram, 24 to 26 Dec 2026, IN and OUT. IN matches the Stock Register. |
| Store Stock Inward, Customer Refunds, Branch Refunds | Malkipuram, 24 to 26 Dec 2026. Quantities match the Stock Register. |
| WH Branch Refunds Receipts | Malkipuram as source, 24 to 26 Dec 2026. |
| Supplier Refunds | Damage & Wastage, 24 to 26 Dec 2026. Write-offs, 20 to 22 Dec. Matches the Stock Register. |
| Stock Adjustment Report | Locations 45, 46, 47, 49 and 100, 24 to 26 Dec 2026. Matches the Stock Register for 45 and 100. One item code alone. |
| Day sale by Payment Method | Malkipuram, 24 to 26 Dec 2026. |

Except Sales, the transaction reports were compared with default options, each F3 option alone and all options together, and in every period they offer.

Not compared yet: Running sales, Running refunds (the local copy has no bills for today), Calendar Year sales, Stock Register for Damage & Wastage, other financial years.

Before going live:

- Choose the server, HTTPS and how the application is published.
- Move to .NET 10. The project uses .NET 8 because that is what is installed here, and its support ended on 10-11-2026.
- Decide whether some users should see only their own branch. Today every Warehouse user can select all branches, as in the Windows app.
