// Narration: one Gemini TTS clip per line → trim/level → transcription check → manifest.
// Usage: node scripts/tts.mjs [lineId ...]   (ids force regeneration; others reuse cached takes)
import fs from 'node:fs';
import path from 'node:path';
import crypto from 'node:crypto';
import { fileURLToPath } from 'node:url';
import { generate, audioPart, textOf } from './gemini.mjs';
import { run, duration, pauses, wrapPcm } from './audio.mjs';
import { similarity, syllables } from '../src/text.ts';
import { splitCaption, cueTimes } from '../src/captions.ts';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const cfg = JSON.parse(fs.readFileSync(path.join(root, 'narration.json'), 'utf8'));
const voDir = path.join(root, 'public', 'audio', 'vo');
const manifestPath = path.join(root, 'src', 'generated', 'vo-manifest.json');
fs.mkdirSync(voDir, { recursive: true });
fs.mkdirSync(path.dirname(manifestPath), { recursive: true });

const force = new Set(process.argv.slice(2));
const old = fs.existsSync(manifestPath) ? JSON.parse(fs.readFileSync(manifestPath, 'utf8')).lines : [];
const byId = new Map(old.map(l => [l.id, l]));
const save = () => fs.writeFileSync(manifestPath, JSON.stringify({ lines: cfg.lines.map(l => byId.get(l.id)).filter(Boolean) }, null, 2) + '\n');

const keyOf = line => crypto.createHash('sha1').update([cfg.model, cfg.voice, cfg.notes, line.delivery ?? '', line.tts].join('|')).digest('hex');
// The TTS model reads plain instructions aloud; this layout keeps them as direction only.
const prompt = line => `### DIRECTOR'S NOTES\n${cfg.notes}${line.delivery ? ` ${line.delivery}` : ''}\n\n### TRANSCRIPT\n${line.tts}`;

async function synth(line) {
  const json = await generate(cfg.model, {
    contents: [{ role: 'user', parts: [{ text: prompt(line) }] }],
    generationConfig: { responseModalities: ['AUDIO'], speechConfig: { voiceConfig: { prebuiltVoiceConfig: { voiceName: cfg.voice } } } },
  });
  const a = audioPart(json);
  if (!a) throw new Error(`${line.id}: no audio in response (${textOf(json).slice(0, 120)})`);
  const buf = Buffer.from(a.data, 'base64');
  return /wav/.test(a.mimeType) ? buf : wrapPcm(buf, +(/rate=(\d+)/.exec(a.mimeType)?.[1] ?? 24000));
}

// The dedicated ASR model hears without a script hint (a general model misheard 잡아야 as 줘야);
// it answers in an audioTranscription part. Fall back to the general model if it returns nothing.
async function transcribe(file) {
  const data = fs.readFileSync(file).toString('base64');
  const asr = await generate('gemini-3.5-transcribe', { contents: [{ role: 'user', parts: [{ inlineData: { mimeType: 'audio/wav', data } }] }] });
  const heard = (asr.candidates?.[0]?.content?.parts ?? []).map(p => p.audioTranscription?.text ?? p.text ?? '').join('').trim();
  if (heard) return heard;
  const json = await generate('gemini-3.5-flash', {
    contents: [{ role: 'user', parts: [
      { text: 'Transcribe this Korean speech verbatim in Hangul. Write numbers and English words the way they are pronounced, in Hangul. Output only the transcript.' },
      { inlineData: { mimeType: 'audio/wav', data } },
    ] }],
    generationConfig: { temperature: 0 },
  });
  return textOf(json).trim();
}

// Trim silence at both ends (keep 30 ms head, 60 ms tail), level to −18 LUFS, 24 kHz mono.
function finish(raw, out) {
  run('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', '-i', raw, '-af',
    'silenceremove=start_periods=1:start_threshold=-45dB:start_silence=0.03,areverse,silenceremove=start_periods=1:start_threshold=-45dB:start_silence=0.06,areverse,loudnorm=I=-18:TP=-2:LRA=11',
    '-ar', '24000', '-ac', '1', '-c:a', 'pcm_s16le', out]);
}

