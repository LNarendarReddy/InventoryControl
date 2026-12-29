import { useQuery } from '@tanstack/react-query'
import { getJson } from '@/lib/api'
import type { ReportResult, ReportRow } from '@/modules/reports/types'

export interface Rights {
  users: { create: boolean; update: boolean; delete: boolean; editAccess: boolean } | null
  roles: { editAccess: boolean } | null
}

export interface Entry { id: number; name: string }

export interface FormLists {
  roles: Entry[]
  branches: Entry[]
  categories: Entry[]
  subCategories: (Entry & { categoryId: number })[]
  leads: Entry[]
}

export type Action = 'view' | 'create' | 'update' | 'delete' | 'execute'
export const actions: Action[] = ['view', 'create', 'update', 'delete', 'execute']

/** A line of the access list. Each action has the id to grant, or null when the line does not have it. */
export type AccessItem = { id: number; parentId: number | null; title: string } & Record<Action, number | null>
export interface AccessList { items: AccessItem[]; granted: number[] }

export type Status = 'active' | 'inactive' | 'all'

export const useRights = () =>
  useQuery({ queryKey: ['user-access'], queryFn: ({ signal }) => getJson<Rights>('/user-access', signal) })
export const useUsers = (status: Status) =>
  useQuery({ queryKey: ['users', status], queryFn: ({ signal }) => getJson<ReportResult>(`/users?status=${status}`, signal) })
export const useRoles = () =>
  useQuery({ queryKey: ['roles'], queryFn: ({ signal }) => getJson<Entry[]>('/roles', signal) })
export const useFormLists = () =>
  useQuery({ queryKey: ['users', 'form-lists'], queryFn: ({ signal }) => getJson<FormLists>('/users/form-lists', signal) })

/** A row of the user list with its values by column name. */
export type UserRow = Record<string, ReportRow[number]>
export const toUser = (result: ReportResult, row: ReportRow): UserRow =>
  Object.fromEntries(result.columns.map((column, index) => [column.name, row[index]]))
