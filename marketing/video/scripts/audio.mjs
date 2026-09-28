import fs from 'node:fs';
import { spawnSync } from 'node:child_process';

/** Runs a command, throwing with the tail of stderr on failure. */
export function run(cmd, args, opts = {}) {
  const r = spawnSync(cmd, args, { encoding: 'utf8', maxBuffer: 256 * 1024 * 1024, ...opts });
  if (r.error) throw r.error;
  if (r.status !== 0) throw new Error(`${cmd} exited ${r.status}: ${(r.stderr ?? '').slice(-2000)}`);
  return r;
}

export const duration = file => parseFloat(run('ffprobe', ['-v', 'error', '-show_entries', 'format=duration', '-of', 'csv=p=0', file]).stdout);

/** Silent stretches (seconds) below noiseDb lasting at least minSec. */
export function pauses(file, noiseDb = -38, minSec = 0.12) {
  const err = run('ffmpeg', ['-hide_banner', '-nostats', '-i', file, '-af', `silencedetect=noise=${noiseDb}dB:d=${minSec}`, '-f', 'null', '-']).stderr;
  const out = [];
  let start = null;
  for (const line of err.split('\n')) {
    const s = /silence_start: (-?[\d.]+)/.exec(line);
    const e = /silence_end: ([\d.]+)/.exec(line);
    if (s) start = Math.max(0, +s[1]);
    if (e && start !== null) { out.push({ start, end: +e[1] }); start = null; }
  }
  return out;
}

/** Integrated loudness (LUFS) and true peak (dBTP) from ffmpeg's ebur128 summary. */
export function loudness(file) {
  const err = run('ffmpeg', ['-hide_banner', '-nostats', '-i', file, '-af', 'ebur128=peak=true', '-f', 'null', '-']).stderr;
  const summary = err.slice(err.lastIndexOf('Summary:'));
  return { I: +(/I:\s+(-?[\d.]+) LUFS/.exec(summary)?.[1] ?? NaN), TP: +(/Peak:\s+(-?[\d.]+) dBFS/.exec(summary)?.[1] ?? NaN) };
}

/** Wraps raw 16-bit mono PCM in a WAV header. */
export function wrapPcm(pcm, rate) {
  const h = Buffer.alloc(44);
  h.write('RIFF', 0); h.writeUInt32LE(36 + pcm.length, 4); h.write('WAVE', 8); h.write('fmt ', 12);
  h.writeUInt32LE(16, 16); h.writeUInt16LE(1, 20); h.writeUInt16LE(1, 22); h.writeUInt32LE(rate, 24);
  h.writeUInt32LE(rate * 2, 28); h.writeUInt16LE(2, 32); h.writeUInt16LE(16, 34); h.write('data', 36); h.writeUInt32LE(pcm.length, 40);
  return Buffer.concat([h, pcm]);
}

/** Writes float samples (−1..1) as a 16-bit mono WAV, peak-normalized to `peak`. */
export function writeWav(file, samples, rate, peak = 0.7) {
  let max = 0;
  for (const s of samples) max = Math.max(max, Math.abs(s));
  const g = max > 0 ? peak / max : 1;
  const pcm = Buffer.alloc(samples.length * 2);
  samples.forEach((s, i) => pcm.writeInt16LE(Math.max(-32768, Math.min(32767, Math.round(s * g * 32767))), i * 2));
  fs.writeFileSync(file, wrapPcm(pcm, rate));
}
