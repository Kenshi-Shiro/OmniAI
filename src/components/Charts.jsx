import { useRef, useEffect, useMemo } from 'react'

export function ChartArea({ 
  data, 
  xKey, 
  yKeys, 
  colors, 
  height = 300, 
  showGrid = true, 
  showTooltip = true,
  yFormatter,
  xFormatter,
  className = '',
  strokeWidth = 2,
  fillOpacity = 0.08,
  curve = 'monotone',
}) {
  const containerRef = useRef(null)
  const tooltipRef = useRef(null)
  const [hoverIndex, setHoverIndex] = useState(null)

  const { width } = useMemo(() => {
    if (!containerRef.current) return { width: 0, height }
    return { width: containerRef.current.clientWidth, height }
  }, [height])

  const margins = { top: 20, right: 40, bottom: 40, left: 50 }
  const innerWidth = width - margins.left - margins.right
  const innerHeight = height - margins.top - margins.bottom

  if (!data.length || innerWidth <= 0) {
    return (
      <div ref={containerRef} className={`chart-container ${className}`} style={{ height, minHeight: height }}>
        <svg width="100%" height="100%" viewBox={`0 0 ${width} ${height}`}>
          {showGrid && (
            <g stroke="var(--color-border)" strokeWidth="0.5">
              {[0, 0.25, 0.5, 0.75, 1].map((y, i) => (
                <line key={i} x1={margins.left} y1={margins.top + innerHeight * y} x2={width - margins.right} y2={margins.top + innerHeight * y} />
              ))}
              {data.map((_, i) => {
                const x = margins.left + (innerWidth / Math.max(1, data.length - 1)) * i
                return <line key={i} x1={x} y1={margins.top} x2={x} y2={margins.top + innerHeight} />
              })}
            </g>
          )}
        </svg>
      </div>
    )
  }

  const allValues = data.flatMap(d => yKeys.map(k => d[k])).filter(v => v != null)
  const minY = Math.min(...allValues, 0)
  const maxY = Math.max(...allValues)
  const yRange = maxY - minY || 1

  const getX = (i) => margins.left + (innerWidth / Math.max(1, data.length - 1)) * i
  const getY = (value) => margins.top + innerHeight - ((value - minY) / yRange) * innerHeight

  const paths = yKeys.map((key, keyIndex) => {
    const points = data.map((d, i) => [getX(i), getY(d[key] ?? minY)])
    const pathData = points.map((p, i) => `${i === 0 ? 'M' : 'L'} ${p[0]} ${p[1]}`).join(' ')
    return (
      <g key={key}>
        <path
          d={pathData}
          stroke={colors[keyIndex]}
          strokeWidth={strokeWidth}
          fill="none"
          strokeLinecap="round"
          strokeLinejoin="round"
        />
        {fillOpacity > 0 && (
          <path
            d={`${pathData} L${points[points.length - 1][0]} ${margins.top + innerHeight} L${points[0][0]} ${margins.top + innerHeight} Z`}
            fill={colors[keyIndex]}
            fillOpacity={fillOpacity}
          />
        )}
      </g>
    )
  })

  const dots = showTooltip && hoverIndex != null && (
    <g>
      {yKeys.map((key, keyIndex) => {
        const value = data[hoverIndex][key]
        if (value == null) return null
        const x = getX(hoverIndex)
        const y = getY(value)
        return (
          <g key={key}>
            <circle cx={x} cy={y} r={4} fill={colors[keyIndex]} stroke="var(--color-bg-card)" strokeWidth={2} />
          </g>
        )
      })}
    </g>
  )

  const tooltip = showTooltip && hoverIndex != null && (
    <div
      ref={tooltipRef}
      style={{
        position: 'absolute',
        left: getX(hoverIndex) + margins.left + 10,
        top: margins.top + 10,
        transform: 'translateX(-50%)',
        background: 'var(--color-text-primary)',
        color: 'var(--color-button-primary-text)',
        padding: '8px 12px',
        borderRadius: 'var(--radius-md)',
        fontSize: 12,
        pointerEvents: 'none',
        zIndex: 10,
        whiteSpace: 'nowrap',
        boxShadow: '0 4px 12px var(--color-shadow-hover)',
      }}
    >
      <div style={{ fontWeight: 600, marginBottom: 4 }}>
        {xFormatter ? xFormatter(data[hoverIndex][xKey]) : data[hoverIndex][xKey]}
      </div>
      {yKeys.map((key, keyIndex) => (
        <div key={key} style={{ display: 'flex', alignItems: 'center', gap: 6, color: colors[keyIndex] }}>
          <span style={{ width: 8, height: 8, borderRadius: '50%', background: colors[keyIndex] }} />
          <span>{key}: {yFormatter ? yFormatter(data[hoverIndex][key]) : data[hoverIndex][key]?.toLocaleString()}</span>
        </div>
      ))}
    </div>
  )

  const handleMouseMove = (e) => {
    const rect = containerRef.current?.getBoundingClientRect()
    if (!rect) return
    const mouseX = e.clientX - rect.left
    const relativeX = mouseX - margins.left
    if (relativeX < 0 || relativeX > innerWidth) {
      setHoverIndex(null)
      return
    }
    const index = Math.round(relativeX / (innerWidth / Math.max(1, data.length - 1)))
    setHoverIndex(Math.max(0, Math.min(data.length - 1, index)))
  }

  const handleMouseLeave = () => setHoverIndex(null)

  return (
    <div
      ref={containerRef}
      className={`chart-container ${className}`}
      style={{ height, minHeight: height, position: 'relative' }}
      onMouseMove={handleMouseMove}
      onMouseLeave={handleMouseLeave}
    >
      <svg width="100%" height="100%" viewBox={`0 0 ${width} ${height}`}>
        {showGrid && (
          <g stroke="var(--color-border)" strokeWidth="0.5">
            {[0, 0.25, 0.5, 0.75, 1].map((y, i) => (
              <line key={i} x1={margins.left} y1={margins.top + innerHeight * y} x2={width - margins.right} y2={margins.top + innerHeight * y} />
            ))}
            {data.map((_, i) => {
              const x = margins.left + (innerWidth / Math.max(1, data.length - 1)) * i
              return <line key={i} x1={x} y1={margins.top} x2={x} y2={margins.top + innerHeight} />
            })}
          </g>
        )}
        
        <g transform={`translate(0, 0)`}>
          {paths}
          {dots}
        </g>

        <g fontSize={11} fill="var(--color-text-muted)">
          {yKeys.length === 1 && [0, 0.25, 0.5, 0.75, 1].map((y, i) => (
            <text key={i} x={margins.left - 12} y={margins.top + innerHeight * y + 4} textAnchor="end" dominantBaseline="middle">
              {yFormatter ? yFormatter(maxY - (maxY - minY) * y) : Math.round(maxY - (maxY - minY) * y)}
            </text>
          ))}
          {data.map((d, i) => {
            if (i % Math.ceil(data.length / 8) !== 0 && i !== data.length - 1) return null
            const x = getX(i)
            return (
              <text key={i} x={x} y={margins.top + innerHeight + 20} textAnchor="middle" dominantBaseline="hanging">
                {xFormatter ? xFormatter(d[xKey]) : d[xKey]}
              </text>
            )
          })}
        </g>
      </svg>
      {tooltip}
    </div>
  )
}

