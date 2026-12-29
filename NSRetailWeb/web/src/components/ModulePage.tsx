import { useQuery } from '@tanstack/react-query'
import type { ReactNode } from 'react'
import { Navigate, Route, Routes, useParams } from 'react-router'
import { EmptyState, Waiting } from '@/components/States'
import { SideMenu, type MenuItem } from '@/components/SideMenu'
import { Button } from '@/components/ui/button'
import { getJson, messageOf } from '@/lib/api'

interface Props {
  moduleId: string
  title: string
  /** Address of the menu, when it is not that of the module menus. */
  menuPath?: string
  openAtFirst?: string[]
  /** The page of an entry that is on the web. */
  page?: (id: string) => ReactNode
  /** The open entry of the menu is a filled blue row, as in Reports. */
  filled?: boolean
  /** Opens the first available entry at once. Otherwise the user first chooses one. */
  opensFirst?: boolean
}

const entries = (items: MenuItem[]): MenuItem[] => items.flatMap((item) => (item.children.length > 0 ? entries(item.children) : [item]))

/** A module with its menu on the left and the chosen page beside it. Every module except the dashboard uses this. */
export function ModulePage({ moduleId, title, menuPath, openAtFirst, page, filled, opensFirst }: Props) {
  const menu = useQuery({
    queryKey: ['menu', moduleId], queryFn: ({ signal }) => getJson<MenuItem[]>(menuPath ?? `/app/menu/${moduleId}`, signal),
  })
  if (!menu.data)
    return menu.isError
      ? <EmptyState title={`The menu of ${title} could not be loaded`} text={messageOf(menu.error)}><Button onClick={() => menu.refetch()}>Try again</Button></EmptyState>
      : <Waiting />
  const first = opensFirst ? entries(menu.data).find((item) => item.available) : undefined
  return (
    <div className="relative flex h-full">
      <SideMenu moduleId={moduleId} title={title} items={menu.data} openAtFirst={openAtFirst} filled={filled} />
      <main className="min-w-0 flex-1">
        <Routes>
          <Route index element={first ? <Navigate to={`/${moduleId}/${first.id}`} replace />
            : <EmptyState title={title} text="Choose an entry from the menu on the left, or search for it by name." />} />
          <Route path=":id" element={<Selected items={entries(menu.data)} page={page} />} />
        </Routes>
      </main>
    </div>
  )
}

function Selected({ items, page }: { items: MenuItem[]; page?: (id: string) => ReactNode }) {
  const { id = '' } = useParams()
  const item = items.find((entry) => entry.id === id)
  if (!item) return <EmptyState title="Page not found" text="It does not exist, or you do not have access to it." />
  return (item.available && page?.(id)) || <EmptyState title={item.title} text="This is not on the web yet. Use the Windows app for now." />
}
