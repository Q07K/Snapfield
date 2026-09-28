// Renders Promo → out/raw.mp4, normalizes loudness (two-pass loudnorm, video copied) → out/snapfield-promo.mp4, writes the SRT.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';
import { bundle } from '@remotion/bundler';
import { renderMedia, selectComposition } from '@remotion/renderer';
import { run, duration, loudness } from './audio.mjs';
import { buildTimeline } from '../src/timeline.ts';
import { absoluteCues, toSrt } from '../src/captions.ts';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const narration = JSON.parse(fs.readFileSync(path.join(root, 'narration.json'), 'utf8'));
const manifest = JSON.parse(fs.readFileSync(path.join(root, 'src', 'generated', 'vo-manifest.json'), 'utf8'));
const tl = buildTimeline(manifest.lines, narration.scenes, narration.timing);
const seconds = tl.total / tl.fps;
const bgm = duration(path.join(root, 'public', 'audio', 'bgm.mp3'));
if (bgm < seconds) throw new Error(`bgm.mp3 is ${bgm.toFixed(1)}s but the video needs ${seconds.toFixed(1)}s`);

const out = path.join(root, 'out');
fs.mkdirSync(out, { recursive: true });
fs.writeFileSync(path.join(out, 'snapfield-promo.srt'), toSrt(absoluteCues(tl)));

const serveUrl = await bundle({ entryPoint: path.join(root, 'src', 'index.ts') });
const composition = await selectComposition({ serveUrl, id: 'Promo' });
const raw = path.join(out, 'raw.mp4');
let last = -1;
await renderMedia({
  composition, serveUrl, codec: 'h264', crf: 18, jpegQuality: 92, audioBitrate: '192k', outputLocation: raw,
  onProgress: ({ progress }) => { const p = Math.floor(progress * 20) * 5; if (p !== last) { last = p; console.log(`render ${p}%`); } },
});

const pass1 = run('ffmpeg', ['-hide_banner', '-nostats', '-i', raw, '-af', 'loudnorm=I=-14:TP=-1:LRA=11:print_format=json', '-f', 'null', '-']).stderr;
const m = JSON.parse(pass1.slice(pass1.lastIndexOf('{'), pass1.lastIndexOf('}') + 1));
const final = path.join(out, 'snapfield-promo.mp4');
run('ffmpeg', ['-hide_banner', '-loglevel', 'error', '-y', '-i', raw, '-c:v', 'copy', '-af',
  `loudnorm=I=-14:TP=-1:LRA=11:measured_I=${m.input_i}:measured_TP=${m.input_tp}:measured_LRA=${m.input_lra}:measured_thresh=${m.input_thresh}:offset=${m.target_offset}:linear=true`,
  '-ar', '48000', '-c:a', 'aac', '-b:a', '192k', '-movflags', '+faststart', final]);
const probe = run('ffprobe', ['-v', 'error', '-show_entries', 'stream=codec_type,codec_name,width,height,r_frame_rate:format=duration,size', '-of', 'compact', final]).stdout.trim();
const L = loudness(final);
console.log(probe);
console.log(`loudness ${L.I} LUFS, true peak ${L.TP} dBTP, timeline ${seconds.toFixed(2)}s`);
