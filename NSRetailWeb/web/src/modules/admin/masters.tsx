import { Waiting } from '@/components/States'
import { change } from '@/lib/api'
import { useAdmin, type Entry, type Item, type ScreenRights } from './data'
import { ListPage } from './ListPage'
import { MasterForm, Window, type Field, type Values } from './parts'

const text = (value: Item[string] | undefined) => (value === null || value === undefined ? '' : String(value))

interface FormProps {
  path: string
  noun: string
  id?: number
  name: string
  initial: Values
  fields: Field[]
  nameField: string
  onClose: () => void
  onDone: (notice: string) => void
}

function SimpleForm({ path, noun, id, name, initial, fields, nameField, onClose, onDone }: FormProps) {
  return (
    <MasterForm title={id ? `Edit ${noun} : ${name}` : `Add ${noun}`} initial={initial} fields={() => fields} onClose={onClose}
      save={(values) => change(id ? 'PUT' : 'POST', `/admin${path}${id ? `/${id}` : ''}`, values)}
      onSaved={(values) => onDone(`${values[nameField]} is saved.`)} />
  )
}

export function PaymentModesPage({ rights }: { rights: ScreenRights }) {
  return (
    <ListPage title="Modes Of Payment" path="/payment-modes" noun="mode of payment" nameColumn="MOPNAME" idColumn="MOPID" rights={rights}
      deleteText={(name) => `Are you sure you want to delete ${name}? It is also removed from every counter that uses it.`}
      form={(item, on) => (
        <SimpleForm path="/payment-modes" noun="Mode Of Payment" id={item?.MOPID as number} name={text(item?.MOPNAME)} nameField="name" {...on}
          initial={{ name: text(item?.MOPNAME), gatewayConfigurable: item?.ISGATEWAYCONFIGURABLE === true }}
          fields={[{ name: 'name', label: 'MOP', maxLength: 50 }, { name: 'gatewayConfigurable', label: 'Gateway Configurable', kind: 'check' }]} />
      )} />
  )
}

export function UnitsPage({ rights }: { rights: ScreenRights }) {
  return (
    <ListPage title="Units Of Measurement" path="/units" noun="unit" nameColumn="DISPLAYVALUE" idColumn="UOMID" rights={rights}
      form={(item, on) => <UnitForm item={item} {...on} />} />
  )
}

function UnitForm({ item, ...on }: { item?: Item; onClose: () => void; onDone: (notice: string) => void }) {
  const units = useAdmin<Entry[]>('/units/form-lists')
  if (!units.data) return <Window title="Unit Of Measurement" onClose={on.onClose}><Waiting error={units.error} /></Window>
  return (
    <SimpleForm path="/units" noun="Unit Of Measurement" id={item?.UOMID as number} name={text(item?.DISPLAYVALUE)} nameField="displayValue" {...on}
      initial={{ displayValue: text(item?.DISPLAYVALUE), baseUnitId: (item?.BASEUOMID as number) || undefined, multiplier: text(item?.MULTIPLIER) }}
      fields={[
        { name: 'displayValue', label: 'Display Value', maxLength: 20 }, { name: 'baseUnitId', label: 'Base UOM', kind: 'pick', options: units.data },
        { name: 'multiplier', label: 'Multiplier', kind: 'number', max: 999.99 },
      ]} />
  )
}

export function TaxPage({ rights }: { rights: ScreenRights }) {
  return (
    <ListPage title="Tax" path="/tax" noun="GST code" nameColumn="GSTCODE" idColumn="GSTID" rights={rights}
      form={(item, on) => (
        <SimpleForm path="/tax" noun="GST Code" id={item?.GSTID as number} name={text(item?.GSTCODE)} nameField="code" {...on}
          initial={{ code: text(item?.GSTCODE), cgst: text(item?.CGST), sgst: text(item?.SGST), igst: text(item?.IGST), cess: text(item?.CESS) }}
          fields={[
            { name: 'code', label: 'GST Code', maxLength: 20 }, { name: 'cgst', label: 'CGST %', kind: 'number' }, { name: 'sgst', label: 'SGST %', kind: 'number' },
            { name: 'igst', label: 'IGST %', kind: 'number' }, { name: 'cess', label: 'CESS %', kind: 'number' },
          ]} />
      )} />
  )
}

export function PrintersPage() {
  return (
    <ListPage title="Printer Master" path="/printers" noun="printer" nameColumn="PRINTERNAME" idColumn="PRINTERSETTINGSID" rights={{ create: true, update: true, delete: false }}
      form={(item, on) => <PrinterForm item={item} {...on} />} />
  )
}

function PrinterForm({ item, ...on }: { item?: Item; onClose: () => void; onDone: (notice: string) => void }) {
  const types = useAdmin<Entry[]>('/printers/form-lists')
  if (!types.data) return <Window title="Printer" onClose={on.onClose}><Waiting error={types.error} /></Window>
  return (
    <SimpleForm path="/printers" noun="Printer" id={item?.PRINTERSETTINGSID as number} name={text(item?.PRINTERNAME)} nameField="name" {...on}
      initial={{ typeId: (item?.PRINTERTYPEID as number) || undefined, name: text(item?.PRINTERNAME) }}
      fields={[
        { name: 'typeId', label: 'Printer Type', kind: 'pick', options: types.data },
        { name: 'name', label: 'Printer Name', maxLength: 500, wide: true, hint: 'Type the name exactly as Windows shows it under Printers. A web page cannot read the printers of the computer.' },
      ]} />
  )
}
