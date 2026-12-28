const pad = (value: number) => String(value).padStart(2, '0')

export const toIso = (date: Date) => `${date.getFullYear()}-${pad(date.getMonth() + 1)}-${pad(date.getDate())}`

export function daysFromToday(days: number) {
  const date = new Date()
  date.setDate(date.getDate() + days)
  return toIso(date)
}

/** Moves a date to the first or last day of its month, year or financial year (April to March). */
export function snapToPeriod(value: string | undefined, periodicity: string | undefined, edge: 'start' | 'end') {
  if (!value) return value
  const [year, month] = value.split('-').map(Number)
  const start = edge === 'start'
  switch (periodicity) {
    case 'Monthly':
      return toIso(start ? new Date(year, month - 1, 1) : new Date(year, month, 0))
    case 'Yearly':
      return start ? `${year}-01-01` : `${year}-12-31`
    case 'Fin. Yearly': {
      const firstYear = month >= 4 ? year : year - 1
      return start ? `${firstYear}-04-01` : `${firstYear + 1}-03-31`
    }
    default:
      return value
  }
}

const months = ['January', 'February', 'March', 'April', 'May', 'June', 'July', 'August', 'September', 'October', 'November', 'December']

function timeText(value: string) {
  const [hour, minute] = value.split(':').map(Number)
  return `${pad(hour % 12 || 12)}:${pad(minute)} ${hour < 12 ? 'AM' : 'PM'}`
}

export function formatDate(value: string, periodicity?: string | null) {
  const [date, time = ''] = value.split('T')
  const [year, month, day] = date.split('-')
  switch (periodicity) {
    case 'Hourly':
      return timeText(time)
    case 'Monthly':
      return `${months[Number(month) - 1]} ${year}`
    case 'Yearly':
      return year
    case 'Fin. Yearly':
      return `${year} ~ ${String(Number(year) + 1).slice(2)}`
  }
  const text = `${day}-${month}-${year}`
  return time && !time.startsWith('00:00:00') ? `${text} ${timeText(time)}` : text
}

export const formatTime = timeText