const cuesFor = (line, file, dur) => cueTimes(splitCaption(line.caption ?? line.tts), dur, pauses(file));

// A take passes at similarity ≥ ACCEPT. Below that a second, independent listener decides: a dropped word shows
// in both transcripts (3b lost "모든" at 0.931), a one-model mishearing does not (6b: 놓는 heard as 넣는).
const ACCEPT = 0.95;
async function secondOpinion(file) {
  const json = await generate('gemini-3.1-pro-preview', {
    contents: [{ role: 'user', parts: [
      { text: 'Transcribe this Korean speech verbatim in Hangul, exactly as spoken — do not correct or complete anything. Write numbers and English words the way they are pronounced, in Hangul. Output only the transcript.' },
      { inlineData: { mimeType: 'audio/wav', data: fs.readFileSync(file).toString('base64') } },
    ] }],
    generationConfig: { temperature: 0 },
  });
  return textOf(json).trim();
}
async function judge(line, file, heard, sim) {
  if (sim >= ACCEPT) return { sim, sim2: undefined, heard2: undefined };
  const heard2 = await secondOpinion(file);
  const sim2 = similarity(heard2, line.tts);
  return { sim: Math.max(sim, sim2), sim2, heard2 };
}

async function produce(line) {
  const out = path.join(voDir, `${line.id}.wav`);
  const key = keyOf(line);
  const prev = byId.get(line.id);
  if (prev && prev.key === key && fs.existsSync(out) && !force.has(line.id)) {
    const j = prev.sim2 !== undefined || prev.sim >= ACCEPT ? { sim: Math.max(prev.sim, prev.sim2 ?? 0) } : await judge(line, out, prev.heard, prev.sim);
    if (j.sim >= ACCEPT) {
      byId.set(line.id, { ...prev, ...(j.sim2 !== undefined ? { sim2: +j.sim2.toFixed(3), heard2: j.heard2 } : {}), cues: cuesFor(line, out, prev.duration) });
      return `${line.id} cached ${prev.duration.toFixed(2)}s`;
    }
    console.log(`${line.id} cached take fails the ${ACCEPT} bar (${j.sim.toFixed(3)}) — regenerating`);
  }
  for (let attempt = 1; attempt <= 3; attempt++) {
    const raw = path.join(voDir, `${line.id}.raw.wav`);
    fs.writeFileSync(raw, await synth(line));
    finish(raw, out);
    fs.rmSync(raw);
    const dur = duration(out), syl = syllables(line.tts);
    const heard = await transcribe(out);
    const sane = dur > syl / 9 && dur < syl / 3 + 1.0;
    const j = sane ? await judge(line, out, heard, similarity(heard, line.tts)) : { sim: similarity(heard, line.tts) };
    console.log(`${line.id} try ${attempt}: ${dur.toFixed(2)}s sim=${j.sim.toFixed(3)}${sane ? '' : ' (duration out of range)'} :: ${heard}${j.heard2 ? ` // 2nd: ${j.heard2}` : ''}`);
    if (j.sim >= ACCEPT && sane) {
      byId.set(line.id, { id: line.id, scene: line.scene, file: `audio/vo/${line.id}.wav`, duration: dur, cues: cuesFor(line, out, dur), key, sim: +similarity(heard, line.tts).toFixed(3), heard, ...(j.sim2 !== undefined ? { sim2: +j.sim2.toFixed(3), heard2: j.heard2 } : {}) });
      save();
      return `${line.id} new ${dur.toFixed(2)}s sim=${j.sim.toFixed(3)}`;
    }
  }
  throw new Error(`${line.id}: failed verification 3 times`);
}

const results = [];
for (let i = 0; i < cfg.lines.length; i += 3) results.push(...(await Promise.all(cfg.lines.slice(i, i + 3).map(produce))));
for (const id of [...byId.keys()]) if (!cfg.lines.some(l => l.id === id)) byId.delete(id);
save();
console.log(results.join('\n'));
console.log(`speech total ${[...byId.values()].reduce((s, l) => s + l.duration, 0).toFixed(1)}s over ${byId.size} lines`);
