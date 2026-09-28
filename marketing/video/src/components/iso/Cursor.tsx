import React from 'react';

/** Arrow pointer whose tip sits at (x, y). */
export const CursorArrow: React.FC<{ x: number; y: number; size?: number; opacity?: number }> = ({ x, y, size = 30, opacity = 1 }) => (
  <svg width={(size * 26) / 36} height={size} viewBox="0 0 26 36" style={{ position: 'absolute', left: x - 1, top: y - 1, opacity, overflow: 'visible', zIndex: 50 }}>
    <path d="M1 1V31L9.5 23.5 15 35.5 20 33.3 14.6 21.5H25.5Z" fill="#FFFFFF" stroke="#10131F" strokeWidth={1.6} strokeLinejoin="round" />
  </svg>
);
