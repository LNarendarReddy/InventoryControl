import { Lock } from 'lucide-react'
import { ModulePage } from '@/components/ModulePage'
import { EmptyState, Waiting } from '@/components/States'
import { useRights, type Rights } from './data'
import { RolesPage } from './RolesPage'
import { UsersPage } from './UsersPage'

export default function UserAccessModule() {
  return <ModulePage moduleId="user-access" title="User Access" opensFirst page={(id) => <Page id={id} />} />
}

function Page({ id }: { id: string }) {
  const rights = useRights()
  if (!rights.data)
    return <Waiting error={rights.error} />
  const { users, roles }: Rights = rights.data
  if (id === 'users' && users) return <UsersPage rights={users} />
  if (id === 'roles' && roles) return <RolesPage canEdit={roles.editAccess} />
  return <EmptyState icon={Lock} text="You do not have access to this." />
}
