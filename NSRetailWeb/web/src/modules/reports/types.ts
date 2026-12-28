export interface MenuItem {
  id: string
  title: string
  available: boolean
  children: MenuItem[]
}

export interface Choice {
  id: number
  name: string
  ticked: boolean
}

/** An entry of a 'choice' or 'choices' filter. */
export interface FilterOption extends Choice {
  hint: string | null
  /** Limits the Branch list to these while this entry is selected. */
  branches: number[] | null
}

export interface ReportFilter {
  id: string
  label: string
  kind: 'date' | 'period' | 'branches' | 'categories' | 'item' | 'choice' | 'choices'
  required: boolean
  defaultDays: number
  periods: string[]
  adjustsDates: boolean
  options: FilterOption[]
}

export interface ReportDefinition {
  id: string
  title: string
  note: string | null
  /** Name of the transactions when the report has Processed and Running views. */
  mode: string | null
  filters: ReportFilter[]
  includes: { id: string; title: string; default: boolean }[]
  branches: Choice[]
  categories: Choice[]
}

export interface ItemCode {
  itemCodeId: number
  itemId: number
  code: string
  skuCode: string
  name: string
}

export interface ReportInput {
  asOnDate?: string
  fromDate?: string
  toDate?: string
  periodicity?: string
  branches: number[]
  categories: number[]
  item?: ItemCode
  /** Selected entries of the 'choice' and 'choices' filters, by filter id. */
  choices: Record<string, number[]>
  running: boolean
  includes: string[]
}

export interface ReportColumn {
  name: string
  title: string
  type: 'text' | 'number' | 'date' | 'time' | 'boolean'
  total: boolean
  hidden: boolean
}

export type Value = string | number | boolean | null
export type ReportRow = Value[]

export interface ReportResult {
  resultId: string
  periodicity: string | null
  columns: ReportColumn[]
  rows: ReportRow[]
}
