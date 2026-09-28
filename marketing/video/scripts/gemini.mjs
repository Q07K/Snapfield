import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const repoRoot = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..', '..', '..');

/** Paid Gemini key: GEMINI_API_KEY env, else secrets.json → gemini_paid_api_keys[0]. Never log it. */
export function apiKey() {
  if (process.env.GEMINI_API_KEY) return process.env.GEMINI_API_KEY;
  const file = path.join(repoRoot, 'secrets.json');
  const key = JSON.parse(fs.readFileSync(file, 'utf8')).gemini_paid_api_keys?.[0];
  if (!key) throw new Error(`gemini_paid_api_keys[0] missing in ${file}`);
  return key;
}

/** POST models/{model}:generateContent, retrying 429/5xx with exponential backoff. */
export async function generate(model, body, retries = 4) {
  const url = `https://generativelanguage.googleapis.com/v1beta/models/${model}:generateContent`;
  for (let attempt = 0; ; attempt++) {
    const res = await fetch(url, { method: 'POST', headers: { 'x-goog-api-key': apiKey(), 'content-type': 'application/json' }, body: JSON.stringify(body) });
    if (res.ok) return res.json();
    const text = await res.text();
    if (attempt >= retries || ![429, 500, 502, 503, 504].includes(res.status)) throw new Error(`${model} HTTP ${res.status}: ${text.slice(0, 300)}`);
    await new Promise(r => setTimeout(r, 1500 * 2 ** attempt));
  }
}

export const audioPart = json => json.candidates?.[0]?.content?.parts?.find(p => p.inlineData)?.inlineData ?? null;
export const textOf = json => (json.candidates?.[0]?.content?.parts ?? []).map(p => p.text ?? '').join('');
