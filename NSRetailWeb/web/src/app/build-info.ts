export const versionDate = '29-12-2026'

/** Shown under Build info, newest first. */
export const buildNotes = [
  {
    version: '0.8.0',
    notes: [
      'New blue and navy design on every screen, with larger titles, one font and clear blue icons for the actions of a row.',
      'Reports: on a wide screen the F3 options open beside the result, and a strip shows what the result covers.',
      'Users and Roles: Edit access opens beside the list, so another user can be chosen from it.',
    ],
  },
  {
    version: '0.7.0',
    notes: [
      'New module Admin, with the screens of the Windows app: Branches, Counters, POS Release Management, Dealers, Mode Of Payment, Units Of Measurement, Tax, Printer Master, Sync Status, Clear test sales and Clear Procedure Cache.',
      'It uses the same access rights. Every list can be sorted, filtered, grouped and exported to Excel.',
      'Counters: payment gateways for each mode of payment, and Clear HDD SNo. Dealers: map and remove supplier items.',
    ],
  },
  {
    version: '0.6.0',
    notes: [
      'New module User Access, with the screens Users and Roles of the Windows app. It uses the same access rights.',
      'Users: new, edit, delete, reset password, edit access and Excel. The list can be sorted, filtered and grouped like a report.',
      'Roles: edit access, for the role alone or also for all its users.',
      'Every module now has its menu on the left, like Reports. Entries that are not on the web yet are shown in grey.',
    ],
  },
  {
    version: '0.5.5',
    notes: ['The web API is arranged in controllers and models. Nothing changes on the screens.'],
  },
  {
    version: '0.5.4',
    notes: [
      'New dashboard sections: Sales by classification, sub classification, brand and manufacturer. Each has a total and follows the dates and the branch.',
      'Top selling items can show 20, 50, 100, 200, 300, 500 or 1000 items, with their total and the total of all items.',
      'Sales by day shows its total, and tables in the dashboard have a total at the bottom.',
      'Dispatches to branches in the dashboard is now Stock received by branches. It adds the stock entry made at the branches, so it is the same as Received in Stock received and sales by branch.',
    ],
  },
  {
    version: '0.5.2',
    notes: [
      'The circle chart of the dashboard includes the warehouse, so its total is the same as Total sales.',
      'Total sales shows the branches and the warehouse apart, and Sales by category shows its total.',
      'Sold in the dashboard is now called Cost of goods sold, without tax.',
    ],
  },
  {
    version: '0.5.1',
    notes: [
      'On phones and small screens, one menu button at the top left shows all modules and buttons.',
      'On phones, the report list closes when a report is chosen, so the report is visible.',
    ],
  },
  {
    version: '0.5.0',
    notes: [
      'Can be installed on the server as a Windows service, beside the mobile API.',
      'Stronger limits on failed sign-ins, because the page can be opened from the internet.',
    ],
  },
  {
    version: '0.4.0',
    notes: [
      'Choose one branch on the dashboard, beside Cost price. Sales of the 67 branches, Needs attention and Top 10 and bottom 10 always show all branches.',
      'For one branch, stock received and sales are shown day by day.',
      "Today's running sales now shows the total bill amount, net amount, tax and customer refunds.",
      'Each dashboard section shows its own progress bar while its figures load.',
    ],
  },
  {
    version: '0.3.0',
    notes: [
      'All Transaction Reports now run here: Purchases, Dispatches, Store Stock Inward, Sales, Customer Refunds, Branch Refunds, WH Branch Refunds Receipts, Supplier Refunds, Day sale by Payment Method and Stock Adjustment Report.',
      'Dispatches shows Dispatch IN or OUT, chosen at the top of the report.',
    ],
  },
  {
    version: '0.2.0',
    notes: [
      'New dashboard, shown first after sign-in. A job stores its figures till yesterday. Only the running sales of today are live.',
      'Click a branch, day or category on the dashboard to open its live report.',
      'Expand any dashboard section to fill the page. Minimize or Esc brings the others back.',
    ],
  },
  {
    version: '0.1.0',
    notes: [
      'First web version, with the full report menu of the Windows app.',
      'Stock As On Date, Stock Register and Sales can be run. Use the Windows app for the other reports for now.',
    ],
  },
]
