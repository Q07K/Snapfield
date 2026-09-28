import React from 'react';
import { C, FONT, alpha } from '../../theme.ts';

/** Six code boxes; the active one glows blue and typed digits are green, as in the app's PIN entry. */
export const PinBoxes: React.FC<{ digits: string; active: number; scale?: number }> = ({ digits, active, scale = 1.5 }) => (
  <div style={{ display: 'flex', gap: 12 * scale }}>
    {Array.from({ length: 6 }, (_, i) => (
      <div key={i} style={{ width: 42 * scale, height: 50 * scale, borderRadius: 8 * scale, display: 'flex', alignItems: 'center', justifyContent: 'center', background: C.app.raised, border: `${1.5 * scale}px solid ${i === active ? C.blue : C.app.line}`, boxShadow: i === active ? `0 0 ${14 * scale}px ${alpha(C.blue, 0.6)}` : undefined, font: `600 ${26 * scale}px ${FONT.mono}`, color: C.green }}>{digits[i] ?? ''}</div>
    ))}
  </div>
);
