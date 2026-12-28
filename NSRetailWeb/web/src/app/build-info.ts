export const versionDate = '28-12-2026'

/** Shown under Build info, newest first. */
export const buildNotes = [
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
