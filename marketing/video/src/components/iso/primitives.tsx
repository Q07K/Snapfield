import React from 'react';
import { C, alpha } from '../../theme.ts';

type Box = { x: number; y: number; w: number; h: number };

/** An item lying on the desk; z lifts it, tf appends extra transforms. */
export const Flat: React.FC<Box & { z?: number; tf?: string; style?: React.CSSProperties; children?: React.ReactNode }> = ({ x, y, w, h, z = 0, tf = '', style, children }) => (
  <div style={{ position: 'absolute', left: x, top: y, width: w, height: h, transformStyle: 'preserve-3d', transform: `translateZ(${z}px) ${tf}`, ...style }}>{children}</div>
);

/** A panel standing on desk line y (its bottom edge). rise 0 = lying flat, 1 = upright; elev lifts it off the desk. */
export const Panel: React.FC<Box & { elev?: number; rise?: number; style?: React.CSSProperties; children?: React.ReactNode }> = ({ x, y, w, h, elev = 0, rise = 1, style, children }) => (
  <div style={{ position: 'absolute', left: x, top: y - h, width: w, height: h, transformOrigin: '50% 100%', transformStyle: 'preserve-3d', transform: `translateZ(${elev}px) rotateX(${-90 * rise}deg)`, ...style }}>{children}</div>
);

/** A layer standing in the device plane, dy in front (+) or behind (−), spanning x0..x1 and heights z0..z1. Child px: u = x − x0, v = z1 − z. */
export const PlaneLayer: React.FC<{ x0: number; x1: number; z0: number; z1: number; dy?: number; opacity?: number; children: React.ReactNode }> = ({ x0, x1, z0, z1, dy = 3, opacity = 1, children }) => (
  <Panel x={x0} y={dy} w={x1 - x0} h={z1 - z0} elev={z0} style={{ opacity }}>{children}</Panel>
);

/** Green glow bridging the gap between two screens at height z. */
export const Streak: React.FC<{ x0: number; x1: number; z: number; o: number }> = ({ x0, x1, z, o }) => (o <= 0 ? null : (
  <Panel x={x0 - 8} y={3} w={x1 - x0 + 16} h={6} elev={z - 3} style={{ opacity: o, borderRadius: 3, background: `linear-gradient(90deg, ${alpha(C.green, 0)}, ${C.green}, ${alpha(C.green, 0)})`, boxShadow: `0 0 18px ${C.green}` }} />
));
