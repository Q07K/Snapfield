import { Easing } from 'remotion';

export const easeOut = Easing.out(Easing.cubic);
export const easeInOut = Easing.inOut(Easing.cubic);
export const easeBack = Easing.out(Easing.back(1.7));
export const linear = (t: number) => t;

export const clamp01 = (x: number) => (x < 0 ? 0 : x > 1 ? 1 : x);
export const lerp = (a: number, b: number, t: number) => a + (b - a) * t;

/** Eased 0→1 progress of frame f across [a, b]. */
export function prog(f: number, a: number, b: number, ease: (t: number) => number = easeOut): number {
  return ease(clamp01((f - a) / Math.max(1, b - a)));
}

/** A frame inside narration line i of a scene: its start plus a fraction of its length. */
export function at(beats: number[], lineFrames: number[], i: number, frac = 0): number {
  return beats[i] + Math.round(lineFrames[i] * frac);
}
