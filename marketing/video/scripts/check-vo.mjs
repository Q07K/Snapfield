// Cuts one narration line out of the final MP4 and transcribes it — proves the voice sits clearly over the music.
// Usage: node scripts/check-vo.mjs [lineId]   (default 3b)
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { run } from './audio.mjs';
import { generate, textOf } from './gemini.mjs';
import { buildTimeline } from '../src/timeline.ts';
import { similarity } from '../src/text.ts';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const id = process.argv[2] ?? '3b';
const narration = JSON.parse(fs.readFileSync(path.join(root, 'narration.json'), 'utf8'));
const manifest = JSON.parse(fs.readFileSync(path.join(root, 'src', 'generated', 'vo-manifest.json'), 'utf8'));
const tl = buildTimeline(manifest.lines, narration.scenes, narration.timing);
const line = tl.lines.find(l => l.id === id);
const script = narration.lines.find(l => l.id === id);
if (!line || !script) throw new Error(`unknown line ${id}`);
const clip = path.join(root, 'out', `check-${id}.wav`);
run('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', '-ss', String(line.from / tl.fps), '-t', String(line.frames / tl.fps + 0.2), '-i', path.join(root, 'out', 'snapfield-promo.mp4'), '-vn', '-ac', '1', '-ar', '24000', clip]);
const json = await generate('gemini-3.5-flash', {
  contents: [{ role: 'user', parts: [
    { text: 'Transcribe the Korean speech in this clip verbatim in Hangul, ignoring the background music. Write numbers and English words the way they are pronounced, in Hangul. Output only the transcript.' },
    { inlineData: { mimeType: 'audio/wav', data: fs.readFileSync(clip).toString('base64') } },
  ] }],
  generationConfig: { temperature: 0 },
});
const heard = textOf(json).trim();
const sim = similarity(heard, script.tts);
console.log(`${id}: sim=${sim.toFixed(3)} :: ${heard}`);
if (sim < 0.9) process.exitCode = 1;
