import { ModulePage } from '@/components/ModulePage'
import { ReportPage } from './ReportPage'

const openAtFirst = ['stock', 'stock.stock-reports', 'stock.transaction-reports']

export default function ReportsModule() {
  return <ModulePage moduleId="reports" title="Reports" filled menuPath="/reports/menu" openAtFirst={openAtFirst} page={(id) => <ReportPage key={id} reportId={id} />} />
}
