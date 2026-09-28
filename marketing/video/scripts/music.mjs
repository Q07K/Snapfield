// Lyria background-music candidates. Usage: node scripts/music.mjs [m1 m2 m3]
// Prompts avoid naming vocals at all (naming them primes the model to add chops).
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { generate, audioPart, textOf } from './gemini.mjs';
import { duration } from './audio.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const dir = path.join(root, 'public', 'audio', 'music');
fs.mkdirSync(dir, { recursive: true });
const base = 'Purely instrumental music. A light background bed for a friendly tech product explainer voice-over. 100 BPM, 4/4, steady and even energy from start to finish, sparse midrange, no lead melody that competes with speech, no drops, no risers. About 2 minutes: a 4-second intro, one consistent groove, and a soft final chord that rings out.';
const candidates = {
  m1: 'Acoustic indie pop: fingerpicked acoustic guitar, light ukulele strums, glockenspiel accents, soft hand claps, brushed kick, round upright bass. Bright, optimistic, homey.',
  m2: 'Gentle minimal electronica: soft marimba arpeggios, warm analog pad chords, muted kick, light shaker, deep round bass. Clean, modern, calm but positive.',
  m3: 'Upbeat piano pop: bouncy felt piano chords, pizzicato strings, light snaps and a soft kick, warm bass. Friendly, curious, playful but polished.',
};
const ids = process.argv.slice(2).length ? process.argv.slice(2) : Object.keys(candidates);
// Lyria occasionally answers STOP with no parts at all; retry those, and keep going if one candidate fails.
async function make(id) {
  for (let attempt = 1; attempt <= 3; attempt++) {
    const json = await generate('lyria-3.5', { contents: [{ role: 'user', parts: [{ text: `${base} Instrumentation and feel: ${candidates[id]}` }] }] });
    const a = audioPart(json);
    if (!a) { console.log(`${id} try ${attempt}: no audio (${json.candidates?.[0]?.finishReason ?? 'no candidate'} ${textOf(json).slice(0, 80)})`); continue; }
    const file = path.join(dir, `${id}.mp3`);
    fs.writeFileSync(file, Buffer.from(a.data, 'base64'));
    return `${id} ${a.mimeType} ${duration(file).toFixed(1)}s`;
  }
  throw new Error(`${id}: no audio after 3 tries`);
}
const results = await Promise.allSettled(ids.map(make));
results.forEach(r => console.log(r.status === 'fulfilled' ? r.value : `FAILED ${r.reason.message}`));
if (results.some(r => r.status === 'rejected')) process.exitCode = 1;
