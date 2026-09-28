// Small synthesized UI sounds (deterministic), written as 48 kHz mono WAVs.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { writeWav } from './audio.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const dir = path.join(root, 'public', 'audio', 'sfx');
fs.mkdirSync(dir, { recursive: true });
const R = 48000;
const buf = sec => new Float32Array(Math.round(sec * R));
let seed = 7;
const noise = () => { seed = (seed * 1664525 + 1013904223) >>> 0; return seed / 2 ** 31 - 1; };

// Soft blip with a falling pitch — devices rising.
function pop() { const b = buf(0.14); let ph = 0; for (let i = 0; i < b.length; i++) { const t = i / R; ph += (2 * Math.PI * (300 + 500 * Math.exp(-t * 40))) / R; b[i] = Math.sin(ph) * Math.exp(-t * 28); } return b; }
// Short tick — UI clicks.
function click() { const b = buf(0.04); let lp = 0; for (let i = 0; i < b.length; i++) { const t = i / R; lp += 0.35 * (noise() - lp); b[i] = (lp * 0.6 + Math.sin(2 * Math.PI * 2200 * t) * 0.4) * Math.exp(-t * 160); } return b; }
// Keyboard key — high-passed noise over a low thump.
function key() { const b = buf(0.05); let lp = 0, hp = 0, prev = 0; for (let i = 0; i < b.length; i++) { const t = i / R, n = noise(); hp = 0.9 * (hp + n - prev); prev = n; lp += 0.3 * (hp - lp); b[i] = lp * Math.exp(-t * 120) + Math.sin(2 * Math.PI * 180 * t) * Math.exp(-t * 90) * 0.3; } return b; }
// Airy sweep — camera moves.
function whoosh() { const b = buf(0.6); let lp = 0; for (let i = 0; i < b.length; i++) { const p = i / b.length; lp += (0.02 + 0.25 * Math.sin(Math.PI * p)) * (noise() - lp); b[i] = lp * Math.sin(Math.PI * p) ** 2; } return b; }
// Bell — saved / connected.
function ding() { const b = buf(0.9); for (let i = 0; i < b.length; i++) { const t = i / R, env = Math.min(1, t / 0.005) * Math.exp(-t * 5); b[i] = (Math.sin(2 * Math.PI * 1046.5 * t) * 0.5 + Math.sin(2 * Math.PI * 1568 * t) * 0.3 + Math.sin(2 * Math.PI * 2093 * t) * 0.12) * env; } return b; }
// Two falling beeps — the pixel-jump error.
function err() { const b = buf(0.32); for (let i = 0; i < b.length; i++) { const t = i / R, second = t >= 0.15, lt = second ? t - 0.15 : t, s = Math.sin(2 * Math.PI * (second ? 392 : 523) * t); b[i] = (s * 0.7 + Math.sign(s) * 0.15) * Math.min(1, lt / 0.004) * Math.exp(-lt * 14); } return b; }

for (const [name, fn] of Object.entries({ pop, click, key, whoosh, ding, err })) {
  const samples = fn();
  writeWav(path.join(dir, `${name}.wav`), samples, R);
  console.log(`${name}.wav ${(samples.length / R).toFixed(2)}s`);
}
