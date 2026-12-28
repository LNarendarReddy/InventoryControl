const plain = new Intl.NumberFormat('en-IN', { maximumFractionDigits: 0 })
const short = new Intl.NumberFormat('en-IN', { minimumFractionDigits: 2, maximumFractionDigits: 2 })
const round = new Intl.NumberFormat('en-IN', { maximumFractionDigits: 2 })

export const count = (value: number) => plain.format(value)
export const rupees = (value: number) => `₹${plain.format(value)}`

/** Crores and lakhs, for cards and small labels. */
export const shortRupees = (value: number) => inUnits(value, short)
/** Without trailing zeros, for axes. */
export const axisRupees = (value: number) => inUnits(value, round)

function inUnits(value: number, format: Intl.NumberFormat) {
  const size = Math.abs(value)
  if (size >= 1e7) return `₹${format.format(value / 1e7)} Cr`
  if (size >= 1e5) return `₹${format.format(value / 1e5)} L`
  return rupees(value)
}

export const percent = (value: number, digits = 1) => `${(value * 100).toFixed(digits)}%`

const months = ['Jan', 'Feb', 'Mar', 'Apr', 'May', 'Jun', 'Jul', 'Aug', 'Sep', 'Oct', 'Nov', 'Dec']
export const fullDate = (iso: string) => iso.slice(0, 10).split('-').reverse().join('-')
export const shortDate = (iso: string) => `${Number(iso.slice(8, 10))} ${months[Number(iso.slice(5, 7)) - 1]}`
export const monthName = (iso: string) => `${months[Number(iso.slice(5, 7)) - 1]} ${iso.slice(0, 4)}`
export function clock(iso: string) {
  const [hour, minute] = iso.slice(11, 16).split(':').map(Number)
  return `${hour % 12 || 12}:${String(minute).padStart(2, '0')} ${hour < 12 ? 'AM' : 'PM'}`
}
