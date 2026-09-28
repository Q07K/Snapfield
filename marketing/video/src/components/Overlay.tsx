import React from 'react';
import { C, FONT } from '../theme.ts';

/** Keycap chip, e.g. Ctrl + C. */
export const Keys: React.FC<{ keys: string[]; label?: string; x: number; y: number; p: number }> = ({ keys, label, x, y, p }) => {
  if (p <= 0) return null;
  const o = Math.min(1, p);
  return (
    <div style={{ position: 'absolute', left: x, top: y, display: 'flex', alignItems: 'center', gap: 10, opacity: o, transform: `translateY(${(1 - o) * 14}px) scale(${0.9 + 0.1 * p})` }}>
      {keys.map((k, i) => (
        <React.Fragment key={k}>
          {i > 0 && <span style={{ font: `600 22px ${FONT.body}`, color: C.inkFaint }}>+</span>}
          <span style={{ font: `600 24px ${FONT.body}`, color: C.ink, background: '#FFFFFF', border: `1.5px solid ${C.deskEdge}`, borderBottomWidth: 4, borderRadius: 10, padding: '6px 14px' }}>{k}</span>
        </React.Fragment>
      ))}
      {label && <span style={{ font: `500 24px ${FONT.body}`, color: C.inkDim, marginLeft: 6 }}>{label}</span>}
    </div>
  );
};

/** Carries content along an arc from `from` to `to` (screen px) as p goes 0 → 1. */
export const Flyer: React.FC<{ from: [number, number]; to: [number, number]; p: number; arc?: number; children: React.ReactNode }> = ({ from, to, p, arc = 180, children }) => {
  if (p <= 0 || p >= 1) return null;
  const mx = (from[0] + to[0]) / 2, my = Math.min(from[1], to[1]) - arc;
  const x = (1 - p) ** 2 * from[0] + 2 * (1 - p) * p * mx + p * p * to[0];
  const y = (1 - p) ** 2 * from[1] + 2 * (1 - p) * p * my + p * p * to[1];
  return (
    <div style={{ position: 'absolute', left: x, top: y, transform: `translate(-50%, -50%) scale(${0.75 + 0.35 * Math.sin(Math.PI * p)})`, filter: 'drop-shadow(0 14px 22px rgba(40,52,90,0.28))' }}>{children}</div>
  );
};
