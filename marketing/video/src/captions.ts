// Pure caption helpers: split long lines, time the parts, build SRT.
import { syllables } from './text.ts';
import type { Cue, Timeline } from './timeline.ts';

/** Captions longer than maxLen split once, at the comma nearest the middle. */
export function splitCaption(text: string, maxLen = 28): string[] {
  if ([...text].length <= maxLen) return [text];
  const commas = [...text.matchAll(/,\s*/g)].map(m => ({ cut: (m.index ?? 0) + 1, next: (m.index ?? 0) + m[0].length }));
  if (commas.length === 0) return [text];
  const mid = text.length / 2;
  const best = commas.reduce((a, b) => (Math.abs(b.cut - mid) < Math.abs(a.cut - mid) ? b : a));
  return [text.slice(0, best.cut).trim(), text.slice(best.next).trim()];
}

/**
 * Clip-relative cue times. Two parts split at the silence nearest the point where
 * the syllable ratio says the first part ends (when within 25% of the clip);
 * otherwise at that point.
 */
export function cueTimes(parts: string[], duration: number, pauses: { start: number; end: number }[]): Cue[] {
  if (parts.length === 1) return [{ text: parts[0], start: 0, end: duration }];
  const [a, b] = parts;
  const guess = (duration * syllables(a)) / (syllables(a) + syllables(b));
  const mids = pauses.filter(p => p.start > 0.15 && p.end < duration - 0.15).map(p => (p.start + p.end) / 2);
  const near = mids.reduce<number | null>((best, m) => (best === null || Math.abs(m - guess) < Math.abs(best - guess) ? m : best), null);
  const cut = near !== null && Math.abs(near - guess) < duration * 0.25 ? near : guess;
  return [{ text: a, start: 0, end: cut }, { text: b, start: cut, end: duration }];
}

/** All cues on the video clock (seconds). */
export function absoluteCues(tl: Timeline): Cue[] {
  return tl.lines.flatMap(l => l.cues.map(c => ({ text: c.text, start: l.from / tl.fps + c.start, end: l.from / tl.fps + c.end })));
}

/** The cue on screen at t: held `hold` s past its end, but never over the next cue. */
export function activeCue(cues: Cue[], t: number, hold = 0.3): Cue | null {
  for (let i = 0; i < cues.length; i++) {
    const c = cues[i], next = cues[i + 1];
    const end = Math.min(c.end + hold, next ? next.start : Infinity);
    if (t >= c.start && t < end) return c;
  }
  return null;
}

const stamp = (sec: number) => {
  const ms = Math.round(sec * 1000);
  const pad = (n: number, w = 2) => String(n).padStart(w, '0');
  return `${pad(Math.floor(ms / 3600000))}:${pad(Math.floor(ms / 60000) % 60)}:${pad(Math.floor(ms / 1000) % 60)},${pad(ms % 1000, 3)}`;
};

export function toSrt(cues: Cue[]): string {
  return cues.map((c, i) => `${i + 1}\n${stamp(c.start)} --> ${stamp(c.end)}\n${c.text}\n`).join('\n');
}
