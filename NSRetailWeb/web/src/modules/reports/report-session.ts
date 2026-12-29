import { useSyncExternalStore } from 'react'
import { messageOf, post } from '@/lib/api'
import { daysFromToday, formatDate } from './dates'
import type { ReportDefinition, ReportInput, ReportResult } from './types'

export interface ReportState {
  input: ReportInput
  result?: ReportResult
  /** The filters of the shown result. The input may have changed since. */
  ran?: ReportInput
  error?: string
  startedAt?: number
  seconds?: number
}

const resultsKept = 3
const sessions = new Map<string, ReportSession>()

export function clearReportSessions() {
  sessions.forEach((session) => session.cancel())
  sessions.clear()
}

export function reportSession(definition: ReportDefinition) {
  let session = sessions.get(definition.id)
  if (!session) sessions.set(definition.id, session = new ReportSession(definition))
  return session
}

export function defaultInput(definition: ReportDefinition): ReportInput {
  const input: ReportInput = {
    branches: [],
    categories: definition.categories.filter((category) => category.ticked).map((category) => category.id),
    includes: definition.includes.filter((option) => option.default).map((option) => option.id),
    choices: {},
    running: false,
  }
  for (const filter of definition.filters) {
    if (filter.kind === 'date') input[filter.id as 'asOnDate' | 'fromDate' | 'toDate'] = daysFromToday(filter.defaultDays)
    if (filter.kind === 'period') input.periodicity = 'Daily'
    if (filter.kind === 'choice' || filter.kind === 'choices')
      input.choices[filter.id] = filter.options.filter((option) => option.ticked).map((option) => option.id)
  }
  input.branches = branchesFor(definition, input).filter((branch) => branch.ticked).map((branch) => branch.id)
  return input
}

/** Entries selected in the 'choice' filters, such as Dispatch IN. */
export const selectedOptions = (definition: ReportDefinition, input: ReportInput) => definition.filters
  .filter((filter) => filter.kind === 'choice')
  .flatMap((filter) => filter.options.filter((option) => input.choices[filter.id]?.includes(option.id)))

/** The branch list, which a selected entry can limit. Dispatch IN has stores only. */
export function branchesFor(definition: ReportDefinition, input: ReportInput) {
  const limits = selectedOptions(definition, input).flatMap((option) => (option.branches ? [new Set(option.branches)] : []))
  return limits.length === 0 ? definition.branches : definition.branches.filter((branch) => limits.every((limit) => limit.has(branch.id)))
}

const chosen = (all: { id: number; name: string }[], ids: number[], name: string) =>
  ids.length === all.length && all.length > 1 ? `All ${name}`
    : ids.length > 0 && ids.length <= 2 ? all.filter((entry) => ids.includes(entry.id)).map((entry) => entry.name).join(', ')
    : `${ids.length} of ${all.length} ${name}`

/** What a report covers, in words. */
export function scopeOf(definition: ReportDefinition, input: ReportInput) {
  const parts = definition.mode ? [`${input.running ? 'Running' : 'Processed'} ${definition.mode.toLowerCase()}`] : []
  for (const filter of definition.filters) {
    if (filter.kind === 'period') parts.push(input.periodicity ?? '')
    else if (filter.kind === 'branches') parts.push(chosen(branchesFor(definition, input), input.branches, 'branches'))
    else if (filter.kind === 'categories') parts.push(chosen(definition.categories, input.categories, 'categories'))
    else if (filter.kind === 'item') parts.push(input.item?.name ?? 'All items')
    else if (filter.kind === 'date') {
      const date = input[filter.id as 'asOnDate' | 'fromDate' | 'toDate']
      if (date) parts.push(`${filter.id === 'fromDate' ? 'From ' : filter.id === 'toDate' ? 'To ' : 'As on '}${formatDate(date)}`)
    } else parts.push(chosen(filter.options, input.choices[filter.id] ?? [], filter.label.toLowerCase()))
  }
  const includes = definition.includes.filter((option) => input.includes.includes(option.id)).map((option) => option.title)
  if (includes.length > 0) parts.push(`With ${includes.join(', ')}`)
  return parts.filter(Boolean).join(' · ')
}

/** Selects an entry. A narrowed branch selection stays, and all branches selected follows the new list. */
export function choose(definition: ReportDefinition, input: ReportInput, filterId: string, optionId: number): Partial<ReportInput> {
  const choices = { ...input.choices, [filterId]: [optionId] }
  const before = branchesFor(definition, input), after = branchesFor(definition, { ...input, choices })
  if (before.length === after.length) return { choices }
  const all = input.branches.length === before.length
  return { choices, branches: after.filter((branch) => all || input.branches.includes(branch.id)).map((branch) => branch.id) }
}

/** Filters and results of one report. They stay while the user moves between reports, and a search keeps running. */
export class ReportSession {
  private state: ReportState
  private readonly listeners = new Set<() => void>()
  private readonly reportId: string
  private abort?: AbortController

  constructor(definition: ReportDefinition) {
    this.reportId = definition.id
    this.state = { input: defaultInput(definition) }
  }

  readonly read = () => this.state
  readonly subscribe = (listener: () => void) => {
    this.listeners.add(listener)
    return () => { this.listeners.delete(listener) }
  }

  private set(change: Partial<ReportState>) {
    this.state = { ...this.state, ...change }
    this.listeners.forEach((listener) => listener())
  }

  setInput(change: Partial<ReportInput>) {
    this.set({ input: { ...this.state.input, ...change } })
  }

  fail(error: string) {
    this.set({ error })
  }

  cancel() {
    this.abort?.abort()
    this.abort = undefined
    this.set({ startedAt: undefined })
  }

  async search() {
    this.abort?.abort()
    const abort = this.abort = new AbortController()
    const startedAt = Date.now()
    this.set({ startedAt, error: undefined })
    const ran = this.state.input
    const { item, ...input } = ran
    try {
      const response = await post(`/reports/${this.reportId}/run`, { ...input, itemId: item?.itemId ?? null, itemCodeId: item?.itemCodeId ?? null }, abort.signal)
      const result: ReportResult = await response.json()
      if (this.abort !== abort) return
      this.set({ result, ran, startedAt: undefined, seconds: (Date.now() - startedAt) / 1000 })
      // Large results use a lot of memory, so only the latest few stay open.
      sessions.delete(this.reportId)
      sessions.set(this.reportId, this)
      const held = [...sessions.values()].filter((session) => session.state.result)
      held.slice(0, -resultsKept).forEach((session) => session.set({ result: undefined, ran: undefined }))
    } catch (error) {
      if (this.abort === abort) this.set({ error: messageOf(error), startedAt: undefined })
    }
  }
}

export const useReportState = (session: ReportSession) => useSyncExternalStore(session.subscribe, session.read)
