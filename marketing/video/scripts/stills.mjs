// Renders stills of a composition (default: 12 evenly spaced frames) plus a 3-column contact sheet.
// Usage: node scripts/stills.mjs <compositionId> [frame ...]
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { bundle } from '@remotion/bundler';
import { renderStill, selectComposition } from '@remotion/renderer';
import { run } from './audio.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const [id = 'Promo', ...frameArgs] = process.argv.slice(2);
const serveUrl = await bundle({ entryPoint: path.join(root, 'src', 'index.ts') });
const composition = await selectComposition({ serveUrl, id });
const frames = frameArgs.length ? frameArgs.map(Number) : Array.from({ length: 12 }, (_, i) => Math.round(((i + 0.5) * composition.durationInFrames) / 12));
const dir = path.join(root, 'out', 'stills');
fs.mkdirSync(dir, { recursive: true });
const files = [];
for (const frame of frames) {
  const output = path.join(dir, `${id}-${String(frame).padStart(4, '0')}.png`);
  await renderStill({ composition, serveUrl, output, frame, imageFormat: 'png' });
  files.push(output);
}
if (files.length > 1) {
  const cols = Math.min(3, files.length), w = 640, h = 360;
  const scaled = files.map((_, i) => `[${i}:v]scale=${w}:${h}[s${i}]`).join(';');
  const layout = files.map((_, i) => `${(i % cols) * w}_${Math.floor(i / cols) * h}`).join('|');
  const sheet = path.join(dir, `${id}-sheet.png`);
  run('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', ...files.flatMap(f => ['-i', f]), '-filter_complex', `${scaled};${files.map((_, i) => `[s${i}]`).join('')}xstack=inputs=${files.length}:layout=${layout}:fill=white[out]`, '-map', '[out]', sheet]);
  console.log('sheet', path.relative(root, sheet));
}
console.log(files.map(f => path.relative(root, f)).join('\n'));
