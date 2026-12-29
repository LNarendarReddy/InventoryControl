import { useId, useState, type KeyboardEvent, type PointerEvent } from 'react'
import { useExpanded } from './expand'
import { axisRupees, percent, shortRupees } from './format'
import { useSize, useTip, type TipRow } from './parts'

export interface Point { key: string; label: string; title: string; values: number[] }
export interface Series { name: string; color: string }

const pad = { top: 10, right: 8, bottom: 24, left: 66 }

function niceTicks(max: number) {
  if (max <= 0) return [0, 1]
  const raw = max / 4
  const power = 10 ** Math.floor(Math.log10(raw))
  const step = [1, 2, 2.5, 5, 10].map((factor) => factor * power).find((value) => value >= raw)!
  return Array.from({ length: Math.ceil(max / step) + 1 }, (_, i) => i * step)
}

interface TimeChartProps {
  kind: 'columns' | 'line'
  points: Point[]
  series: Series[]
  label: string
  format: (value: number) => string
  axis?: (value: number) => string
  onOpen?: (point: Point) => void
}

/** Columns or one line over time. The pointer, or the arrow keys, picks the nearest date. */
export function TimeChart({ kind, points, series, label, format, axis = axisRupees, onOpen }: TimeChartProps) {
  const [ref, { width, height }] = useSize()
  const expanded = useExpanded()
  const [active, setActive] = useState<number>()
  const { show, hide, node } = useTip()

  const ticks = niceTicks(Math.max(0, ...points.flatMap((point) => point.values)))
  const top = ticks[ticks.length - 1]
  const fill = useId()
  const plotWidth = Math.max(0, width - pad.left - pad.right)
  const plotHeight = height - pad.top - pad.bottom
  const slot = plotWidth / Math.max(1, points.length)
  const x = (index: number) => pad.left + slot * (index + 0.5)
  const y = (value: number) => pad.top + plotHeight * (1 - Math.max(0, value) / top)
  const every = Math.max(1, Math.ceil(points.length / Math.max(1, Math.floor(plotWidth / 64))))
  const bar = Math.min(expanded ? 36 : 24, Math.max(1.5, (slot * 0.72 - 2) / series.length))

  const pick = (index: number, at: { clientX: number; clientY: number } | Element) => {
    setActive(index)
    const point = points[index]
    show(at, point.title, series.map(({ name, color }, i): TipRow => ({ label: name, value: format(point.values[i]), color })))
  }
  const leave = () => { setActive(undefined); hide() }
  const indexAt = (event: { clientX: number; currentTarget: Element }) => {
    const left = event.currentTarget.getBoundingClientRect().left
    return Math.min(points.length - 1, Math.max(0, Math.floor((event.clientX - left - pad.left) / slot)))
  }
  const onKey = (event: KeyboardEvent<SVGSVGElement>) => {
    const move = { ArrowLeft: -1, ArrowRight: 1 }[event.key]
    if (move) {
      event.preventDefault()
      const next = Math.min(points.length - 1, Math.max(0, (active ?? (move > 0 ? -1 : points.length)) + move))
      const box = event.currentTarget.getBoundingClientRect()
      pick(next, { clientX: box.left + x(next), clientY: box.top + height / 2 })
    } else if (event.key === 'Enter' && active !== undefined) onOpen?.(points[active])
  }

  const line = points.map((point, i) => `${i ? 'L' : 'M'}${x(i)},${y(point.values[0])}`).join('')
  const base = y(0)
  return (
    <div ref={ref} className={expanded ? 'min-h-60 flex-1' : 'h-60'}>
      {width > 0 && points.length > 0 && (
        <svg
          width={width} height={height} role="img" aria-label={label} tabIndex={0}
          className={`focus-inset block rounded-sm ${onOpen ? 'cursor-pointer' : ''}`}
          onPointerMove={(event: PointerEvent<SVGSVGElement>) => pick(indexAt(event), event)}
          onPointerLeave={leave} onBlur={leave} onKeyDown={onKey}
          onClick={(event) => onOpen?.(points[indexAt(event)])}
        >
          {ticks.map((tick) => (
            <g key={tick}>
              <line x1={pad.left} x2={width - pad.right} y1={y(tick)} y2={y(tick)} stroke="var(--chart-grid)" strokeWidth={1} />
              <text x={pad.left - 8} y={y(tick) + 4} textAnchor="end" className="fill-muted-foreground text-xs tabular-nums">{axis(tick)}</text>
            </g>
          ))}
          {active !== undefined && (kind === 'columns'
            ? <rect x={x(active) - slot / 2} y={pad.top} width={slot} height={plotHeight} fill="var(--accent)" opacity={0.8} />
            : <line x1={x(active)} x2={x(active)} y1={pad.top} y2={base} stroke="var(--muted-foreground)" strokeWidth={1} />)}
          {kind === 'columns' && points.map((point, i) => point.values.map((value, s) => {
            const tall = base - y(value)
            const round = Math.min(4, bar / 2, tall)
            const left = x(i) - (series.length * bar + (series.length - 1) * 2) / 2 + s * (bar + 2)
            return tall > 0 && (
              <path key={`${point.key}-${s}`} fill={series[s].color}
                d={`M${left},${base}V${y(value) + round}q0,${-round} ${round},${-round}h${bar - 2 * round}q${round},0 ${round},${round}V${base}Z`} />
            )
          }))}
          {kind === 'line' && (
            <>
              <linearGradient id={fill} x1="0" y1="0" x2="0" y2="1">
                <stop offset="0" stopColor={series[0].color} stopOpacity={0.16} /><stop offset="1" stopColor={series[0].color} stopOpacity={0} />
              </linearGradient>
              <path d={`${line}L${x(points.length - 1)},${base}L${x(0)},${base}Z`} fill={`url(#${fill})`} />
              <path d={line} fill="none" stroke={series[0].color} strokeWidth={2} strokeLinejoin="round" strokeLinecap="round" />
              {points.map((point, i) => (slot >= 12 || i === active) && (
                <circle key={point.key} cx={x(i)} cy={y(point.values[0])} r={i === active ? 5 : 3} fill={i === active ? series[0].color : 'var(--card)'} stroke={i === active ? 'var(--card)' : series[0].color} strokeWidth={2} />
              ))}
            </>
          )}
          {points.map((point, i) => i % every === 0 && (
            <text key={point.key} x={x(i)} y={height - 5} textAnchor="middle" className="fill-muted-foreground text-xs">{point.label}</text>
          ))}
        </svg>
      )}
      {node}
    </div>
  )
}

