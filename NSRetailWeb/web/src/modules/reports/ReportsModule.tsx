import { useQuery } from '@tanstack/react-query'
import { FileSpreadsheet } from 'lucide-react'
import { Route, Routes, useParams } from 'react-router'
import { Button } from '@/components/ui/button'
import { getJson, messageOf } from '@/lib/api'
import { ReportMenu } from './ReportMenu'
import { ReportPage } from './ReportPage'
import type { MenuItem } from './types'

const find = (items: MenuItem[], id: string): MenuItem | undefined => {
  for (const item of items) {
    const found = item.id === id ? item : find(item.children, id)
    if (found) return found
  }
}

export default function ReportsModule() {
  const menu = useQuery({ queryKey: ['report-menu'], queryFn: ({ signal }) => getJson<MenuItem[]>('/reports/menu', signal) })
  if (menu.isError)
    return <Message title="The report menu could not be loaded" text={messageOf(menu.error)}><Button onClick={() => menu.refetch()}>Try again</Button></Message>
  return (
    <div className="relative flex h-full">
      <ReportMenu items={menu.data ?? []} />
      <main className="min-w-0 flex-1">
        <Routes>
          <Route index element={<Message title="Choose a report" text="Pick a report from the menu on the left, or search for it by name." />} />
          <Route path=":id" element={menu.data && <Selected items={menu.data} />} />
        </Routes>
      </main>
    </div>
  )
}

function Selected({ items }: { items: MenuItem[] }) {
  const { id = '' } = useParams()
  const item = find(items, id)
  if (!item || item.children.length > 0) return <Message title="Report not found" text="It does not exist, or you do not have access to it." />
  if (!item.available) return <Message title={item.title} text="This report is not on the web yet. Use the Windows app for now." />
  return <ReportPage key={id} reportId={id} />
}

function Message({ title, text, children }: { title: string; text: string; children?: React.ReactNode }) {
  return (
    <div className="grid h-full place-items-center p-6 text-center">
      <div>
        <FileSpreadsheet className="mx-auto mb-3 size-9 text-muted-foreground/60" strokeWidth={1.5} />
        <h1 className="text-base font-semibold">{title}</h1>
        <p className="mb-4 text-muted-foreground">{text}</p>
        {children}
      </div>
    </div>
  )
}
