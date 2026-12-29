import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query'
import { ArchiveRestore, PackageSearch, Plus, Trash2 } from 'lucide-react'
import { useDeferredValue, useState } from 'react'
import { RowButton } from '@/components/RowButton'
import { ErrorText, Waiting } from '@/components/States'
import { Button } from '@/components/ui/button'
import { Input } from '@/components/ui/input'
import { Select } from '@/components/ui/select'
import { change, getJson, messageOf } from '@/lib/api'
import { useAdmin, type Entry, type Item, type ScreenRights } from './data'
import { ListPage } from './ListPage'
import { Ask, MasterForm, Window } from './parts'

export function DealersPage({ rights }: { rights: ScreenRights }) {
  const [status, setStatus] = useState('active')
  const isActive = (item: Item) => item.STATUS === 'Active'
  return (
    <ListPage title="Dealers" path="/dealers" query={`?status=${status}`} noun="dealer" nameColumn="DEALERNAME" idColumn="DEALERID" rights={rights}
      toolbar={(
        <Select aria-label="Status" value={status} onChange={(event) => setStatus(event.target.value)}>
          <option value="active">Active</option>
          <option value="inactive">In-active</option>
          <option value="all">All</option>
        </Select>
      )}
      deletes={isActive} deleteText={(name) => `Are you sure you want to delete ${name}? The dealer becomes in-active and can be restored later.`}
      form={(item, on) => <DealerForm item={item} {...on} />}
      actions={[
        ...(rights.update ? [{
          icon: PackageSearch, label: 'Items of', open: (item: Item, { onClose }: { onClose: () => void }) =>
            <ItemsWindow id={item.DEALERID as number} name={String(item.DEALERNAME)} onClose={onClose} />,
        }] : []),
        ...(rights.delete ? [{
          icon: ArchiveRestore, label: 'UnDelete', shows: (item: Item) => !isActive(item),
          open: (item: Item, { onClose, onDone }: { onClose: () => void; onDone: (notice: string) => void }) => (
            <Ask title="UnDelete dealer" text={`Make ${item.DEALERNAME} active again?`} button="UnDelete" onClose={onClose}
              run={() => change('POST', `/admin/dealers/${item.DEALERID}/undelete`)} onDone={() => onDone(`${item.DEALERNAME} is active again.`)} />
          ),
        }] : []),
      ]} />
  )
}

function DealerForm({ item, onClose, onDone }: { item?: Item; onClose: () => void; onDone: (notice: string) => void }) {
  const lists = useAdmin<{ states: Entry[]; autoRunDays: Entry[] }>('/dealers/form-lists')
  const text = (name: string) => String(item?.[name] ?? '')
  const id = (name: string) => (item?.[name] as number | null | undefined) || undefined
  const title = item ? `Edit Supplier : ${item.DEALERNAME}` : 'Add Supplier'
  if (!lists.data) return <Window title={title} onClose={onClose}><Waiting error={lists.error} /></Window>
  const { states, autoRunDays } = lists.data
  return (
    <MasterForm title={title} onClose={onClose} onSaved={(values) => onDone(`${values.name} is saved.`)}
      save={(values) => change(item ? 'PUT' : 'POST', `/admin/dealers${item ? `/${item.DEALERID}` : ''}`, values)}
      onChange={(changed, old): Record<string, string> => (changed.same ?? old.same) === true && ('same' in changed || 'address' in changed)
        ? { shippingAddress: String(changed.address ?? old.address ?? '') } : {}}
      initial={{
        name: text('DEALERNAME'), address: text('ADDRESS'), shippingAddress: text('SHIPPINGADDRESS'), same: !!item && text('ADDRESS') !== '' && text('ADDRESS') === text('SHIPPINGADDRESS'),
        stateId: id('STATEID'), phone: text('PHONENO'), email: text('EMAILID'), gstin: text('GSTIN'), panNumber: text('PANNUMBER'), vendorCode: text('VENDORCODE'),
        autoRunFreqId: id('AUTORUNFREQID'),
      }}
      fields={(values) => [
        { name: 'name', label: 'Supplier Name', maxLength: 100 }, { name: 'vendorCode', label: 'Vendor Code', maxLength: 20 },
        { name: 'address', label: 'Billing Address', kind: 'area', maxLength: 500 },
        { name: 'shippingAddress', label: 'Shipping Address', kind: 'area', maxLength: 4000, disabled: values.same === true },
        { name: 'same', label: 'Shipping Address Same as Billing Address', kind: 'check', wide: true },
        { name: 'stateId', label: 'State', kind: 'pick', options: states }, { name: 'phone', label: 'Phone Number', maxLength: 20 },
        { name: 'email', label: 'Email', maxLength: 50 }, { name: 'gstin', label: 'GSTIN', maxLength: 20 }, { name: 'panNumber', label: 'Pan Number', maxLength: 20 },
        { name: 'autoRunFreqId', label: 'Auto-run Freq.', kind: 'pick', options: autoRunDays, optional: true },
      ]} />
  )
}