export interface Slice { id: number | null; name: string; mark?: string; value: number; color: string; ink: string }

/** A donut with the rank inside each slice. The names and values are listed beside it. */
export function Donut({ slices, total, center, active, onActive, onOpen }: {
  slices: Slice[]
  total: number
  center: string
  active?: number
  onActive: (index?: number) => void
  onOpen: (slice: Slice) => void
}) {
  const { show, hide, node } = useTip()
  const drawn = useExpanded() ? 340 : 230
  const size = 230, outer = 112, inner = 68
  const at = (radius: number, turn: number) =>
    `${size / 2 + radius * Math.sin(turn * 2 * Math.PI)},${size / 2 - radius * Math.cos(turn * 2 * Math.PI)}`
  let turn = 0
  return (
    <>
      <svg width={drawn} height={drawn} viewBox={`0 0 ${size} ${size}`} role="img" aria-label="Share of sales by branch" className="shrink-0">
        {slices.map((slice, i) => {
          const share = total > 0 ? slice.value / total : 0
          const start = turn, end = turn + Math.min(share, 0.9999), middle = (start + end) / 2
          turn += share
          if (share <= 0) return null
          const large = end - start > 0.5 ? 1 : 0
          const [textX, textY] = at((outer + inner) / 2, middle).split(',').map(Number)
          return (
            <g key={slice.name} opacity={active === undefined || active === i ? 1 : 0.45} className={slice.id === null ? '' : 'cursor-pointer'}
              onPointerMove={(event) => { onActive(i); show(event, slice.name, [{ label: `${percent(share)} of sales`, value: shortRupees(slice.value) }]) }}
              onPointerLeave={() => { onActive(undefined); hide() }}
              onClick={() => slice.id !== null && onOpen(slice)}>
              <path d={`M${at(outer, start)}A${outer},${outer} 0 ${large} 1 ${at(outer, end)}L${at(inner, end)}A${inner},${inner} 0 ${large} 0 ${at(inner, start)}Z`}
                fill={slice.color} stroke="var(--card)" strokeWidth={2} />
              {share > 0.018 && <text x={textX} y={textY + 4} textAnchor="middle" fill={slice.ink} className="text-xs font-semibold">{slice.mark ?? (slice.id === null ? 'Others' : i + 1)}</text>}
            </g>
          )
        })}
        <text x={size / 2} y={size / 2} textAnchor="middle" className="fill-foreground text-xl font-bold">{shortRupees(total)}</text>
        <text x={size / 2} y={size / 2 + 18} textAnchor="middle" className="fill-muted-foreground text-xs">{center}</text>
      </svg>
      {node}
    </>
  )
}
