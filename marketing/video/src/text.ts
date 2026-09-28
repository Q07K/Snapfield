// Pure text helpers for checking TTS output against the script.

const ALIASES: [RegExp, string][] = [
  [/snapfield/g, '스냅필드'],
  [/github/g, '깃허브'],
  [/pc/g, '피씨'],
];

/** Lower-cases, maps brand spellings to their Hangul reading, and drops spaces and punctuation. */
export function normalizeKo(s: string): string {
  let t = s.normalize('NFC').toLowerCase();
  for (const [re, to] of ALIASES) t = t.replace(re, to);
  return t.replace(/[\s.,!?·…'"“”‘’()[\]\-–—:;~]/g, '');
}

/** Edit distance over code points. */
export function levenshtein(a: string, b: string): number {
  const x = [...a], y = [...b];
  const row = Array.from({ length: y.length + 1 }, (_, j) => j);
  for (let i = 1; i <= x.length; i++) {
    let diag = row[0];
    row[0] = i;
    for (let j = 1; j <= y.length; j++) {
      const up = row[j];
      row[j] = Math.min(row[j] + 1, row[j - 1] + 1, diag + (x[i - 1] === y[j - 1] ? 0 : 1));
      diag = up;
    }
  }
  return row[y.length];
}

/** 1 − distance / longer length, on normalized text (1 = same words). */
export function similarity(a: string, b: string): number {
  const x = normalizeKo(a), y = normalizeKo(b);
  const n = Math.max([...x].length, [...y].length);
  return n === 0 ? 1 : 1 - levenshtein(x, y) / n;
}

/** Hangul syllables plus Latin letters and digits — a rough spoken-length measure. */
export function syllables(s: string): number {
  return [...s].filter(ch => /[\uAC00-\uD7A3A-Za-z0-9]/.test(ch)).length;
}
