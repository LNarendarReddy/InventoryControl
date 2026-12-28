import type { ReportColumn } from './types'

/** What Save layout keeps for a report: the order, width and visibility of columns, sorting, groups and frozen columns. */
export interface GridLayout {
  columnOrder: string[]
  columnVisibility: Record<string, boolean>
  columnSizing: Record<string, number>
  columnPinning: { start: string[]; end: string[] }
  sorting: { id: string; desc: boolean }[]
  grouping: string[]
}

const key = (user: string, reportId: string) => `nsretail-layout:${user.toLowerCase()}:${reportId}`

export const defaultLayout = (columns: ReportColumn[]): GridLayout => ({
  columnOrder: columns.map((column) => column.name),
  columnVisibility: Object.fromEntries(columns.filter((column) => column.hidden).map((column) => [column.name, false])),
  columnSizing: {},
  columnPinning: { start: [], end: [] },
  sorting: [],
  grouping: [],
})

/** Applies a saved layout to the columns of this result. The include options decide which columns are present. */
export function loadLayout(user: string, reportId: string, columns: ReportColumn[]): GridLayout {
  const base = defaultLayout(columns)
  let saved: GridLayout
  try {
    const text = localStorage.getItem(key(user, reportId))
    if (!text) return base
    saved = JSON.parse(text)
  } catch {
    return base
  }
  const names = new Set(base.columnOrder)
  const present = (name: string) => names.has(name)
  const order = (saved.columnOrder ?? []).filter(present)
  // A column that was not in the saved layout goes back next to the column it normally follows.
  base.columnOrder.forEach((name, index) => {
    if (!order.includes(name)) order.splice(index === 0 ? 0 : order.indexOf(base.columnOrder[index - 1]) + 1, 0, name)
  })
  return {
    columnOrder: order,
    columnVisibility: { ...base.columnVisibility, ...saved.columnVisibility },
    columnSizing: saved.columnSizing ?? {},
    columnPinning: { start: (saved.columnPinning?.start ?? []).filter(present), end: [] },
    sorting: (saved.sorting ?? []).filter((sort) => present(sort.id)),
    grouping: (saved.grouping ?? []).filter(present),
  }
}

export const saveLayout = (user: string, reportId: string, layout: GridLayout) =>
  localStorage.setItem(key(user, reportId), JSON.stringify(layout))

export const removeLayout = (user: string, reportId: string) => localStorage.removeItem(key(user, reportId))
