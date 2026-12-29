import { useQuery } from '@tanstack/react-query'
import { getJson } from '@/lib/api'
import type { ReportResult, ReportRow } from '@/modules/reports/types'

export interface ScreenRights { create: boolean; update: boolean; delete: boolean }
export interface Rights { screens: Record<string, ScreenRights | undefined>; clearHddNumber: boolean }
export interface Entry { id: number; name: string }

/** A row of a list with its values by column name. */
export type Item = Record<string, ReportRow[number]>
export const toItem = (result: ReportResult, row: ReportRow): Item =>
  Object.fromEntries(result.columns.map((column, index) => [column.name, row[index]]))

/** Everything of Admin is stored under 'admin', so a save refreshes all of it. */
export const useAdmin = <T,>(path: string, fresh = false) => useQuery({
  queryKey: ['admin', path], queryFn: ({ signal }) => getJson<T>(`/admin${path}`, signal), ...(fresh && { gcTime: 0, staleTime: 0 }),
})
