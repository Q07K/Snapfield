// Pure audio-envelope helpers for the background-music bed.

export type Range = [number, number];
export type DuckOpts = { base: number; duck: number; ramp: number; total: number; fadeIn: number; fadeOut: number };

export const db = (x: number) => Math.pow(10, x / 20);

/** Sorted ranges, with neighbours closer than maxGap joined into one. */
export function mergeRanges(ranges: Range[], maxGap: number): Range[] {
  const out: Range[] = [];
  for (const [a, b] of [...ranges].sort((p, q) => p[0] - q[0])) {
    const last = out[out.length - 1];
    if (last && a - last[1] <= maxGap) last[1] = Math.max(last[1], b);
    else out.push([a, b]);
  }
  return out;
}

/** Music gain at frame f: `duck` during speech, `base` away from it, linear ramps of `ramp` frames, plus edge fades. */
export function duckGain(f: number, speech: Range[], o: DuckOpts): number {
  let dist = Infinity;
  for (const [a, b] of speech) {
    if (f >= a && f <= b) { dist = 0; break; }
    dist = Math.min(dist, f < a ? a - f : f - b);
  }
  const t = Math.min(1, dist / o.ramp);
  const edge = Math.min(1, f / o.fadeIn, (o.total - f) / o.fadeOut);
  return Math.max(0, (o.duck + (o.base - o.duck) * t) * edge);
}
