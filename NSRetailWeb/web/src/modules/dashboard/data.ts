import { keepPreviousData, useQuery, type QueryClient } from '@tanstack/react-query'
import { getJson } from '@/lib/api'
import { toIso } from '@/modules/reports/dates'

export interface Status { firstDate: string | null; dataTill: string | null; completedDate: string | null }

export interface Day {
  summaryDate: string
  previous: boolean
  purchaseAvgCost: number
  purchaseLatestCost: number
  dispatchAvgCost: number
  dispatchLatestCost: number
  saleAvgCost: number
  saleLatestCost: number
  saleValue: number
  billCount: number
}

export interface Branch {
  branchId: number
  branchName: string
  inwardAvgCost: number
  inwardLatestCost: number
  saleAvgCost: number
  saleLatestCost: number
  saleValue: number
  previousSaleValue: number
  billCount: number
  pendingBillCount: number
  pendingValue: number
  pendingSince: string | null
}

export interface Category { categoryId: number; categoryName: string; saleValue: number; previousSaleValue: number }
export interface Item { itemId: number; skuCode: string | null; itemName: string | null; categoryName: string | null; saleQuantity: number; saleValue: number }
export interface Summary { days: Day[]; branches: Branch[]; categories: Category[] }

export interface Today {
  branches: { branchId: number; branchName: string; billCount: number; saleValue: number; lastBill: string }[]
  payments: { mopName: string; mopValue: number }[]
  readAt: string
}

export type Cost = 'Avg' | 'Latest'
export interface Range { from: string; to: string }

export const presets = [
  { id: 'month', name: 'Last one month' },
  { id: 'week', name: 'Last 7 days' },
  { id: 'thisMonth', name: 'This month' },
  { id: 'lastMonth', name: 'Last month' },
  { id: 'quarter', name: 'Last 3 months' },
  { id: 'year', name: 'This financial year' },
  { id: 'custom', name: 'Choose dates' },
] as const
export type Preset = (typeof presets)[number]['id']

const day = (value: string) => value.slice(0, 10)

/** Every period ends on the last stored day. */
export function presetRange(preset: Exclude<Preset, 'custom'>, status: Status): Range {
  const to = day(status.dataTill!)
  const [year, month, date] = to.split('-').map(Number)
  const monthsBack = (count: number) => toIso(new Date(year, month - 1 - count, Math.min(date, new Date(year, month - count, 0).getDate())))
  const range = {
    month: { from: monthsBack(1), to },
    week: { from: toIso(new Date(year, month - 1, date - 6)), to },
    thisMonth: { from: toIso(new Date(year, month - 1, 1)), to },
    lastMonth: { from: toIso(new Date(year, month - 2, 1)), to: toIso(new Date(year, month - 1, 0)) },
    quarter: { from: monthsBack(3), to },
    year: { from: `${month >= 4 ? year : year - 1}-04-01`, to },
  }[preset]
  const first = day(status.firstDate ?? to)
  return { from: range.from < first ? first : range.from, to: range.to < first ? first : range.to }
}

// The abort signal is left out on purpose: a request goes on when the user opens another page.
const kept = { gcTime: Infinity }
const statusQuery = { queryKey: ['dashboard', 'status'], queryFn: () => getJson<Status>('/dashboard/status'), ...kept }
const summaryQuery = ({ from, to }: Range) =>
  ({ queryKey: ['dashboard', 'summary', from, to], queryFn: () => getJson<Summary>(`/dashboard/summary?from=${from}&to=${to}`), ...kept })
const itemsQuery = ({ from, to }: Range) =>
  ({ queryKey: ['dashboard', 'items', from, to], queryFn: () => getJson<Item[]>(`/dashboard/items?from=${from}&to=${to}`), ...kept })

/** Loads the first view without depending on the page, so it is ready when the user comes back. */
export async function preloadDashboard(client: QueryClient) {
  const status = await client.fetchQuery(statusQuery).catch(() => undefined)
  if (!status?.dataTill) return
  const range = presetRange('month', status)
  void client.prefetchQuery(summaryQuery(range))
  void client.prefetchQuery(itemsQuery(range))
}

const none: Range = { from: '', to: '' }
export const useStatus = () => useQuery(statusQuery)
export const useSummary = (range?: Range) => useQuery({ ...summaryQuery(range ?? none), enabled: !!range, placeholderData: keepPreviousData })
export const useItems = (range?: Range) => useQuery({ ...itemsQuery(range ?? none), enabled: !!range, placeholderData: keepPreviousData })

const fiveMinutes = 5 * 60 * 1000
export const useToday = () => useQuery({
  queryKey: ['dashboard', 'today'], queryFn: () => getJson<Today>('/dashboard/today'), ...kept, staleTime: fiveMinutes, refetchInterval: fiveMinutes,
})
