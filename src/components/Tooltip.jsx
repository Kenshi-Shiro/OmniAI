import { useState, useRef, useEffect } from 'react'
import { createPortal } from 'react-dom'

export function Tooltip({ children, content, position = 'top', delay = 200 }) {
  const [visible, setVisible] = useState(false)
  const timeoutRef = useRef(null)
  const triggerRef = useRef(null)

  const show = () => {
    timeoutRef.current = setTimeout(() => setVisible(true), delay)
  }
  const hide = () => {
    clearTimeout(timeoutRef.current)
    setVisible(false)
  }

  const triggerElement = React.Children.only(children)
  const triggerWithEvents = React.cloneElement(triggerElement, {
    ref: triggerRef,
    onMouseEnter: show,
    onMouseLeave: hide,
    onFocus: show,
    onBlur: hide,
  })

  const positions = {
    top: { top: '-100%', left: '50%', transform: 'translateX(-50%) translateY(-8px)' },
    bottom: { top: '100%', left: '50%', transform: 'translateX(-50%) translateY(8px)' },
    left: { top: '50%', right: '100%', transform: 'translateY(-50%) translateX(-8px)' },
    right: { top: '50%', left: '100%', transform: 'translateY(-50%) translateX(8px)' },
  }

  const tooltip = visible && createPortal(
    <div
      className="tooltip-content"
      style={{
        ...positions[position],
        position: 'absolute',
        padding: '6px 10px',
        background: 'var(--color-text-primary)',
        color: 'var(--color-button-primary-text)',
        fontSize: '11px',
        fontWeight: 500,
        borderRadius: 'var(--radius-sm)',
        whiteSpace: 'nowrap',
        zIndex: 100,
        pointerEvents: 'none',
        animation: 'fadeIn var(--transition-fast)',
      }}
      role="tooltip"
    >
      {content}
    </div>,
    document.body
  )

  return (
    <div style={{ position: 'relative', display: 'inline-flex' }}>
      {triggerWithEvents}
      {tooltip}
    </div>
  )
}

import React from 'react'