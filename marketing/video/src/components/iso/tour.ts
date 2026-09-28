import { CROSS_Z, DEVICES, screenPx, yAt, type DeviceId } from './devices.tsx';
import { clamp01, lerp } from '../../anim.ts';

export type Leg = { dev: DeviceId; u0: number; u1: number; v0: number; v1: number; a: number; b: number };

/** Legs that walk the cursor at CROSS_Z across devs in order, from frame a to b at constant speed. */
export function crossLegs(devs: DeviceId[], a: number, b: number, startU = 60, endFrac = 0.55): Leg[] {
  const widths = devs.map(d => screenPx(DEVICES[d])[0]);
  const spans = widths.map((w, i) => (i === devs.length - 1 ? w * endFrac : w) - (i === 0 ? startU : 0));
  const total = spans.reduce((s, x) => s + x, 0);
  let t = a;
  return devs.map((d, i) => {
    const u0 = i === 0 ? startU : 0;
    const v = yAt(DEVICES[d], CROSS_Z);
    const len = (spans[i] / total) * (b - a);
    const leg = { dev: d, u0, u1: u0 + spans[i], v0: v, v1: v, a: Math.round(t), b: Math.round(t + len) };
    t += len;
    return leg;
  });
}

/** Cursor position at frame f (screen-local px on `dev`), or null before the first leg. */
export function tourAt(legs: Leg[], f: number): { dev: DeviceId; u: number; v: number } | null {
  if (legs.length === 0 || f < legs[0].a) return null;
  const leg = legs.find(l => f < l.b) ?? legs[legs.length - 1];
  const t = clamp01((f - leg.a) / Math.max(1, leg.b - leg.a));
  return { dev: leg.dev, u: lerp(leg.u0, leg.u1, t), v: lerp(leg.v0, leg.v1, t) };
}

/** Triangle pulse (0..1) centred on frame t — the streak flash at each hop. */
export const pulse = (f: number, t: number, half = 9) => Math.max(0, 1 - Math.abs(f - t) / half);
