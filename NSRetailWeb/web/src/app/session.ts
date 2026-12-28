import { useQuery } from '@tanstack/react-query'
import { getJson } from '@/lib/api'

export interface Session {
  user: { userName: string; fullName: string; role: string }
  database: string
  years: { database: string; title: string }[]
  modules: { id: string; title: string }[]
}

export const useSession = () =>
  useQuery({ queryKey: ['session'], queryFn: ({ signal }) => getJson<Session>('/app/session', signal) })
