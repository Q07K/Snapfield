import React from 'react';
import { C, alpha } from '../../theme.ts';
import { Flat } from './primitives.tsx';

const COLS = 14, ROWS = 4;

/** Desk keyboard; key index = row·14 + col (row 1: Q at col 1 … P at col 10; row 2: A at col 1 … L at col 9; row 3 col 6 = space). */
export const Keyboard: React.FC<{ x: number; y: number; w: number; h: number; z?: number; opacity?: number; glow?: number; pressed?: number[] }> = ({ x, y, w, h, z = 1, opacity = 1, glow = 0, pressed = [] }) => (
  <Flat x={x} y={y} w={w} h={h} z={z} style={{ opacity, borderRadius: 12, background: C.key, boxShadow: `inset 0 0 0 1.5px ${C.keyEdge}, 0 0 ${28 * glow}px ${alpha(C.blue, 0.55 * glow)}` }}>
    {Array.from({ length: COLS * ROWS }, (_, i) => {
      const r = Math.floor(i / COLS), c = i % COLS, on = pressed.includes(i);
      return (
        <div key={i} style={{ position: 'absolute', left: `${3 + c * (94 / COLS)}%`, top: `${8 + r * (84 / ROWS)}%`, width: `${94 / COLS - 1.2}%`, height: `${84 / ROWS - 5}%`, borderRadius: 4, background: on ? C.blue : C.keyTop, boxShadow: on ? `0 0 14px ${alpha(C.blue, 0.85)}` : `inset 0 -2px 0 ${C.keyEdge}` }} />
      );
    })}
  </Flat>
);

export const Mouse: React.FC<{ x: number; y: number; z?: number; opacity?: number; w?: number; h?: number }> = ({ x, y, z = 1, opacity = 1, w = 62, h = 100 }) => (
  <Flat x={x} y={y} w={w} h={h} z={z} style={{ opacity, borderRadius: w / 2, background: 'linear-gradient(180deg, #FFFFFF, #EEF1F7)', boxShadow: 'inset 0 0 0 1.5px #D2D8E4, 0 8px 16px rgba(40,52,90,0.12)' }} />
);
