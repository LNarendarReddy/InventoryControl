import { keepPreviousData, useQuery, type QueryClient } from '@tanstack/react-query'
import { getJson } from '@/lib/api'
import { toIso } from '@/modules/reports/dates'

export interface Status { firstDate: string | null; dataTill: string | null; completedDate: string | null }

export interface Day {
  summaryDate: string
  previous: boolean
  purchaseAvgCost: number
  purchaseLatestCost: number
  /** Stock entry made at the branches, without that of the warehouse. */
  branchPurchaseAvgCost: number
  branchPurchaseLatestCost: number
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
/** The best selling items, and the sales of all items. */
export interface ItemList { total: number; items: Item[] }
export const itemCounts = [20, 50, 100, 200, 300, 500, 1000]

/** A brand, manufacturer, classification or sub classification. */
export interface Group { id: number; name: string; parentName: string | null; saleValue: number; previousSaleValue: number }
export interface Groups { brands: Group[]; manufacturers: Group[]; classifications: Group[]; subClassifications: Group[] }
export interface Summary { days: Day[]; branches: Branch[]; categories: Category[] }

export interface Today {
  branches: { branchId: number; branchName: string; billCount: number; saleValue: number; taxValue: number; lastBill: string }[]
  payments: { branchId: number; mopName: string; mopValue: number }[]
  refunds: { branchId: number; refundCount: number; refundValue: number }[]
  readAt: string
}

/** An entry of the Branch list. */
export interface Place { id: number; name: string; isWarehouse: boolean }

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
const branchesQuery = { queryKey: ['dashboard', 'branches'], queryFn: () => getJson<Place[]>('/dashboard/branches'), ...kept }
const query = ({ from, to }: Range, branch?: number) => `from=${from}&to=${to}${branch === undefined ? '' : `&branch=${branch}`}`
const summaryQuery = (range: Range, branch?: number) =>
  ({ queryKey: ['dashboard', 'summary', range.from, range.to, branch ?? 'all'], queryFn: () => getJson<Summary>(`/dashboard/summary?${query(range, branch)}`), ...kept })
const itemsQuery = (range: Range, branch?: number, top = itemCounts[0]) =>
  ({ queryKey: ['dashboard', 'items', range.from, range.to, branch ?? 'all', top], queryFn: () => getJson<ItemList>(`/dashboard/items?${query(range, branch)}&top=${top}`), ...kept })
const groupsQuery = (range: Range, branch?: number) =>
  ({ queryKey: ['dashboard', 'groups', range.from, range.to, branch ?? 'all'], queryFn: () => getJson<Groups>(`/dashboard/groups?${query(range, branch)}`), ...kept })

/** Loads the first view without depending on the page, so it is ready when the user comes back. */
export async function preloadDashboard(client: QueryClient) {
  const status = await client.fetchQuery(statusQuery).catch(() => undefined)
  if (!status?.dataTill) return
  const range = presetRange('month', status)
  void client.prefetchQuery(summaryQuery(range))
  void client.prefetchQuery(itemsQuery(range))
  void client.prefetchQuery(groupsQuery(range))
}

const none: Range = { from: '', to: '' }
export const useStatus = () => useQuery(statusQuery)
export const useBranches = () => useQuery(branchesQuery)
/** The whole company, or one branch. */
export const useSummary = (range?: Range, branch?: number) => useQuery({ ...summaryQuery(range ?? none, branch), enabled: !!range, placeholderData: keepPreviousData })
export const useItems = (range: Range, branch: number | undefined, top: number) => useQuery({ ...itemsQuery(range, branch, top), placeholderData: keepPreviousData })
export const useGroups = (range: Range, branch?: number) => useQuery({ ...groupsQuery(range, branch), placeholderData: keepPreviousData })

const fiveMinutes = 5 * 60 * 1000
export const useToday = () => useQuery({
  queryKey: ['dashboard', 'today'], queryFn: () => getJson<Today>('/dashboard/today'), ...kept, staleTime: fiveMinutes, refetchInterval: fiveMinutes,
})
