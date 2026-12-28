export const versionDate = '28-12-2026'

/** Shown under Build info, newest first. */
export const buildNotes = [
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