import { useState } from 'react'

export function ChartBar({ 
  data, 
  xKey, 
  yKeys, 
  colors, 
  height = 300, 
  showGrid = true,
  yFormatter,
  className = '',
  barRatio = 0.7,
  stacked = false,
}) {
  const containerRef = useRef(null)
  const [hoverIndex, setHoverIndex] = useState(null)

  const { width } = useMemo(() => {
    if (!containerRef.current) return { width: 0, height }
    return { width: containerRef.current.clientWidth, height }
  }, [height])

  const margins = { top: 20, right: 20, bottom: 40, left: 50 }
  const innerWidth = width - margins.left - margins.right
  const innerHeight = height - margins.top - margins.bottom

  if (!data.length || innerWidth <= 0) {
    return <div ref={containerRef} className={`chart-container ${className}`} style={{ height, minHeight: height }} />
  }

  const allValues = stacked 
    ? data.map(d => yKeys.reduce((sum, k) => sum + (d[k] || 0), 0))
    : data.flatMap(d => yKeys.map(k => d[k])).filter(v => v != null)
  const minY = Math.min(...allValues, 0)
  const maxY = Math.max(...allValues)
  const yRange = maxY - minY || 1

  const getX = (i) => margins.left + (innerWidth / data.length) * i
  const getY = (value) => margins.top + innerHeight - ((value - minY) / yRange) * innerHeight
  const barWidth = (innerWidth / data.length) * barRatio
  const barSpacing = (innerWidth / data.length) * (1 - barRatio) / 2

  const bars = data.map((d, i) => {
    const x = getX(i) + barSpacing
    if (stacked) {
      let yBase = 0
      return yKeys.map((key, keyIndex) => {
        const value = d[key] || 0
        const y = getY(yBase + value)
        const height = getY(yBase) - y
        yBase += value
        return (
          <rect
            key={key}
            x={x}
            y={y}
            width={barWidth}
            height={height}
            fill={colors[keyIndex]}
            rx={2}
          />
        )
      })
    }
    return yKeys.map((key, keyIndex) => {
      const value = d[key] || 0
      const y = getY(value)
      const height = innerHeight - (y - margins.top)
      const barX = x + (barWidth / yKeys.length) * keyIndex
      const singleBarWidth = barWidth / yKeys.length
      return (
        <rect
          key={key}
          x={barX}
          y={y}
          width={singleBarWidth}
          height={height}
          fill={colors[keyIndex]}
          rx={2}
        />
      )
    })
  })

  const handleMouseMove = (e) => {
    const rect = containerRef.current?.getBoundingClientRect()
    if (!rect) return
    const mouseX = e.clientX - rect.left
    const relativeX = mouseX - margins.left
    if (relativeX < 0 || relativeX > innerWidth) {
      setHoverIndex(null)
      return
    }
    const index = Math.floor(relativeX / (innerWidth / data.length))
    setHoverIndex(Math.max(0, Math.min(data.length - 1, index)))
  }

  return (
    <div
      ref={containerRef}
      className={`chart-container ${className}`}
      style={{ height, minHeight: height, position: 'relative' }}
      onMouseMove={handleMouseMove}
      onMouseLeave={() => setHoverIndex(null)}
    >
      <svg width="100%" height="100%" viewBox={`0 0 ${width} ${height}`}>
        {showGrid && (
          <g stroke="var(--color-border)" strokeWidth="0.5">
            {[0, 0.25, 0.5, 0.75, 1].map((y, i) => (
              <line key={i} x1={margins.left} y1={margins.top + innerHeight * y} x2={width - margins.right} y2={margins.top + innerHeight * y} />
            ))}
          </g>
        )}
        <g>{bars}</g>
        <g fontSize={11} fill="var(--color-text-muted)">
          {[0, 0.25, 0.5, 0.75, 1].map((y, i) => (
            <text key={i} x={margins.left - 12} y={margins.top + innerHeight * y + 4} textAnchor="end" dominantBaseline="middle">
              {yFormatter ? yFormatter(maxY - (maxY - minY) * y) : Math.round(maxY - (maxY - minY) * y)}
            </text>
          ))}
          {data.map((d, i) => {
            if (i % Math.ceil(data.length / 10) !== 0 && i !== data.length - 1) return null
            const x = getX(i) + (innerWidth / data.length) / 2
            return (
              <text key={i} x={x} y={margins.top + innerHeight + 20} textAnchor="middle" dominantBaseline="hanging">
                {d[xKey]}
              </text>
            )
          })}
        </g>
      </svg>
      {hoverIndex != null && (
        <div style={{
          position: 'absolute',
          left: getX(hoverIndex) + margins.left + (innerWidth / data.length) / 2,
          top: margins.top + 10,
          transform: 'translateX(-50%)',
          background: 'var(--color-text-primary)',
          color: 'var(--color-button-primary-text)',
          padding: '8px 12px',
          borderRadius: 'var(--radius-md)',
          fontSize: 12,
          pointerEvents: 'none',
          zIndex: 10,
          whiteSpace: 'nowrap',
          boxShadow: '0 4px 12px var(--color-shadow-hover)',
        }}>
          <div style={{ fontWeight: 600, marginBottom: 4 }}>{data[hoverIndex][xKey]}</div>
          {yKeys.map((key, keyIndex) => (
            <div key={key} style={{ display: 'flex', alignItems: 'center', gap: 6, color: colors[keyIndex] }}>
              <span style={{ width: 8, height: 8, borderRadius: '50%', background: colors[keyIndex] }} />
              <span>{key}: {yFormatter ? yFormatter(data[hoverIndex][key]) : data[hoverIndex][key]?.toLocaleString()}</span>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}

export function ChartLine({ 
  data, 
  xKey, 
  yKeys, 
  colors, 
  height = 200, 
  showArea = false,
  strokeWidth = 2,
  className = '',
}) {
  return (
    <ChartArea
      data={data}
      xKey={xKey}
      yKeys={yKeys}
      colors={colors}
      height={height}
      showGrid={false}
      showTooltip={false}
      fillOpacity={showArea ? 0.1 : 0}
      strokeWidth={strokeWidth}
      className={className}
    />
  )
}

export function ChartPie({ 
  data, 
  valueKey, 
  labelKey, 
  colors, 
  size = 200, 
  innerRadius = 0.6,
  className = '',
  showLabels = true,
}) {
  const total = data.reduce((sum, d) => sum + (d[valueKey] || 0), 0)
  
  return (
    <div className={`chart-container ${className}`} style={{ width: size, height: size, position: 'relative' }}>
      <svg width={size} height={size} viewBox={`0 0 ${size} ${size}`}>
        <g transform={`translate(${size/2}, ${size/2})`}>
          let startAngle = -90
          {data.map((d, i) => {
            const value = d[valueKey] || 0
            const angle = (value / total) * 360
            const endAngle = startAngle + angle
            const largeArc = angle > 180 ? 1 : 0
            
            const startRad = (startAngle * Math.PI) / 180
            const endRad = (endAngle * Math.PI) / 180
            
            const outerR = size / 2 - 2
            const innerR = outerR * innerRadius
            
            const x1 = outerR * Math.cos(startRad)
            const y1 = outerR * Math.sin(startRad)
            const x2 = outerR * Math.cos(endRad)
            const y2 = outerR * Math.sin(endRad)
            
            const ix1 = innerR * Math.cos(endRad)
            const iy1 = innerR * Math.sin(endRad)
            const ix2 = innerR * Math.cos(startRad)
            const iy2 = innerR * Math.sin(startRad)
            
            const path = `M${x1} ${y1} A${outerR} ${outerR} 0 ${largeArc} 1 ${x2} ${y2} L${ix1} ${iy1} A${innerR} ${innerR} 0 ${largeArc} 0 ${ix2} ${iy2} Z`
            
            startAngle = endAngle
            
            return (
              <path
                key={i}
                d={path}
                fill={colors[i % colors.length]}
                stroke="var(--color-bg-card)"
                strokeWidth={2}
              />
            )
          })}
        </g>
      </svg>
      {showLabels && (
        <div style={{ position: 'absolute', inset: 0, display: 'flex', flexDirection: 'column', alignItems: 'center', justifyContent: 'center', pointerEvents: 'none' }}>
          {data.map((d, i) => (
            <div key={i} style={{ 
              display: 'flex', 
              alignItems: 'center', 
              gap: 6, 
              margin: 4,
              fontSize: 12,
              color: colors[i % colors.length],
              fontWeight: 500,
            }}>
              <span style={{ width: 10, height: 10, borderRadius: '50%', background: colors[i % colors.length] }} />
              <span>{d[labelKey]}: {((d[valueKey] / total) * 100).toFixed(1)}%</span>
            </div>
          ))}
        </div>
      )}
    </div>
  )
}