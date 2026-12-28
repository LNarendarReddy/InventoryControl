import { useQueryClient } from '@tanstack/react-query'
import { useNavigate } from 'react-router'
import { getJson } from '@/lib/api'
import { defaultInput, reportSession } from '@/modules/reports/report-session'
import type { ReportDefinition, ReportInput } from '@/modules/reports/types'

export const salesReport = 'stock.transaction-reports.sales'
export const branchRegister = 'stock.stock-reports.stock-register.branch'
export const warehouseRegister = 'stock.stock-reports.stock-register.warehouse'

/** Opens a live report with the filters already filled in, and starts it. */
export function useOpenReport() {
  const client = useQueryClient()
  const navigate = useNavigate()
  return async (reportId: string, change: Partial<ReportInput>) => {
    const definition = await client.ensureQueryData({
      queryKey: ['report', reportId],
      queryFn: ({ signal }) => getJson<ReportDefinition>(`/reports/${reportId}`, signal),
    })
    const session = reportSession(definition)
    session.setInput({ ...defaultInput(definition), ...change })
    void session.search()
    navigate(`/reports/${reportId}`)
  }
}
