import type { ReactNode } from 'react'
import { ModulePage } from '@/components/ModulePage'
import { Waiting } from '@/components/States'
import { BranchesPage } from './BranchesPage'
import { CountersPage } from './CountersPage'
import { useAdmin, type Rights } from './data'
import { DealersPage } from './DealersPage'
import { PaymentModesPage, PrintersPage, TaxPage, UnitsPage } from './masters'
import { ClearProcedureCachePage, ClearTestSalesPage, PosReleasesPage, SyncStatusPage } from './system'

export default function AdminModule() {
  return <ModulePage moduleId="admin" title="Admin" opensFirst page={(id) => <Page key={id} id={id} />} />
}

function Page({ id }: { id: string }): ReactNode {
  const rights = useAdmin<Rights>('')
  if (!rights.data) return <Waiting error={rights.error} />
  const screen = rights.data.screens[id] ?? { create: false, update: false, delete: false }
  switch (id) {
    case 'branch.branches': return <BranchesPage rights={screen} />
    case 'branch.counters': return <CountersPage rights={screen} clearHdd={rights.data.clearHddNumber} />
    case 'branch.pos-releases': return <PosReleasesPage />
    case 'supplier.dealers': return <DealersPage rights={screen} />
    case 'other.modes-of-payment': return <PaymentModesPage rights={screen} />
    case 'other.units': return <UnitsPage rights={screen} />
    case 'other.tax': return <TaxPage rights={screen} />
    case 'other.printers': return <PrintersPage />
    case 'sync.sync-status': return <SyncStatusPage canDelete={screen.delete} />
    case 'sync.clear-test-sales': return <ClearTestSalesPage />
    case 'database.clear-procedure-cache': return <ClearProcedureCachePage />
    default: return null
  }
}
