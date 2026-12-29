import { ClipboardList, Truck } from 'lucide-react'
import { Waiting } from '@/components/States'
import { change } from '@/lib/api'
import { useAdmin, type Entry, type Item, type ScreenRights } from './data'
import { ListPage } from './ListPage'
import { Ask, MasterForm, Window } from './parts'

export function BranchesPage({ rights }: { rights: ScreenRights }) {
  return (
    <ListPage title="Branches" path="/branches" noun="branch" nameColumn="BRANCHNAME" idColumn="BRANCHID" rights={rights}
      form={(item, on) => <BranchForm item={item} {...on} />}
      actions={!rights.update ? [] : [
        {
          icon: ClipboardList, label: 'Initiate stock counting of', open: (item, { onClose, onDone }) => (
            <Ask title="Initiate Stock Counting" button="Initiate" onClose={onClose}
              text={`Start a new stock counting in ${item.BRANCHNAME}? The accepted counting sheets of this branch are archived.`}
              run={() => change('POST', `/admin/branches/${item.BRANCHID}/stock-counting`)}
              onDone={() => onDone('Old sheets are archived, please wait for 10 mins and continue with stock counting.')} />
          ),
        },
        {
          icon: Truck, label: 'Stock dispatch status of', open: (item, { onClose, onDone }) => {
            const verb = item.StockDispatchEnabled === true ? 'Disable' : 'Enable'
            return (
              <Ask title={`${verb} Stock Dispatch`} text={`${verb} stock dispatch for ${item.BRANCHNAME}?`} button={verb} onClose={onClose}
                run={() => change('POST', `/admin/branches/${item.BRANCHID}/stock-dispatch/${verb.toLowerCase()}`)} onDone={() => onDone('Stock dispatch status updated.')} />
            )
          },
        },
      ]} />
  )
}

interface Lists { states: Entry[]; supervisors: Entry[]; grades: Entry[] }

function BranchForm({ item, onClose, onDone }: { item?: Item; onClose: () => void; onDone: (notice: string) => void }) {
  const lists = useAdmin<Lists>('/branches/form-lists')
  const text = (name: string) => String(item?.[name] ?? '')
  const id = (name: string) => (item?.[name] as number | null | undefined) || undefined
  const title = item ? `Edit Branch : ${item.BRANCHNAME}` : 'Add Branch'
  if (!lists.data) return <Window title={title} onClose={onClose}><Waiting error={lists.error} /></Window>
  // The present supervisor stays selectable, also after that user became in-active.
  const present = id('SUPERVISORID'), { states, grades } = lists.data
  const supervisors = !present || lists.data.supervisors.some((entry) => entry.id === present) ? lists.data.supervisors
    : [{ id: present, name: text('SUPERVISOR') || String(present) }, ...lists.data.supervisors]
  return (
    <MasterForm title={title} onClose={onClose} onSaved={(values) => onDone(`Branch ${values.name} is saved.`)}
      save={(values) => change(item ? 'PUT' : 'POST', `/admin/branches${item ? `/${item.BRANCHID}` : ''}`, values)}
      initial={{
        code: text('BRANCHCODE'), name: text('BRANCHNAME'), address: text('ADDRESS'), stateId: id('STATEID'), phone: text('PHONENO'), landline: text('LANDLINE'),
        email: text('EMAILID'), supervisorId: present, isWarehouse: item?.ISWAREHOUSE === true, enableDraftBills: item?.ENABLEDRAFTBILLS === true,
        gradeId: id('BRANCHGRADEID'), zone: text('BRANCHZONE'),
      }}
      fields={() => [
        { name: 'code', label: 'Branch Code', maxLength: 5 }, { name: 'name', label: 'Branch Name', maxLength: 100 },
        { name: 'address', label: 'Address', kind: 'area', maxLength: 500, wide: true },
        { name: 'stateId', label: 'State', kind: 'pick', options: states }, { name: 'phone', label: 'Phone No', maxLength: 20 },
        { name: 'landline', label: 'Land Line', maxLength: 20 }, { name: 'email', label: 'Email ID', maxLength: 50 },
        { name: 'supervisorId', label: 'Supervisor', kind: 'pick', options: supervisors },
        { name: 'gradeId', label: 'Branch Grade', kind: 'pick', options: grades, optional: true }, { name: 'zone', label: 'Zone', maxLength: 50, optional: true },
        { name: 'isWarehouse', label: 'Is Warehouse', kind: 'check', disabled: !!item }, { name: 'enableDraftBills', label: 'Enable Draft Bills', kind: 'check' },
      ]} />
  )
}
