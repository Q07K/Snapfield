// Asks two models to screen each candidate for voices, tempo and voice-over clash.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { generate, textOf } from './gemini.mjs';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const dir = path.join(root, 'public', 'audio', 'music');
const files = process.argv.slice(2).length ? process.argv.slice(2) : fs.readdirSync(dir).filter(f => f.endsWith('.mp3'));
const q = 'You are a music supervisor screening a background bed for a spoken voice-over. Reply with exactly four lines:\nVOCALS: none, or present with mm:ss ranges (count vocal chops, hums, choirs, spoken words or any voice-like samples)\nBPM: estimate\nCLASH: low, medium or high (how much it competes with a narrator)\nENDING: how and when it ends';
for (const file of files) {
  const data = fs.readFileSync(path.join(dir, file)).toString('base64');
  for (const model of ['gemini-3.5-flash', 'gemini-3.1-pro-preview']) {
    const json = await generate(model, { contents: [{ role: 'user', parts: [{ text: q }, { inlineData: { mimeType: 'audio/mpeg', data } }] }], generationConfig: { temperature: 0 } });
    console.log(`== ${file} · ${model}\n${textOf(json).trim()}\n`);
  }
}