interface DealerItem {
  mapId: number | null
  itemId: number
  skuCode: string | null
  itemName: string | null
  categoryName: string | null
  subCategoryName: string | null
  brandName: string | null
  manufacturerName: string | null
}

const shownAtMost = 200

function ItemsWindow({ id, name, onClose }: { id: number; name: string; onClose: () => void }) {
  const queryClient = useQueryClient()
  const [adding, setAdding] = useState(false)
  const [search, setSearch] = useState('')
  const [asked, setAsked] = useState<DealerItem>()
  const text = useDeferredValue(search.trim())
  const mapped = useAdmin<DealerItem[]>(`/dealers/${id}/items`)
  const found = useQuery({
    queryKey: ['admin', 'dealer-items', id, text], enabled: adding && text.length >= 2,
    queryFn: ({ signal }) => getJson<DealerItem[]>(`/admin/dealers/${id}/items/find?search=${encodeURIComponent(text)}`, signal),
  })
  const alter = useMutation({
    mutationFn: (item: DealerItem) => adding ? change('POST', `/admin/dealers/${id}/items`, { itemId: item.itemId }) : change('DELETE', `/admin/dealers/${id}/items/${item.mapId}`),
    onSuccess: () => { setAsked(undefined); void queryClient.invalidateQueries({ queryKey: ['admin'] }) },
  })
  const source = adding ? found : mapped
  const matching = (source.data ?? []).filter((item) => adding || [item.skuCode, item.itemName, item.categoryName, item.brandName].join(' ').toLowerCase().includes(text.toLowerCase()))
  const show = (next: boolean) => { setAdding(next); setSearch(''); setAsked(undefined); alter.reset() }

  return (
    <Window wide title={`Items of ${name}`} onClose={onClose}>
      <div className="flex flex-wrap items-center gap-2">
        <Button size="sm" variant="outline" aria-pressed={!adding} onClick={() => show(false)}>Mapped items{mapped.data && ` (${mapped.data.length})`}</Button>
        <Button size="sm" variant="outline" aria-pressed={adding} onClick={() => show(true)}><Plus /> Map SKU</Button>
        <Input value={search} onChange={(event) => setSearch(event.target.value)} aria-label="Find item" className="w-auto min-w-40 flex-1"
          placeholder={adding ? 'Type at least 2 letters of the SKU code or item name' : 'Find in mapped items'} />
      </div>
      {asked && (
        <div role="alertdialog" aria-label="Confirm" className="flex flex-wrap items-center gap-2 rounded-md border border-ring bg-scope px-3 py-2">
          <span className="min-w-48 flex-1">{adding ? 'Map' : 'Remove'} {asked.skuCode} {asked.itemName} {adding ? 'to' : 'from'} {name}?</span>
          <Button size="sm" variant="outline" onClick={() => { setAsked(undefined); alter.reset() }}>Cancel</Button>
          <Button size="sm" variant={adding ? 'default' : 'destructive'} busy={alter.isPending} onClick={() => alter.mutate(asked)}>{adding ? 'Map' : 'Remove'}</Button>
          {alter.isError && <ErrorText className="w-full">{messageOf(alter.error)}</ErrorText>}
        </div>
      )}
      <div className="h-[50dvh] overflow-auto rounded-md border bg-card">
        {adding && text.length < 2 ? <p className="p-4 text-muted-foreground">Search for the item to map.</p>
          : !source.data ? <Waiting error={source.error} />
          : matching.length === 0 ? <p className="p-4 text-muted-foreground">No items found.</p> : (
            <table className="data-table min-w-[720px]">
              <thead><tr>{['', 'SKU Code', 'Item Name', 'Category', 'Sub Category', 'Brand', 'Manufacturer'].map((head) => <th key={head}>{head}</th>)}</tr></thead>
              <tbody>
                {matching.slice(0, shownAtMost).map((item) => (
                  <tr key={item.mapId ?? item.itemId}>
                    <td className="w-11 px-1! py-0!"><RowButton danger={!adding} icon={adding ? Plus : Trash2} label={`${adding ? 'Map' : 'Remove'} ${item.itemName}`} onClick={() => { alter.reset(); setAsked(item) }} /></td>
                    {[item.skuCode, item.itemName, item.categoryName, item.subCategoryName, item.brandName, item.manufacturerName].map((value, index) => <td key={index}>{value}</td>)}
                  </tr>
                ))}
              </tbody>
            </table>
          )}
      </div>
      {(matching.length > shownAtMost || (adding && matching.length === 100)) && <p className="text-xs text-muted-foreground">Only the first {adding ? 100 : shownAtMost} are shown. Type more to narrow the list.</p>}
    </Window>
  )
}
