// Prints the scene table and total length for the current manifest + narration.json.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { buildTimeline } from '../src/timeline.ts';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const narration = JSON.parse(fs.readFileSync(path.join(root, 'narration.json'), 'utf8'));
const manifest = JSON.parse(fs.readFileSync(path.join(root, 'src', 'generated', 'vo-manifest.json'), 'utf8'));
const tl = buildTimeline(manifest.lines, narration.scenes, narration.timing);
console.table(tl.scenes.map(s => ({ scene: s.id, from: (s.from / tl.fps).toFixed(2), seconds: (s.frames / tl.fps).toFixed(2), beats: s.beats.join(' ') })));
console.log(`total ${(tl.total / tl.fps).toFixed(2)}s (${tl.total} frames)`);
