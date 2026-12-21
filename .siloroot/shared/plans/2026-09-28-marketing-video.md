---
type: plan
status: 완료
created: 2026-09-28
origin: docs/superpowers/plans/2026-09-28-marketing-video.md
related: [shared/requirements/marketing-video.md, shared/design/2026-09-28-marketing-video-design.md]
---

# Snapfield Promo Video Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Render a ~112 s 1920×1080 Korean promo video for Snapfield in the approved "D · isometric desk" style, with Despina narration (Gemini TTS), burned-in captions + `.srt`, Lyria background music and synthesized sound effects.

**Architecture:** A Remotion 4 project in `marketing/video/`. Node scripts generate narration clips (verified by transcription), music and SFX into `public/`, plus a manifest of clip lengths. Pure TypeScript modules turn the manifest into a frame timeline, caption cues and a ducking envelope; React scenes read their line start frames ("beats") so animation lands on the words. The timeline is computed at module load from the committed manifest (a static JSON import — same effect as `calculateMetadata`, one less async step). A render script renders H.264, loudness-normalizes to −14 LUFS and writes the SRT.

**Tech Stack:** Remotion 4.0.529 (+ @remotion/bundler, renderer, fonts), React 19.3.0, TypeScript 5.9.3, Node 22 (native type stripping, `node --test`), ffmpeg 8, Gemini API (`gemini-3.8-flash-tts`, `gemini-3.5-flash`, `gemini-3.1-pro-preview`, `lyria-3.5`).

**Spec:** `shared/design/2026-09-28-marketing-video-design.md`

## Global Constraints

- Output: 1920×1080, 30 fps, H.264 CRF 18, AAC 192 kbps 48 kHz, integrated loudness −14 LUFS, true peak ≤ −1 dBTP.
- Length target 90–120 s (plan for ~112 s). If the timeline exceeds 118 s, tighten timing first (Task 6, step 6).
- Narration: `gemini-3.8-flash-tts`, voice `Despina`, requests use the `### DIRECTOR'S NOTES` / `### TRANSCRIPT` layout (plain instructions get read aloud).
- TTS text uses Hangul readings (스냅필드, 깃허브); captions use Snapfield / GitHub.
- A line is accepted only if its transcript similarity ≥ 0.95 (1 − Levenshtein / longer length, normalized) — below that a second independent transcription may vouch for it — and its duration is plausible.
- Captions longer than 28 characters (spaces included) split once at a comma.
- Mix (track gain): narration 0 dB, music −10 dB ducked to −22 dB under speech with 0.25 s ramps, SFX ≈ −12 dB.
- API key: `GEMINI_API_KEY` env or `secrets.json` → `gemini_paid_api_keys[0]` at the repo root. Never print it.
- TypeScript imports between local files use explicit `.ts` / `.tsx` extensions (Node type stripping needs them).
- Every colour and font comes from `src/theme.ts`.
- Fonts are downloaded by `scripts/fonts.mjs` (OFL) and git-ignored; OFL texts are committed.
- Commit on branch `marketing-video`; English commit messages ending with `Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>`. No app version bump, tag or release.
- All commands below run from `marketing/video/` unless stated otherwise (Git Bash).

## File map

```
marketing/video/
├─ package.json, tsconfig.json, remotion.config.ts, narration.json
├─ scripts/  fonts.mjs gemini.mjs audio.mjs tts.mjs timeline.mjs sfx.mjs music.mjs music-check.mjs stills.mjs render.mjs
├─ src/
│  ├─ index.ts Root.tsx Promo.tsx Lab.tsx data.ts fonts.ts
│  ├─ text.ts timeline.ts captions.ts mix.ts project.ts      (pure, tested)
│  ├─ theme.ts anim.ts types.ts cams.ts
│  ├─ generated/vo-manifest.json                             (written by tts.mjs)
│  ├─ components/ Backdrop Headline Captions Logo Icons Overlay (.tsx)
│  ├─ components/iso/ IsoStage primitives devices Gear DeskWorld Cursor ScreenBits (.tsx), tour.ts
│  ├─ components/ui/ AppWindow CanvasCard Pin (.tsx)
│  └─ scenes/ S1Problem S2Pixel S3Plane S4Devices S5Input S6Canvas S7Connect S8Cta (.tsx), index.ts
├─ test/ text captions timeline mix project (.test.ts)
└─ public/ fonts/ audio/{vo,sfx,music}/ audio/bgm.mp3
```

---

### Task 1: Scaffold the Remotion project and prove fonts render

**Files:**
- Create: `marketing/video/package.json`, `marketing/video/tsconfig.json`, `marketing/video/remotion.config.ts`, `marketing/video/scripts/fonts.mjs`, `marketing/video/src/fonts.ts`, `marketing/video/src/index.ts`, `marketing/video/src/Root.tsx`
- Modify: `.gitignore` (repo root)

**Interfaces:**
- Produces: npm scripts `studio test tts sfx music music:check stills render fonts`; font families `Do Hyeon`, `Noto Sans KR` (100–900), `IBM Plex Mono` (600) loaded by importing `src/fonts.ts`.

- [ ] **Step 1: Write the project files**

**File: `marketing/video/package.json`**
```json
{
  "name": "snapfield-promo-video",
  "private": true,
  "type": "module",
  "scripts": {
    "studio": "remotion studio src/index.ts",
    "test": "node --test \"test/*.test.ts\"",
    "fonts": "node scripts/fonts.mjs",
    "tts": "node scripts/tts.mjs",
    "sfx": "node scripts/sfx.mjs",
    "music": "node scripts/music.mjs",
    "music:check": "node scripts/music-check.mjs",
    "stills": "node scripts/stills.mjs",
    "render": "node scripts/render.mjs"
  },
  "dependencies": {
    "@remotion/bundler": "4.0.529",
    "@remotion/cli": "4.0.529",
    "@remotion/fonts": "4.0.529",
    "@remotion/renderer": "4.0.529",
    "react": "19.3.0",
    "react-dom": "19.3.0",
    "remotion": "4.0.529"
  },
  "devDependencies": {
    "@types/react": "19.3.0",
    "typescript": "5.9.3"
  }
}
```

**File: `marketing/video/tsconfig.json`**
```json
{
  "compilerOptions": {
    "target": "ES2022",
    "module": "ESNext",
    "moduleResolution": "Bundler",
    "jsx": "react-jsx",
    "strict": true,
    "noEmit": true,
    "allowImportingTsExtensions": true,
    "resolveJsonModule": true,
    "skipLibCheck": true,
    "lib": ["DOM", "ES2022"]
  },
  "include": ["src", "test"]
}
```

**File: `marketing/video/remotion.config.ts`**
```ts
import { Config } from '@remotion/cli/config';

Config.setVideoImageFormat('jpeg');
Config.setJpegQuality(92);
Config.setOverwriteOutput(true);
```

**File: `marketing/video/scripts/fonts.mjs`**
```js
// Downloads the OFL fonts the video uses into public/fonts (git-ignored) plus their licences.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const dir = path.join(root, 'public', 'fonts');
fs.mkdirSync(dir, { recursive: true });
const base = 'https://github.com/google/fonts/raw/main/ofl';
const files = {
  'DoHyeon-Regular.ttf': `${base}/dohyeon/DoHyeon-Regular.ttf`,
  'NotoSansKR-VF.ttf': `${base}/notosanskr/NotoSansKR%5Bwght%5D.ttf`,
  'IBMPlexMono-SemiBold.ttf': `${base}/ibmplexmono/IBMPlexMono-SemiBold.ttf`,
  'OFL-DoHyeon.txt': `${base}/dohyeon/OFL.txt`,
  'OFL-NotoSansKR.txt': `${base}/notosanskr/OFL.txt`,
  'OFL-IBMPlexMono.txt': `${base}/ibmplexmono/OFL.txt`,
};
for (const [name, url] of Object.entries(files)) {
  const file = path.join(dir, name);
  if (fs.existsSync(file)) { console.log('have', name); continue; }
  const res = await fetch(url);
  if (!res.ok) throw new Error(`${name}: HTTP ${res.status}`);
  fs.writeFileSync(file, Buffer.from(await res.arrayBuffer()));
  console.log('fetched', name, fs.statSync(file).size, 'bytes');
}
```

**File: `marketing/video/src/fonts.ts`**
```ts
import { loadFont } from '@remotion/fonts';
import { staticFile } from 'remotion';

// Bundled OFL fonts (public/fonts) so renders never depend on system fonts.
loadFont({ family: 'Do Hyeon', url: staticFile('fonts/DoHyeon-Regular.ttf'), weight: '400' });
loadFont({ family: 'Noto Sans KR', url: staticFile('fonts/NotoSansKR-VF.ttf'), weight: '100 900' });
loadFont({ family: 'IBM Plex Mono', url: staticFile('fonts/IBMPlexMono-SemiBold.ttf'), weight: '600' });
```

**File: `marketing/video/src/index.ts`**
```ts
import { registerRoot } from 'remotion';
import { Root } from './Root.tsx';

registerRoot(Root);
```

**File: `marketing/video/src/Root.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, Composition } from 'remotion';
import './fonts.ts';

// Temporary smoke composition: proves the three bundled fonts render (replaced in Task 9).
const Smoke: React.FC = () => (
  <AbsoluteFill style={{ background: '#F6F8FC', alignItems: 'center', justifyContent: 'center', gap: 28 }}>
    <div style={{ font: '96px "Do Hyeon"', color: '#1B1E2B' }}>화면은 늘었는데, 손은 하나</div>
    <div style={{ font: '500 40px "Noto Sans KR"', color: '#4B5268' }}>Snapfield는 화면을 실제 크기로 다뤄요. ‹·› … ‘집’</div>
    <div style={{ font: '600 40px "IBM Plex Mono"', color: '#5FCF8A' }}>482 913 · 597.7×336.2 mm · 27"</div>
  </AbsoluteFill>
);

export const Root: React.FC = () => <Composition id="Smoke" component={Smoke} width={1920} height={1080} fps={30} durationInFrames={30} />;
```

- [ ] **Step 2: Ignore downloaded fonts** (repo root)

```bash
printf 'marketing/video/public/fonts/*.ttf\n' >> ../../.gitignore
```

- [ ] **Step 3: Install and fetch fonts**

```bash
npm install
npm run fonts
```
Expected: `fetched` lines for three `.ttf` files (NotoSansKR-VF ≈ 10 MB) and three OFL texts.

- [ ] **Step 4: Render the smoke still and look at it**

```bash
npx remotion still src/index.ts Smoke out/smoke.png
```
Expected: `out/smoke.png` exists (the first run also downloads Chrome Headless Shell). Open it: the headline is in Do Hyeon (rounded, heavy), the second line in Noto Sans KR, the third in a monospace face; `‹·›`, `…` and `‘집’` are real glyphs (no boxes).

- [ ] **Step 5: Commit**

```bash
git add ../../.gitignore package.json package-lock.json tsconfig.json remotion.config.ts scripts/fonts.mjs src public/fonts/*.txt
git commit -m "feat(video): scaffold Remotion project with bundled OFL fonts

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 2: Text normalization and similarity (TDD)

**Files:**
- Create: `marketing/video/src/text.ts`
- Test: `marketing/video/test/text.test.ts`

**Interfaces:**
- Produces: `normalizeKo(s: string): string`, `levenshtein(a: string, b: string): number`, `similarity(a: string, b: string): number`, `syllables(s: string): number`.

- [ ] **Step 1: Write the failing test**

**File: `marketing/video/test/text.test.ts`**
```ts
import test from 'node:test';
import assert from 'node:assert/strict';
import { levenshtein, normalizeKo, similarity, syllables } from '../src/text.ts';

test('normalizeKo drops spaces and punctuation', () => {
  assert.equal(normalizeKo('모니터에 노트북, 태블릿.'), '모니터에노트북태블릿');
});

test('normalizeKo reads brand spellings in Hangul', () => {
  assert.equal(normalizeKo('Snapfield를 GitHub에서 PC로'), '스냅필드를깃허브에서피씨로');
});

test('levenshtein counts single edits', () => {
  assert.equal(levenshtein('abc', 'abd'), 1);
  assert.equal(levenshtein('', 'ab'), 2);
  assert.equal(levenshtein('같은', '같은'), 0);
});

test('similarity ignores spacing and punctuation differences', () => {
  assert.equal(similarity('스냅필드는 화면을 실제 크기로 다뤄요.', '스냅 필드는 화면을 실제 크기로 다뤄요'), 1);
});

test('similarity collapses when the director notes are read aloud', () => {
  assert.ok(similarity('Read the following Korean script aloud. 책상 위 화면', '책상 위 화면') < 0.5);
});

test('syllables counts Hangul syllables, letters and digits', () => {
  assert.equal(syllables('PC 한 대로, 6자리'), 8);
});
```

- [ ] **Step 2: Run it and see it fail**

Run: `node --test test/text.test.ts`
Expected: FAIL — cannot find module `../src/text.ts`.

- [ ] **Step 3: Implement**

**File: `marketing/video/src/text.ts`**
```ts
// Pure text helpers for checking TTS output against the script.

const ALIASES: [RegExp, string][] = [
  [/snapfield/g, '스냅필드'],
  [/github/g, '깃허브'],
  [/pc/g, '피씨'],
];

/** Lower-cases, maps brand spellings to their Hangul reading, and drops spaces and punctuation. */
export function normalizeKo(s: string): string {
  let t = s.normalize('NFC').toLowerCase();
  for (const [re, to] of ALIASES) t = t.replace(re, to);
  return t.replace(/[\s.,!?·…'"“”‘’()[\]\-–—:;~]/g, '');
}

/** Edit distance over code points. */
export function levenshtein(a: string, b: string): number {
  const x = [...a], y = [...b];
  const row = Array.from({ length: y.length + 1 }, (_, j) => j);
  for (let i = 1; i <= x.length; i++) {
    let diag = row[0];
    row[0] = i;
    for (let j = 1; j <= y.length; j++) {
      const up = row[j];
      row[j] = Math.min(row[j] + 1, row[j - 1] + 1, diag + (x[i - 1] === y[j - 1] ? 0 : 1));
      diag = up;
    }
  }
  return row[y.length];
}

/** 1 − distance / longer length, on normalized text (1 = same words). */
export function similarity(a: string, b: string): number {
  const x = normalizeKo(a), y = normalizeKo(b);
  const n = Math.max([...x].length, [...y].length);
  return n === 0 ? 1 : 1 - levenshtein(x, y) / n;
}

/** Hangul syllables plus Latin letters and digits — a rough spoken-length measure. */
export function syllables(s: string): number {
  return [...s].filter(ch => /[\uAC00-\uD7A3A-Za-z0-9]/.test(ch)).length;
}
```

- [ ] **Step 4: Run it and see it pass**

Run: `node --test test/text.test.ts`
Expected: `# pass 6`, `# fail 0`.

- [ ] **Step 5: Commit**

```bash
git add src/text.ts test/text.test.ts
git commit -m "feat(video): transcript normalization and similarity

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 3: Timeline builder (TDD)

**Files:**
- Create: `marketing/video/src/timeline.ts`
- Test: `marketing/video/test/timeline.test.ts`

**Interfaces:**
- Produces types `Cue {text,start,end}` (seconds), `ManifestLine {id,scene,file,duration,cues}`, `SceneConfig {id,lead?,gap?,tail?}`, `Timing {fps,lead,gap,tail,overlap}`, `LineTiming {id,scene,file,from,frames,cues}`, `SceneTiming {id,from,frames,beats,lineFrames}`, `Timeline {fps,total,scenes,lines}`; function `buildTimeline(lines, scenes, timing): Timeline`.

- [ ] **Step 1: Write the failing test**

**File: `marketing/video/test/timeline.test.ts`**
```ts
import test from 'node:test';
import assert from 'node:assert/strict';
import { buildTimeline, type ManifestLine } from '../src/timeline.ts';

const T = { fps: 30, lead: 0.5, gap: 0.2, tail: 1, overlap: 0.5 };
const line = (id: string, scene: number, duration: number): ManifestLine => ({ id, scene, file: `audio/vo/${id}.wav`, duration, cues: [{ text: id, start: 0, end: duration }] });

test('a scene is lead + lines + gaps + tail', () => {
  const tl = buildTimeline([line('1a', 1, 2), line('1b', 1, 1)], [{ id: 1 }], T);
  assert.deepEqual(tl.scenes[0].beats, [15, 81]);
  assert.deepEqual(tl.scenes[0].lineFrames, [60, 30]);
  assert.equal(tl.scenes[0].frames, 141);
  assert.equal(tl.total, 141);
  assert.deepEqual(tl.lines.map(l => l.from), [15, 81]);
});

test('each later scene starts one overlap before the previous ends', () => {
  const tl = buildTimeline([line('1a', 1, 1), line('2a', 2, 1)], [{ id: 1 }, { id: 2 }], T);
  assert.equal(tl.scenes[1].from, 60);
  assert.equal(tl.lines[1].from, 75);
  assert.equal(tl.total, 135);
});

test('per-scene lead and tail override the defaults', () => {
  const tl = buildTimeline([line('1a', 1, 1)], [{ id: 1, lead: 2, tail: 0 }], T);
  assert.deepEqual(tl.scenes[0].beats, [60]);
  assert.equal(tl.scenes[0].frames, 90);
});

test('line lengths round up to whole frames', () => {
  const tl = buildTimeline([line('1a', 1, 1.01)], [{ id: 1 }], T);
  assert.deepEqual(tl.scenes[0].lineFrames, [31]);
});

test('a scene without narration is an error', () => {
  assert.throws(() => buildTimeline([line('1a', 1, 1)], [{ id: 1 }, { id: 2 }], T), /scene 2/);
});
```

- [ ] **Step 2: Run it and see it fail**

Run: `node --test test/timeline.test.ts`
Expected: FAIL — cannot find module `../src/timeline.ts`.

- [ ] **Step 3: Implement**

**File: `marketing/video/src/timeline.ts`**
```ts
// Pure timing model: narration clip lengths → scene and line frames.

export type Cue = { text: string; start: number; end: number };
export type ManifestLine = { id: string; scene: number; file: string; duration: number; cues: Cue[] };
export type SceneConfig = { id: number; lead?: number; gap?: number; tail?: number };
export type Timing = { fps: number; lead: number; gap: number; tail: number; overlap: number };
export type LineTiming = { id: string; scene: number; file: string; from: number; frames: number; cues: Cue[] };
export type SceneTiming = { id: number; from: number; frames: number; beats: number[]; lineFrames: number[] };
export type Timeline = { fps: number; total: number; scenes: SceneTiming[]; lines: LineTiming[] };

const toFrames = (sec: number, fps: number) => Math.round(sec * fps);

/**
 * Scene length = lead + Σ(line + gap between lines) + tail. Each scene after the
 * first starts `overlap` before the previous one ends (the cross-fade). Beats are
 * line starts relative to their scene; a line's `from` is absolute.
 */
export function buildTimeline(lines: ManifestLine[], scenes: SceneConfig[], t: Timing): Timeline {
  const outScenes: SceneTiming[] = [];
  const outLines: LineTiming[] = [];
  let end = 0;
  scenes.forEach((sc, idx) => {
    const own = lines.filter(l => l.scene === sc.id);
    if (own.length === 0) throw new Error(`scene ${sc.id} has no narration lines`);
    const lead = toFrames(sc.lead ?? t.lead, t.fps);
    const gap = toFrames(sc.gap ?? t.gap, t.fps);
    const tail = toFrames(sc.tail ?? t.tail, t.fps);
    const from = idx === 0 ? 0 : end - toFrames(t.overlap, t.fps);
    const beats: number[] = [];
    const lineFrames: number[] = [];
    let cursor = lead;
    own.forEach((l, i) => {
      const frames = Math.ceil(l.duration * t.fps);
      beats.push(cursor);
      lineFrames.push(frames);
      outLines.push({ id: l.id, scene: sc.id, file: l.file, from: from + cursor, frames, cues: l.cues });
      cursor += frames + (i < own.length - 1 ? gap : 0);
    });
    const frames = cursor + tail;
    outScenes.push({ id: sc.id, from, frames, beats, lineFrames });
    end = from + frames;
  });
  return { fps: t.fps, total: end, scenes: outScenes, lines: outLines };
}
```

- [ ] **Step 4: Run it and see it pass**

Run: `node --test test/timeline.test.ts`
Expected: `# pass 5`, `# fail 0`.

- [ ] **Step 5: Commit**

```bash
git add src/timeline.ts test/timeline.test.ts
git commit -m "feat(video): narration-driven timeline builder

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 4: Caption cues and SRT (TDD)

**Files:**
- Create: `marketing/video/src/captions.ts`
- Test: `marketing/video/test/captions.test.ts`

**Interfaces:**
- Consumes: `syllables` (Task 2), `Cue`, `Timeline` (Task 3).
- Produces: `splitCaption(text, maxLen=28): string[]`, `cueTimes(parts, duration, pauses): Cue[]` (clip-relative), `absoluteCues(tl: Timeline): Cue[]`, `activeCue(cues, t, hold=0.3): Cue | null`, `toSrt(cues): string`.

- [ ] **Step 1: Write the failing test**

**File: `marketing/video/test/captions.test.ts`**
```ts
import test from 'node:test';
import assert from 'node:assert/strict';
import { absoluteCues, activeCue, cueTimes, splitCaption, toSrt } from '../src/captions.ts';

const close = (a: number, b: number) => Math.abs(a - b) < 1e-9;

test('short captions stay whole', () => {
  assert.deepEqual(splitCaption('키보드는 커서를 따라가요.'), ['키보드는 커서를 따라가요.']);
});

test('long captions split at the comma nearest the middle', () => {
  assert.deepEqual(splitCaption('크기와 해상도가 다른 화면이 섞이면, 경계를 넘는 순간 커서가 엉뚱한 높이로 튀어 버리죠.'), ['크기와 해상도가 다른 화면이 섞이면,', '경계를 넘는 순간 커서가 엉뚱한 높이로 튀어 버리죠.']);
});

test('long captions without a comma stay whole', () => {
  const s = '가'.repeat(40);
  assert.deepEqual(splitCaption(s), [s]);
});

test('one part spans the whole clip', () => {
  assert.deepEqual(cueTimes(['a'], 2, []), [{ text: 'a', start: 0, end: 2 }]);
});

test('two parts cut at the pause nearest the syllable-ratio point', () => {
  const cues = cueTimes(['가나다라,', '마바사아'], 4, [{ start: 0.9, end: 1.0 }, { start: 1.9, end: 2.2 }]);
  assert.ok(close(cues[0].end, 2.05) && close(cues[1].start, 2.05), JSON.stringify(cues));
});

test('without pauses the cut falls on the syllable-ratio point', () => {
  assert.ok(close(cueTimes(['가나다', '라'], 4, [])[0].end, 3));
});

test('absoluteCues moves clip cues onto the video clock', () => {
  const tl = { fps: 30, total: 300, scenes: [], lines: [{ id: '1a', scene: 1, file: 'x', from: 60, frames: 30, cues: [{ text: 'x', start: 0, end: 1 }] }] };
  assert.deepEqual(absoluteCues(tl), [{ text: 'x', start: 2, end: 3 }]);
});

test('activeCue holds briefly but never over the next cue', () => {
  const cues = [{ text: 'a', start: 0, end: 1 }, { text: 'b', start: 1.1, end: 2 }];
  assert.equal(activeCue(cues, 1.05)?.text, 'a');
  assert.equal(activeCue(cues, 1.15)?.text, 'b');
  assert.equal(activeCue(cues, 2.2)?.text, 'b');
  assert.equal(activeCue(cues, 2.4), null);
});

test('toSrt writes numbered blocks with comma milliseconds', () => {
  assert.equal(toSrt([{ text: '안녕', start: 1.5, end: 62.25 }]), '1\n00:00:01,500 --> 00:01:02,250\n안녕\n');
});
```

- [ ] **Step 2: Run it and see it fail**

Run: `node --test test/captions.test.ts`
Expected: FAIL — cannot find module `../src/captions.ts`.

- [ ] **Step 3: Implement**

**File: `marketing/video/src/captions.ts`**
```ts
// Pure caption helpers: split long lines, time the parts, build SRT.
import { syllables } from './text.ts';
import type { Cue, Timeline } from './timeline.ts';

/** Captions longer than maxLen split once, at the comma nearest the middle. */
export function splitCaption(text: string, maxLen = 28): string[] {
  if ([...text].length <= maxLen) return [text];
  const commas = [...text.matchAll(/,\s*/g)].map(m => ({ cut: (m.index ?? 0) + 1, next: (m.index ?? 0) + m[0].length }));
  if (commas.length === 0) return [text];
  const mid = text.length / 2;
  const best = commas.reduce((a, b) => (Math.abs(b.cut - mid) < Math.abs(a.cut - mid) ? b : a));
  return [text.slice(0, best.cut).trim(), text.slice(best.next).trim()];
}

/**
 * Clip-relative cue times. Two parts split at the silence nearest the point where
 * the syllable ratio says the first part ends (when within 25% of the clip);
 * otherwise at that point.
 */
export function cueTimes(parts: string[], duration: number, pauses: { start: number; end: number }[]): Cue[] {
  if (parts.length === 1) return [{ text: parts[0], start: 0, end: duration }];
  const [a, b] = parts;
  const guess = (duration * syllables(a)) / (syllables(a) + syllables(b));
  const mids = pauses.filter(p => p.start > 0.15 && p.end < duration - 0.15).map(p => (p.start + p.end) / 2);
  const near = mids.reduce<number | null>((best, m) => (best === null || Math.abs(m - guess) < Math.abs(best - guess) ? m : best), null);
  const cut = near !== null && Math.abs(near - guess) < duration * 0.25 ? near : guess;
  return [{ text: a, start: 0, end: cut }, { text: b, start: cut, end: duration }];
}

/** All cues on the video clock (seconds). */
export function absoluteCues(tl: Timeline): Cue[] {
  return tl.lines.flatMap(l => l.cues.map(c => ({ text: c.text, start: l.from / tl.fps + c.start, end: l.from / tl.fps + c.end })));
}

/** The cue on screen at t: held `hold` s past its end, but never over the next cue. */
export function activeCue(cues: Cue[], t: number, hold = 0.3): Cue | null {
  for (let i = 0; i < cues.length; i++) {
    const c = cues[i], next = cues[i + 1];
    const end = Math.min(c.end + hold, next ? next.start : Infinity);
    if (t >= c.start && t < end) return c;
  }
  return null;
}

const stamp = (sec: number) => {
  const ms = Math.round(sec * 1000);
  const pad = (n: number, w = 2) => String(n).padStart(w, '0');
  return `${pad(Math.floor(ms / 3600000))}:${pad(Math.floor(ms / 60000) % 60)}:${pad(Math.floor(ms / 1000) % 60)},${pad(ms % 1000, 3)}`;
};

export function toSrt(cues: Cue[]): string {
  return cues.map((c, i) => `${i + 1}\n${stamp(c.start)} --> ${stamp(c.end)}\n${c.text}\n`).join('\n');
}
```

- [ ] **Step 4: Run it and see it pass**

Run: `node --test test/captions.test.ts`
Expected: `# pass 9`, `# fail 0`.

- [ ] **Step 5: Commit**

```bash
git add src/captions.ts test/captions.test.ts
git commit -m "feat(video): caption splitting, timing and SRT

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 5: Ducking envelope and 3D projection (TDD)

**Files:**
- Create: `marketing/video/src/mix.ts`, `marketing/video/src/project.ts`
- Test: `marketing/video/test/mix.test.ts`, `marketing/video/test/project.test.ts`

**Interfaces:**
- Produces (mix): `type Range = [number, number]`, `db(x): number`, `mergeRanges(ranges, maxGap): Range[]`, `duckGain(f, speech, {base,duck,ramp,total,fadeIn,fadeOut}): number`.
- Produces (project): `type Cam {cx,cy,fx,fy,zoom,tilt,spin}`, `PERSPECTIVE = 3600`, `ORIGIN_Y = -200`, `mixCam(a,b,t): Cam`, `project(cam, x, y, z): [number, number]` — must match `IsoStage` (Task 9) exactly.

- [ ] **Step 1: Write the failing tests**

**File: `marketing/video/test/mix.test.ts`**
```ts
import test from 'node:test';
import assert from 'node:assert/strict';
import { db, duckGain, mergeRanges } from '../src/mix.ts';

const O = { base: 0.5, duck: 0.1, ramp: 10, total: 1000, fadeIn: 1, fadeOut: 1 };
const close = (a: number, b: number) => Math.abs(a - b) < 1e-9;

test('mergeRanges sorts and joins ranges separated by small gaps', () => {
  assert.deepEqual(mergeRanges([[50, 60], [0, 10], [15, 20]], 5), [[0, 20], [50, 60]]);
});

test('music is ducked inside speech', () => {
  assert.ok(close(duckGain(105, [[100, 200]], O), 0.1));
});

test('music is at base level away from speech', () => {
  assert.ok(close(duckGain(500, [[100, 200]], O), 0.5));
});

test('music ramps down ahead of speech', () => {
  assert.ok(close(duckGain(95, [[100, 200]], O), 0.3));
});

test('music fades in and out at the edges', () => {
  const o = { ...O, fadeIn: 100, fadeOut: 100 };
  assert.ok(close(duckGain(50, [], o), 0.25));
  assert.ok(close(duckGain(950, [], o), 0.25));
});

test('db converts decibels to linear gain', () => {
  assert.ok(close(db(-20), 0.1));
});
```

**File: `marketing/video/test/project.test.ts`**
```ts
import test from 'node:test';
import assert from 'node:assert/strict';
import { mixCam, project } from '../src/project.ts';

const front = { cx: 960, cy: 540, fx: 0, fy: 0, zoom: 1, tilt: 90, spin: 0 };
const near = (a: number, b: number) => Math.abs(a - b) < 1e-6;

test('a frontal camera maps height straight up the screen', () => {
  const [x, y] = project(front, 0, 0, 100);
  assert.ok(near(x, 960) && near(y, 440), `${x},${y}`);
});

test('a frontal camera maps desk x straight across', () => {
  const [x, y] = project(front, 100, 0, 0);
  assert.ok(near(x, 1060) && near(y, 540), `${x},${y}`);
});

test('zoom scales distance from the focus point', () => {
  const [x] = project({ ...front, zoom: 2, fx: 50 }, 100, 0, 0);
  assert.ok(near(x, 1060), `${x}`);
});

test('mixCam interpolates every field', () => {
  const m = mixCam(front, { ...front, zoom: 3, tilt: 50 }, 0.5);
  assert.equal(m.zoom, 2);
  assert.equal(m.tilt, 70);
  assert.equal(m.cx, 960);
});
```

- [ ] **Step 2: Run them and see them fail**

Run: `node --test test/mix.test.ts test/project.test.ts`
Expected: FAIL — cannot find modules `../src/mix.ts`, `../src/project.ts`.

- [ ] **Step 3: Implement**

**File: `marketing/video/src/mix.ts`**
```ts
// Pure audio-envelope helpers for the background-music bed.

export type Range = [number, number];
export type DuckOpts = { base: number; duck: number; ramp: number; total: number; fadeIn: number; fadeOut: number };

export const db = (x: number) => Math.pow(10, x / 20);

/** Sorted ranges, with neighbours closer than maxGap joined into one. */
export function mergeRanges(ranges: Range[], maxGap: number): Range[] {
  const out: Range[] = [];
  for (const [a, b] of [...ranges].sort((p, q) => p[0] - q[0])) {
    const last = out[out.length - 1];
    if (last && a - last[1] <= maxGap) last[1] = Math.max(last[1], b);
    else out.push([a, b]);
  }
  return out;
}

/** Music gain at frame f: `duck` during speech, `base` away from it, linear ramps of `ramp` frames, plus edge fades. */
export function duckGain(f: number, speech: Range[], o: DuckOpts): number {
  let dist = Infinity;
  for (const [a, b] of speech) {
    if (f >= a && f <= b) { dist = 0; break; }
    dist = Math.min(dist, f < a ? a - f : f - b);
  }
  const t = Math.min(1, dist / o.ramp);
  const edge = Math.min(1, f / o.fadeIn, (o.total - f) / o.fadeOut);
  return Math.max(0, (o.duck + (o.base - o.duck) * t) * edge);
}
```

**File: `marketing/video/src/project.ts`**
```ts
// Screen projection that mirrors IsoStage's CSS 3D transform, for pinning 2D overlays to 3D points.

export type Cam = { cx: number; cy: number; fx: number; fy: number; zoom: number; tilt: number; spin: number };

export const PERSPECTIVE = 3600;
export const ORIGIN_Y = -200;

export function mixCam(a: Cam, b: Cam, t: number): Cam {
  const m = (k: keyof Cam) => a[k] + (b[k] - a[k]) * t;
  return { cx: m('cx'), cy: m('cy'), fx: m('fx'), fy: m('fy'), zoom: m('zoom'), tilt: m('tilt'), spin: m('spin') };
}

/**
 * Screen position of the desk point (x, y) at height z. IsoStage applies
 * scale3d(zoom) · rotateX(tilt) · rotateZ(spin) · translate(−fx, −fy) inside a
 * zero-size container at (cx, cy) with perspective 3600 and origin (0, −200).
 */
export function project(cam: Cam, x: number, y: number, z: number): [number, number] {
  const r = Math.PI / 180, ts = cam.tilt * r, ss = cam.spin * r;
  const px = x - cam.fx, py = y - cam.fy;
  const x1 = px * Math.cos(ss) - py * Math.sin(ss);
  const y1 = px * Math.sin(ss) + py * Math.cos(ss);
  const y2 = y1 * Math.cos(ts) - z * Math.sin(ts);
  const z2 = y1 * Math.sin(ts) + z * Math.cos(ts);
  const X = cam.zoom * x1, Y = cam.zoom * y2, Z = cam.zoom * z2;
  const k = PERSPECTIVE / (PERSPECTIVE - Z);
  return [cam.cx + X * k, cam.cy + ORIGIN_Y + (Y - ORIGIN_Y) * k];
}
```

- [ ] **Step 4: Run the whole suite and see it pass**

Run: `npm test`
Expected: `# pass 30`, `# fail 0` (6 + 5 + 9 + 6 + 4).

- [ ] **Step 5: Commit**

```bash
git add src/mix.ts src/project.ts test/mix.test.ts test/project.test.ts
git commit -m "feat(video): music ducking envelope and iso camera projection

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 6: Narration — generate, verify, commit the takes

**Files:**
- Create: `marketing/video/scripts/gemini.mjs`, `marketing/video/scripts/audio.mjs`, `marketing/video/narration.json`, `marketing/video/scripts/tts.mjs`, `marketing/video/scripts/timeline.mjs`
- Generates: `marketing/video/public/audio/vo/*.wav`, `marketing/video/src/generated/vo-manifest.json`

**Interfaces:**
- Consumes: `similarity`, `syllables` (Task 2), `splitCaption`, `cueTimes` (Task 4), `buildTimeline` (Task 3).
- Produces: `gemini.mjs` → `apiKey()`, `generate(model, body, retries=4)`, `audioPart(json)`, `textOf(json)`; `audio.mjs` → `run(cmd,args,opts)`, `duration(file)`, `pauses(file,noiseDb,minSec)`, `loudness(file) → {I,TP}`, `wrapPcm(pcm,rate)`, `writeWav(file,samples,rate,peak)`; manifest `{ lines: ManifestLine[] }` with extra fields `key`, `sim`, `heard`.

- [ ] **Step 1: Write the helpers**

**File: `marketing/video/scripts/gemini.mjs`**
```js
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
```

**File: `marketing/video/scripts/audio.mjs`**
```js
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
```

- [ ] **Step 2: Write the script**

**File: `marketing/video/narration.json`**
```json
{
  "model": "gemini-3.8-flash-tts",
  "voice": "Despina",
  "notes": "Style: Bright, friendly and trustworthy narrator for a Korean tech product explainer video. A warm smile in the voice, clear diction, a lively natural pace slightly brisker than conversation, light emphasis on key words. No sighs, laughter or background sounds.",
  "timing": { "fps": 30, "lead": 0.6, "gap": 0.35, "tail": 0.8, "overlap": 0.5 },
  "scenes": [
    { "id": 1, "lead": 1.6 },
    { "id": 2 },
    { "id": 3, "lead": 1.2 },
    { "id": 4, "lead": 1.0 },
    { "id": 5 },
    { "id": 6, "lead": 1.4 },
    { "id": 7, "lead": 0.8 },
    { "id": 8, "tail": 3.5 }
  ],
  "lines": [
    { "id": "1a", "scene": 1, "tts": "모니터에 노트북, 태블릿, 그리고 폰까지." },
    { "id": "1b", "scene": 1, "tts": "책상 위 화면은 계속 늘어나는데, 손은 여전히 하나예요." },
    { "id": "1c", "scene": 1, "tts": "기기를 바꿀 때마다 키보드와 마우스도 같이 바꿔 잡아야 하죠." },
    { "id": "2a", "scene": 2, "tts": "화면을 이어 주는 도구도 있지만, 대부분은 픽셀을 기준으로 이어요." },
    { "id": "2b", "scene": 2, "tts": "크기와 해상도가 다른 화면이 섞이면, 경계를 넘는 순간 커서가 엉뚱한 높이로 튀어 버리죠." },
    { "id": "3a", "scene": 3, "tts": "스냅필드는 화면을 실제 크기로 다뤄요.", "caption": "Snapfield는 화면을 실제 크기로 다뤄요." },
    { "id": "3b", "scene": 3, "tts": "모든 화면을 밀리미터 단위의 한 평면 위에, 책상에 놓인 그대로 배치하죠." },
    { "id": "3c", "scene": 3, "tts": "그래서 커서는 경계에서도 같은 높이로 넘어가고, 떨어져 있는 화면 사이도 자연스럽게 이어져요." },
    { "id": "4a", "scene": 4, "tts": "윈도우 PC는 물론이고 안드로이드 폰과 태블릿, 리눅스 데스크톱도 평면 위의 화면이 돼요." },
    { "id": "4b", "scene": 4, "tts": "PC 한 대로 여러 기기를 한꺼번에 연결해서, 전부 하나의 화면처럼 쓸 수 있어요." },
    { "id": "5a", "scene": 5, "tts": "키보드는 커서를 따라가요." },
    { "id": "5b", "scene": 5, "tts": "폰에서도 PC 키보드로 한글을 그대로 치고, 복사한 글과 이미지는 기기 사이를 오가요." },
    { "id": "5c", "scene": 5, "tts": "PC끼리는 파일도 복사해서 바로 붙여 넣을 수 있고요." },
    { "id": "6a", "scene": 6, "tts": "배치는 실제 책상 모습대로 끌어다 놓기만 하면 돼요." },
    { "id": "6b", "scene": 6, "tts": "놓는 순간 저장되고 바로 반영되죠." },
    { "id": "6c", "scene": 6, "tts": "사무실과 집처럼 자주 바뀌는 배치는 프리셋으로 저장해 두면 편해요." },
    { "id": "7a", "scene": 7, "tts": "같은 네트워크에 있는 기기는 알아서 목록에 나타나요." },
    { "id": "7b", "scene": 7, "tts": "화면에 뜬 여섯 자리 코드만 입력하면 연결 끝." },
    { "id": "7c", "scene": 7, "tts": "모든 입력과 클립보드는 암호화되어 오가고, 외부 서버는 거치지 않아요." },
    { "id": "8a", "scene": 8, "tts": "여러 기기를, 하나의 책상처럼." },
    { "id": "8b", "scene": 8, "tts": "스냅필드를 지금 깃허브에서 받아 보세요.", "caption": "Snapfield를 지금 GitHub에서 받아 보세요.", "delivery": "Deliver this closing line a touch brighter and more inviting." }
  ]
}
```

- [ ] **Step 3: Write the TTS pipeline**

**File: `marketing/video/scripts/tts.mjs`**
```js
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
```

**File: `marketing/video/scripts/timeline.mjs`**
```js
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
```

- [ ] **Step 4: Generate the narration**

Run: `node scripts/tts.mjs`
Expected: one `try` log per attempt with `sim≥0.900` on the accepted try, 21 result lines, `speech total ~95–110s over 21 lines`. `src/generated/vo-manifest.json` has 21 entries; lines 2b, 3c, 4a, 5b have two cues.

- [ ] **Step 5: Spot-check the takes**

Run: `for f in public/audio/vo/*.wav; do printf "%s " "$(basename $f)"; ffprobe -v error -show_entries stream=sample_rate,channels -of csv=p=0 "$f"; done`
Expected: every file `24000,1`. Open two or three clips' `heard` fields in the manifest and confirm they match the script.

- [ ] **Step 6: Check the length budget**

Run: `node scripts/timeline.mjs`
Expected: total between 100 and 118 s. If above 118 s: set `timing.gap` to `0.25` and `timing.tail` to `0.6` in `narration.json` and rerun `node scripts/timeline.mjs`; if still above 118 s, append ` Keep a brisk pace.` to `notes` and rerun `node scripts/tts.mjs` (the key change regenerates every line).

- [ ] **Step 7: Commit**

```bash
git add narration.json scripts/gemini.mjs scripts/audio.mjs scripts/tts.mjs scripts/timeline.mjs public/audio/vo src/generated/vo-manifest.json
git commit -m "feat(video): Despina narration takes verified by transcription

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 7: Sound effects

**Files:**
- Create: `marketing/video/scripts/sfx.mjs`
- Generates: `marketing/video/public/audio/sfx/{pop,click,key,whoosh,ding,err}.wav`

**Interfaces:**
- Consumes: `writeWav` (Task 6).
- Produces: SFX names `pop click key whoosh ding err` (the `SfxName` union in Task 9).

- [ ] **Step 1: Write the synthesizer**

**File: `marketing/video/scripts/sfx.mjs`**
```js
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
```

- [ ] **Step 2: Generate and check**

Run: `node scripts/sfx.mjs && for f in public/audio/sfx/*.wav; do printf "%s " "$(basename $f)"; ffprobe -v error -show_entries format=duration -of csv=p=0 "$f"; done`
Expected: six files, durations 0.14 / 0.04 / 0.05 / 0.60 / 0.90 / 0.32 s.

- [ ] **Step 3: Commit**

```bash
git add scripts/sfx.mjs public/audio/sfx
git commit -m "feat(video): synthesized UI sound effects

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 8: Background music candidates and pick

**Files:**
- Create: `marketing/video/scripts/music.mjs`, `marketing/video/scripts/music-check.mjs`
- Generates: `marketing/video/public/audio/music/m{1,2,3}.mp3`, `marketing/video/public/audio/bgm.mp3`

**Interfaces:**
- Consumes: `generate`, `audioPart`, `textOf` (Task 6), `duration` (Task 6).
- Produces: `public/audio/bgm.mp3` ≥ video length (render refuses otherwise).

- [ ] **Step 1: Write the scripts**

**File: `marketing/video/scripts/music.mjs`**
```js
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
```

**File: `marketing/video/scripts/music-check.mjs`**
```js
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
```

- [ ] **Step 2: Generate and screen**

Run: `node scripts/music.mjs && node scripts/music-check.mjs`
Expected: three files of ~110–125 s, then eight-line reports per file.

- [ ] **Step 3: Pick**

Choose the candidate both models report as `VOCALS: none` with `CLASH: low`; break ties by BPM nearest 100. If none qualifies, regenerate the worst candidate with a different instrumentation line (e.g. `m1` → "warm acoustic folk: nylon guitar, soft piano, gentle shaker") and re-screen, at most two more rounds; then take the lowest-risk one and flag it to the user. Then:

```bash
cp public/audio/music/m2.mp3 public/audio/bgm.mp3   # replace m2 with the chosen candidate id
ffprobe -v error -show_entries format=duration -of csv=p=0 public/audio/bgm.mp3
node scripts/timeline.mjs
```
Expected: bgm duration ≥ the timeline total. If shorter, generate another take of the chosen style.

- [ ] **Step 4: Commit**

```bash
git add scripts/music.mjs scripts/music-check.mjs public/audio/music public/audio/bgm.mp3
git commit -m "feat(video): Lyria music candidates and chosen bed

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 9: Visual foundation — theme, iso world, overlays, Lab check

**Files:**
- Create: `marketing/video/src/theme.ts`, `src/anim.ts`, `src/types.ts`, `src/cams.ts`, `src/data.ts`, `src/Lab.tsx`
- Create: `src/components/Backdrop.tsx`, `Headline.tsx`, `Captions.tsx`, `Logo.tsx`, `Icons.tsx`, `Overlay.tsx`
- Create: `src/components/iso/IsoStage.tsx`, `primitives.tsx`, `devices.tsx`, `Gear.tsx`, `DeskWorld.tsx`, `Cursor.tsx`, `ScreenBits.tsx`, `tour.ts`
- Create: `src/scenes/index.ts`, `scripts/stills.mjs`
- Modify: `src/Root.tsx` (replace the smoke composition)

**Interfaces:**
- Consumes: `Cam`, `mixCam`, `project`, `PERSPECTIVE`, `ORIGIN_Y` (Task 5); `buildTimeline` (Task 3); `activeCue` (Task 4); manifest (Task 6).
- Produces:
  - `theme.ts`: `C` palette, `FONT {head, body, mono}`, `alpha(hex, a)`.
  - `anim.ts`: `easeOut easeInOut easeBack linear`, `clamp01`, `lerp`, `prog(f,a,b,ease?)`, `at(beats,lineFrames,i,frac?)`.
  - `types.ts`: `SceneProps {beats,lineFrames,frames}`, `SfxName`, `SfxCue {frame,name,gain?}`, `SfxFn`.
  - `cams.ts`: `CAM.{isoEnter,isoWide,frontPair,frontAll,isoAll,isoPhone,isoPair,intoMain,isoCta}`.
  - `data.ts`: `NARRATION`, `TIMELINE`.
  - iso: `IsoStage({cam, style?})`, `Flat`, `Panel`, `PlaneLayer({x0,x1,z0,z1,dy?,opacity?})` (child px u = x − x0, v = z1 − z), `Streak({x0,x1,z,o})`; `devices.tsx`: `K=0.92`, `CROSS_Z=130`, `DeviceId`, `DEVICES`, `screenPx panelPx topZ screenLeft screenRight centerX yAt`, `Device`; `Keyboard Mouse`; `DeskWorld(World)`; `CursorArrow({x,y,size?,opacity?})`; `PhotoTile FileIcon FileGlyph`; `tour.ts`: `Leg`, `crossLegs(devs,a,b,startU?,endFrac?)`, `tourAt(legs,f)`, `pulse(f,t,half?)`.
  - components: `Backdrop({tone?})`, `Headline({chip?,lines,appear,hide?,tone?,size?,align?,top?})`, `Captions({cues})`, `StackMark({size})`, `Lockup({icon,text,color?})`, icons `Check ChevronDown Lock Cloud Swap`, `Keys({keys,label?,x,y,p})`, `Flyer({from,to,p,arc?,children})`.
  - `scenes/index.ts`: `SCENES: Record<number, React.FC<SceneProps>>`, `SFX: Record<number, SfxFn>`.
  - `scripts/stills.mjs <compositionId> [frame ...]` → `out/stills/<id>-<frame>.png` + `<id>-sheet.png`.

- [ ] **Step 1: Write theme, animation, types, cameras, data**

**File: `marketing/video/src/theme.ts`**
```ts
export const W = 1920;
export const H = 1080;

export const C = {
  bgTop: '#F6F8FC', bgBottom: '#E3E8F2',
  desk: '#FFFFFF', deskLow: '#F1F4FA', deskEdge: '#D9DFEA',
  ink: '#1B1E2B', inkDim: '#4B5268', inkFaint: '#8A91A6',
  bezel: '#1E2230', bezelEdge: '#2D3244', screenTop: '#2A3260', screenBottom: '#151A33',
  blue: '#5B87EE', orange: '#EBA956', green: '#5FCF8A', red: '#E06A6A',
  metal: '#C5CCDA', metalLight: '#CDD4E1', metalDark: '#BCC4D3',
  key: '#E7EBF2', keyTop: '#F7F9FC', keyEdge: '#CDD4E1',
  app: { bg: '#0A0A11', panel: '#10111A', raised: '#161620', line: '#26283A', text: '#EAECF6', dim: '#9A9EAD', faint: '#5B6070', canvasTop: '#14141F' },
} as const;

export const FONT = {
  head: '"Do Hyeon", "Noto Sans KR", sans-serif',
  body: '"Noto Sans KR", sans-serif',
  mono: '"IBM Plex Mono", "Noto Sans KR", monospace',
} as const;

export function alpha(hex: string, a: number): string {
  const n = parseInt(hex.slice(1), 16);
  return `rgba(${(n >> 16) & 255}, ${(n >> 8) & 255}, ${n & 255}, ${Math.max(0, Math.min(1, a))})`;
}
```

**File: `marketing/video/src/anim.ts`**
```ts
import { Easing } from 'remotion';

export const easeOut = Easing.out(Easing.cubic);
export const easeInOut = Easing.inOut(Easing.cubic);
export const easeBack = Easing.out(Easing.back(1.7));
export const linear = (t: number) => t;

export const clamp01 = (x: number) => (x < 0 ? 0 : x > 1 ? 1 : x);
export const lerp = (a: number, b: number, t: number) => a + (b - a) * t;

/** Eased 0→1 progress of frame f across [a, b]. */
export function prog(f: number, a: number, b: number, ease: (t: number) => number = easeOut): number {
  return ease(clamp01((f - a) / Math.max(1, b - a)));
}

/** A frame inside narration line i of a scene: its start plus a fraction of its length. */
export function at(beats: number[], lineFrames: number[], i: number, frac = 0): number {
  return beats[i] + Math.round(lineFrames[i] * frac);
}
```

**File: `marketing/video/src/types.ts`**
```ts
export type SceneProps = { beats: number[]; lineFrames: number[]; frames: number };
export type SfxName = 'pop' | 'click' | 'key' | 'whoosh' | 'ding' | 'err';
export type SfxCue = { frame: number; name: SfxName; gain?: number };
export type SfxFn = (beats: number[], lineFrames: number[]) => SfxCue[];
```

**File: `marketing/video/src/cams.ts`**
```ts
import type { Cam } from './project.ts';

// Named camera states; scenes blend between them with mixCam.
export const CAM = {
  isoEnter: { cx: 960, cy: 760, fx: 345, fy: 80, zoom: 0.46, tilt: 57, spin: -34 },
  isoWide: { cx: 960, cy: 640, fx: 345, fy: 80, zoom: 0.56, tilt: 57, spin: -34 },
  frontPair: { cx: 960, cy: 900, fx: 166, fy: 0, zoom: 1.05, tilt: 88, spin: 0 },
  frontAll: { cx: 960, cy: 880, fx: 345, fy: 0, zoom: 0.85, tilt: 88, spin: 0 },
  isoAll: { cx: 960, cy: 620, fx: 70, fy: 60, zoom: 0.5, tilt: 57, spin: -34 },
  isoPhone: { cx: 900, cy: 600, fx: 600, fy: 150, zoom: 0.78, tilt: 57, spin: -34 },
  isoPair: { cx: 900, cy: 640, fx: 200, fy: 100, zoom: 0.75, tilt: 57, spin: -34 },
  intoMain: { cx: 960, cy: 1350, fx: 0, fy: 0, zoom: 3.6, tilt: 89.5, spin: 0 },
  isoCta: { cx: 960, cy: 610, fx: 70, fy: 60, zoom: 0.5, tilt: 57, spin: -34 },
} satisfies Record<string, Cam>;
```

**File: `marketing/video/src/data.ts`**
```ts
import manifest from './generated/vo-manifest.json';
import narration from '../narration.json';
import { buildTimeline, type ManifestLine, type SceneConfig, type Timing } from './timeline.ts';

export const NARRATION = narration as { timing: Timing; scenes: SceneConfig[] };
export const TIMELINE = buildTimeline(manifest.lines as ManifestLine[], NARRATION.scenes, NARRATION.timing);
```

- [ ] **Step 2: Write the shared 2D components**

**File: `marketing/video/src/components/Backdrop.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill } from 'remotion';
import { C, alpha } from '../theme.ts';

/** Scene background: the light desk-room gradient, or the app's dark Aurora ground. */
export const Backdrop: React.FC<{ tone?: 'light' | 'dark' }> = ({ tone = 'light' }) => (
  <AbsoluteFill
    style={{
      background: tone === 'light'
        ? `linear-gradient(180deg, ${C.bgTop} 0%, ${C.bgBottom} 100%)`
        : `radial-gradient(1200px 700px at 25% 20%, ${alpha(C.blue, 0.1)}, transparent 70%), radial-gradient(900px 600px at 85% 85%, ${alpha(C.orange, 0.08)}, transparent 70%), ${C.app.bg}`,
    }}
  />
);
```

**File: `marketing/video/src/components/Headline.tsx`**
```tsx
import React from 'react';
import { useCurrentFrame } from 'remotion';
import { easeOut, prog } from '../anim.ts';
import { C, FONT } from '../theme.ts';

type Props = { chip?: string; lines: string[]; appear: number; hide?: number; tone?: 'dark' | 'light'; size?: number; align?: 'left' | 'center'; top?: number };

/** Do Hyeon headline with an optional chip, rising in at `appear` (scene frames). */
export const Headline: React.FC<Props> = ({ chip, lines, appear, hide, tone = 'dark', size = 96, align = 'left', top = 92 }) => {
  const f = useCurrentFrame();
  const inP = prog(f, appear, appear + 16, easeOut);
  const outP = hide === undefined ? 0 : prog(f, hide, hide + 12);
  const o = inP * (1 - outP);
  if (o <= 0) return null;
  const dark = tone === 'dark';
  return (
    <div style={{ position: 'absolute', left: align === 'left' ? 120 : 0, right: align === 'left' ? undefined : 0, top, textAlign: align, opacity: o, transform: `translateY(${(1 - inP) * 26 - outP * 10}px)` }}>
      {chip && (
        <div style={{ display: 'inline-block', font: `500 24px ${FONT.body}`, color: dark ? C.inkDim : C.app.dim, background: dark ? '#FFFFFF' : 'rgba(255,255,255,0.06)', border: `1px solid ${dark ? C.deskEdge : C.app.line}`, borderRadius: 999, padding: '6px 18px', marginBottom: 18 }}>{chip}</div>
      )}
      {lines.map(l => (
        <div key={l} style={{ font: `${size}px/1.08 ${FONT.head}`, color: dark ? C.ink : C.app.text, letterSpacing: '-0.01em', whiteSpace: 'nowrap' }}>{l}</div>
      ))}
    </div>
  );
};
```

**File: `marketing/video/src/components/Captions.tsx`**
```tsx
import React from 'react';
import { useCurrentFrame, useVideoConfig } from 'remotion';
import { activeCue } from '../captions.ts';
import type { Cue } from '../timeline.ts';
import { C, FONT } from '../theme.ts';

/** Burned-in caption pill at the bottom centre, driven by absolute cues. */
export const Captions: React.FC<{ cues: Cue[] }> = ({ cues }) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const t = frame / fps;
  const cue = activeCue(cues, t);
  if (!cue) return null;
  return (
    <div style={{ position: 'absolute', left: 0, right: 0, bottom: 56, display: 'flex', justifyContent: 'center', opacity: Math.min(1, (t - cue.start) / 0.12) }}>
      <div style={{ font: `500 38px ${FONT.body}`, color: C.ink, background: 'rgba(255,255,255,0.96)', padding: '10px 30px', borderRadius: 999, letterSpacing: '-0.01em', whiteSpace: 'nowrap', boxShadow: '0 10px 30px rgba(20,26,50,0.18)' }}>{cue.text}</div>
    </div>
  );
};
```

**File: `marketing/video/src/components/Logo.tsx`**
```tsx
import React from 'react';
import { C, FONT } from '../theme.ts';

/** The app's "Stack" mark: two overlapping monitors and a cursor on a dark tile. */
export const StackMark: React.FC<{ size: number }> = ({ size }) => (
  <svg width={size} height={size} viewBox="0 0 256 256" style={{ display: 'block' }}>
    <rect width="256" height="256" rx="58" fill="#12162A" />
    <rect x="58" y="76" width="106" height="72" rx="13" fill="#161A2E" stroke="#EBA956" strokeWidth="7" />
    <rect x="96" y="110" width="110" height="78" rx="13" fill="#141830" stroke="#8FA8F0" strokeWidth="7" />
    <path d="M122 124V188L137 174 148 198 159 193 148 170H170Z" fill="#FFFFFF" stroke="#0D0F1C" strokeWidth="5" strokeLinejoin="round" />
  </svg>
);

export const Lockup: React.FC<{ icon: number; text: number; color?: string }> = ({ icon, text, color = C.ink }) => (
  <div style={{ display: 'flex', alignItems: 'center', gap: icon * 0.26 }}>
    <StackMark size={icon} />
    <div style={{ font: `800 ${text}px ${FONT.body}`, color, letterSpacing: '-0.03em', lineHeight: 1 }}>Snapfield</div>
  </div>
);
```

**File: `marketing/video/src/components/Icons.tsx`**
```tsx
import React from 'react';
import { C } from '../theme.ts';

export const Check: React.FC<{ size?: number; color?: string }> = ({ size = 18, color = C.green }) => (
  <svg width={size} height={size} viewBox="0 0 24 24"><path d="M5 12.5l4.5 4.5L19 7.5" fill="none" stroke={color} strokeWidth={3} strokeLinecap="round" strokeLinejoin="round" /></svg>
);

export const ChevronDown: React.FC<{ size?: number; color?: string }> = ({ size = 16, color = C.app.dim }) => (
  <svg width={size} height={size} viewBox="0 0 24 24"><path d="M6 9l6 6 6-6" fill="none" stroke={color} strokeWidth={2.6} strokeLinecap="round" strokeLinejoin="round" /></svg>
);

export const Lock: React.FC<{ size: number; color?: string }> = ({ size, color = C.ink }) => (
  <svg width={size} height={size} viewBox="0 0 24 24">
    <rect x="5" y="10.5" width="14" height="10" rx="2.5" fill={color} />
    <path d="M8 10.5V8a4 4 0 0 1 8 0v2.5" fill="none" stroke={color} strokeWidth={2.4} />
    <circle cx="12" cy="15.5" r="1.6" fill="#FFFFFF" />
  </svg>
);

export const Cloud: React.FC<{ w: number; color: string; slash?: string }> = ({ w, color, slash }) => (
  <svg width={w} height={w * 0.66} viewBox="0 0 150 99">
    <path d="M40 84h72a26 26 0 0 0 2-52 34 34 0 0 0-64-6A28 28 0 0 0 40 84z" fill="none" stroke={color} strokeWidth={6} strokeLinejoin="round" />
    {slash && <line x1="22" y1="92" x2="128" y2="8" stroke={slash} strokeWidth={8} strokeLinecap="round" />}
  </svg>
);

export const Swap: React.FC<{ size: number; color?: string }> = ({ size, color = C.ink }) => (
  <svg width={size} height={size} viewBox="0 0 24 24"><path d="M4 8h14m-4-4 4 4-4 4M20 16H6m4-4-4 4 4 4" fill="none" stroke={color} strokeWidth={2.2} strokeLinecap="round" strokeLinejoin="round" /></svg>
);
```

**File: `marketing/video/src/components/Overlay.tsx`**
```tsx
import React from 'react';
import { C, FONT } from '../theme.ts';

/** Keycap chip, e.g. Ctrl + C. */
export const Keys: React.FC<{ keys: string[]; label?: string; x: number; y: number; p: number }> = ({ keys, label, x, y, p }) => {
  if (p <= 0) return null;
  const o = Math.min(1, p);
  return (
    <div style={{ position: 'absolute', left: x, top: y, display: 'flex', alignItems: 'center', gap: 10, opacity: o, transform: `translateY(${(1 - o) * 14}px) scale(${0.9 + 0.1 * p})` }}>
      {keys.map((k, i) => (
        <React.Fragment key={k}>
          {i > 0 && <span style={{ font: `600 22px ${FONT.body}`, color: C.inkFaint }}>+</span>}
          <span style={{ font: `600 24px ${FONT.body}`, color: C.ink, background: '#FFFFFF', border: `1.5px solid ${C.deskEdge}`, borderBottomWidth: 4, borderRadius: 10, padding: '6px 14px' }}>{k}</span>
        </React.Fragment>
      ))}
      {label && <span style={{ font: `500 24px ${FONT.body}`, color: C.inkDim, marginLeft: 6 }}>{label}</span>}
    </div>
  );
};

/** Carries content along an arc from `from` to `to` (screen px) as p goes 0 → 1. */
export const Flyer: React.FC<{ from: [number, number]; to: [number, number]; p: number; arc?: number; children: React.ReactNode }> = ({ from, to, p, arc = 180, children }) => {
  if (p <= 0 || p >= 1) return null;
  const mx = (from[0] + to[0]) / 2, my = Math.min(from[1], to[1]) - arc;
  const x = (1 - p) ** 2 * from[0] + 2 * (1 - p) * p * mx + p * p * to[0];
  const y = (1 - p) ** 2 * from[1] + 2 * (1 - p) * p * my + p * p * to[1];
  return (
    <div style={{ position: 'absolute', left: x, top: y, transform: `translate(-50%, -50%) scale(${0.75 + 0.35 * Math.sin(Math.PI * p)})`, filter: 'drop-shadow(0 14px 22px rgba(40,52,90,0.28))' }}>{children}</div>
  );
};
```

- [ ] **Step 3: Write the iso world**

**File: `marketing/video/src/components/iso/IsoStage.tsx`**
```tsx
import React from 'react';
import { ORIGIN_Y, PERSPECTIVE, type Cam } from '../../project.ts';

/** 3D desk space. Children use desk coordinates (x right, y toward the viewer, z up). project() mirrors this transform. */
export const IsoStage: React.FC<{ cam: Cam; style?: React.CSSProperties; children: React.ReactNode }> = ({ cam, style, children }) => (
  <div style={{ position: 'absolute', left: cam.cx, top: cam.cy, width: 0, height: 0, perspective: PERSPECTIVE, perspectiveOrigin: `0px ${ORIGIN_Y}px`, ...style }}>
    <div style={{ position: 'absolute', left: 0, top: 0, transformStyle: 'preserve-3d', transform: `scale3d(${cam.zoom}, ${cam.zoom}, ${cam.zoom}) rotateX(${cam.tilt}deg) rotateZ(${cam.spin}deg) translate3d(${-cam.fx}px, ${-cam.fy}px, 0px)` }}>
      {children}
    </div>
  </div>
);
```

**File: `marketing/video/src/components/iso/primitives.tsx`**
```tsx
import React from 'react';
import { C, alpha } from '../../theme.ts';

type Box = { x: number; y: number; w: number; h: number };

/** An item lying on the desk; z lifts it, tf appends extra transforms. */
export const Flat: React.FC<Box & { z?: number; tf?: string; style?: React.CSSProperties; children?: React.ReactNode }> = ({ x, y, w, h, z = 0, tf = '', style, children }) => (
  <div style={{ position: 'absolute', left: x, top: y, width: w, height: h, transformStyle: 'preserve-3d', transform: `translateZ(${z}px) ${tf}`, ...style }}>{children}</div>
);

/** A panel standing on desk line y (its bottom edge). rise 0 = lying flat, 1 = upright; elev lifts it off the desk. */
export const Panel: React.FC<Box & { elev?: number; rise?: number; style?: React.CSSProperties; children?: React.ReactNode }> = ({ x, y, w, h, elev = 0, rise = 1, style, children }) => (
  <div style={{ position: 'absolute', left: x, top: y - h, width: w, height: h, transformOrigin: '50% 100%', transformStyle: 'preserve-3d', transform: `translateZ(${elev}px) rotateX(${-90 * rise}deg)`, ...style }}>{children}</div>
);

/** A layer standing in the device plane, dy in front (+) or behind (−), spanning x0..x1 and heights z0..z1. Child px: u = x − x0, v = z1 − z. */
export const PlaneLayer: React.FC<{ x0: number; x1: number; z0: number; z1: number; dy?: number; opacity?: number; children: React.ReactNode }> = ({ x0, x1, z0, z1, dy = 3, opacity = 1, children }) => (
  <Panel x={x0} y={dy} w={x1 - x0} h={z1 - z0} elev={z0} style={{ opacity }}>{children}</Panel>
);

/** Green glow bridging the gap between two screens at height z. */
export const Streak: React.FC<{ x0: number; x1: number; z: number; o: number }> = ({ x0, x1, z, o }) => (o <= 0 ? null : (
  <Panel x={x0 - 8} y={3} w={x1 - x0 + 16} h={6} elev={z - 3} style={{ opacity: o, borderRadius: 3, background: `linear-gradient(90deg, ${alpha(C.green, 0)}, ${C.green}, ${alpha(C.green, 0)})`, boxShadow: `0 0 18px ${C.green}` }} />
));
```

**File: `marketing/video/src/components/iso/devices.tsx`**
```tsx
import React from 'react';
import { C, alpha } from '../../theme.ts';
import { Flat, Panel } from './primitives.tsx';

/** World pixels per millimetre — every device shares it, so relative sizes are true to life. */
export const K = 0.92;
/** Height above the desk where the cursor crosses between screens; inside every screen's range. */
export const CROSS_Z = 130;

export type DeviceId = 'main' | 'laptop' | 'tablet' | 'phone' | 'linux';
export type DeviceKind = 'monitor' | 'laptop' | 'tablet' | 'phone';
export type DeviceSpec = { id: DeviceId; kind: DeviceKind; mm: [number, number]; bezel: number; radius: number; x: number; elev: number; glow: string; inch: string; name: string };

export const DEVICES: Record<DeviceId, DeviceSpec> = {
  main: { id: 'main', kind: 'monitor', mm: [597.7, 336.2], bezel: 10, radius: 14, x: -285, elev: 60, glow: C.blue, inch: '27"', name: '이 PC' },
  laptop: { id: 'laptop', kind: 'laptop', mm: [301.6, 188.5], bezel: 10, radius: 12, x: 321, elev: 0, glow: C.orange, inch: '14"', name: '노트북' },
  tablet: { id: 'tablet', kind: 'tablet', mm: [236.9, 148.1], bezel: 8, radius: 14, x: 648, elev: 24, glow: C.orange, inch: '11"', name: '태블릿' },
  phone: { id: 'phone', kind: 'phone', mm: [63.6, 141.3], bezel: 4, radius: 14, x: 908, elev: 20, glow: C.green, inch: '6.1"', name: '폰' },
  linux: { id: 'linux', kind: 'monitor', mm: [531.4, 298.9], bezel: 10, radius: 14, x: -834, elev: 52, glow: C.orange, inch: '24"', name: '리눅스' },
};

export const screenPx = (d: DeviceSpec): [number, number] => [d.mm[0] * K, d.mm[1] * K];
export const panelPx = (d: DeviceSpec): [number, number] => { const [w, h] = screenPx(d); return [w + 2 * d.bezel, h + 2 * d.bezel]; };
export const topZ = (d: DeviceSpec) => d.elev + d.bezel + screenPx(d)[1];
export const screenLeft = (d: DeviceSpec) => d.x + d.bezel;
export const screenRight = (d: DeviceSpec) => d.x + d.bezel + screenPx(d)[0];
export const centerX = (d: DeviceSpec) => d.x + panelPx(d)[0] / 2;
/** Screen-local y (px from the screen's top edge) of height z above the desk. */
export const yAt = (d: DeviceSpec, z: number) => topZ(d) - z;

type DeviceProps = { spec: DeviceSpec; rise?: number; on?: number; glow?: string; opacity?: number; screenBg?: string; children?: React.ReactNode };

/** One device with its stand/deck/dock and a glowing screen; children render in screen-local px. */
export const Device: React.FC<DeviceProps> = ({ spec, rise = 1, on = 1, glow, opacity = 1, screenBg, children }) => {
  const [pw, ph] = panelPx(spec);
  const g = glow ?? spec.glow;
  const r = Math.min(1, Math.max(0, rise));
  const cx = centerX(spec);
  return (
    <>
      <Flat x={cx - pw * 0.45} y={-70} w={pw * 0.9} h={150} z={0.5} style={{ opacity: 0.9 * r * opacity, borderRadius: '50%', background: 'radial-gradient(closest-side, rgba(30,38,70,0.22), rgba(30,38,70,0))' }} />
      {spec.kind === 'monitor' && (
        <>
          <Flat x={cx - 100} y={-46} w={200} h={70} z={1} style={{ opacity, borderRadius: 18, background: C.metalLight, boxShadow: `inset 0 0 0 1.5px ${C.metalDark}` }} />
          <Panel x={cx - 22} y={-10} w={44} h={spec.elev + 14} rise={rise} style={{ opacity, borderRadius: 6, background: C.metal }} />
        </>
      )}
      {spec.kind === 'laptop' && (
        <Flat x={spec.x - 10} y={2} w={pw + 20} h={200} z={1} style={{ opacity, borderRadius: 12, background: '#EDF0F6', boxShadow: `inset 0 0 0 1.5px ${C.metalLight}` }}>
          <div style={{ position: 'absolute', left: 22, right: 22, top: 18, height: 104, borderRadius: 6, background: 'repeating-linear-gradient(90deg, #DCE2EC 0 20px, #E7EBF2 20px 24px)' }} />
          <div style={{ position: 'absolute', left: '34%', width: '32%', top: 134, height: 52, borderRadius: 8, background: '#E2E7F0', boxShadow: `inset 0 0 0 1px ${C.metalLight}` }} />
        </Flat>
      )}
      {(spec.kind === 'tablet' || spec.kind === 'phone') && (
        <>
          <Flat x={spec.x - 8} y={-44} w={pw + 16} h={48} z={1} style={{ opacity, borderRadius: 10, background: C.metalLight }} />
          <Panel x={spec.x - 8} y={6} w={pw + 16} h={spec.elev + 4} rise={rise} style={{ opacity, borderRadius: 4, background: C.metalDark }} />
        </>
      )}
      <Panel x={spec.x} y={0} w={pw} h={ph} elev={spec.elev * r} rise={rise} style={{ opacity, borderRadius: spec.radius, background: C.bezel, boxShadow: `inset 0 0 0 1px ${C.bezelEdge}` }}>
        <div style={{ position: 'absolute', inset: spec.bezel, borderRadius: Math.max(4, spec.radius - 6), overflow: 'hidden', background: screenBg ?? `linear-gradient(180deg, ${C.screenTop}, ${C.screenBottom})`, boxShadow: `0 0 0 2px ${alpha(g, 0.35 + 0.65 * on)}, 0 0 ${8 + 22 * on}px ${alpha(g, 0.25 + 0.6 * on)}` }}>
          {children}
        </div>
      </Panel>
    </>
  );
};
```

**File: `marketing/video/src/components/iso/Gear.tsx`**
```tsx
import React from 'react';
import { C, alpha } from '../../theme.ts';
import { Flat } from './primitives.tsx';

const COLS = 14, ROWS = 4;

/** Desk keyboard; key index = row·14 + col (row 1: Q at col 1 … P at col 10; row 2: A at col 1 … L at col 9; row 3 col 6 = space). */
export const Keyboard: React.FC<{ x: number; y: number; w: number; h: number; z?: number; opacity?: number; glow?: number; pressed?: number[] }> = ({ x, y, w, h, z = 1, opacity = 1, glow = 0, pressed = [] }) => (
  <Flat x={x} y={y} w={w} h={h} z={z} style={{ opacity, borderRadius: 12, background: C.key, boxShadow: `inset 0 0 0 1.5px ${C.keyEdge}, 0 0 ${28 * glow}px ${alpha(C.blue, 0.55 * glow)}` }}>
    {Array.from({ length: COLS * ROWS }, (_, i) => {
      const r = Math.floor(i / COLS), c = i % COLS, on = pressed.includes(i);
      return (
        <div key={i} style={{ position: 'absolute', left: `${3 + c * (94 / COLS)}%`, top: `${8 + r * (84 / ROWS)}%`, width: `${94 / COLS - 1.2}%`, height: `${84 / ROWS - 5}%`, borderRadius: 4, background: on ? C.blue : C.keyTop, boxShadow: on ? `0 0 14px ${alpha(C.blue, 0.85)}` : `inset 0 -2px 0 ${C.keyEdge}` }} />
      );
    })}
  </Flat>
);

export const Mouse: React.FC<{ x: number; y: number; z?: number; opacity?: number; w?: number; h?: number }> = ({ x, y, z = 1, opacity = 1, w = 62, h = 100 }) => (
  <Flat x={x} y={y} w={w} h={h} z={z} style={{ opacity, borderRadius: w / 2, background: 'linear-gradient(180deg, #FFFFFF, #EEF1F7)', boxShadow: 'inset 0 0 0 1.5px #D2D8E4, 0 8px 16px rgba(40,52,90,0.12)' }} />
);
```

**File: `marketing/video/src/components/iso/DeskWorld.tsx`**
```tsx
import React from 'react';
import { C } from '../../theme.ts';
import { Flat } from './primitives.tsx';
import { DEVICES, Device, type DeviceId } from './devices.tsx';
import { Keyboard, Mouse } from './Gear.tsx';

type PerDevice<T> = Partial<Record<DeviceId, T>>;
export type World = {
  desk?: number;
  rise?: PerDevice<number>;
  on?: PerDevice<number>;
  show?: PerDevice<number>;
  glow?: PerDevice<string>;
  screenBg?: PerDevice<string>;
  screens?: PerDevice<React.ReactNode>;
  mainGear?: { o: number; z: number };
  extraGear?: { o: number; z: number };
  keyGlow?: number;
  pressed?: number[];
  children?: React.ReactNode;
};

const ORDER: DeviceId[] = ['linux', 'main', 'laptop', 'tablet', 'phone'];

/** The shared desk: devices (linux hidden unless shown), the main keyboard+mouse, the extra per-device gear, and extra layers. */
export const DeskWorld: React.FC<World> = w => {
  const mg = w.mainGear ?? { o: 1, z: 0 };
  const eg = w.extraGear ?? { o: 0, z: 0 };
  return (
    <>
      <Flat x={-1010} y={-170} w={2160} h={640} style={{ opacity: w.desk ?? 1, borderRadius: 44, background: `linear-gradient(135deg, ${C.desk}, ${C.deskLow})`, boxShadow: `0 0 0 1.5px ${C.deskEdge}, 0 50px 90px rgba(40,52,90,0.16)` }} />
      {ORDER.map(id => {
        const show = w.show?.[id] ?? (id === 'linux' ? 0 : 1);
        if (show <= 0) return null;
        return (
          <Device key={id} spec={DEVICES[id]} rise={w.rise?.[id] ?? 1} on={w.on?.[id] ?? 0.8} glow={w.glow?.[id]} opacity={show} screenBg={w.screenBg?.[id]}>
            {w.screens?.[id]}
          </Device>
        );
      })}
      {mg.o > 0 && (
        <>
          <Keyboard x={-170} y={120} w={340} h={116} z={1 + mg.z} opacity={mg.o} glow={w.keyGlow ?? 0} pressed={w.pressed} />
          <Mouse x={230} y={150} z={1 + mg.z} opacity={mg.o} />
        </>
      )}
      {eg.o > 0 && (
        <>
          <Mouse x={560} y={222} z={1 + eg.z} opacity={eg.o} />
          <Keyboard x={650} y={52} w={230} h={80} z={1 + eg.z} opacity={eg.o} />
          <Mouse x={902} y={150} z={1 + eg.z} opacity={eg.o} w={52} h={86} />
        </>
      )}
      {w.children}
    </>
  );
};
```

**File: `marketing/video/src/components/iso/Cursor.tsx`**
```tsx
import React from 'react';

/** Arrow pointer whose tip sits at (x, y). */
export const CursorArrow: React.FC<{ x: number; y: number; size?: number; opacity?: number }> = ({ x, y, size = 30, opacity = 1 }) => (
  <svg width={(size * 26) / 36} height={size} viewBox="0 0 26 36" style={{ position: 'absolute', left: x - 1, top: y - 1, opacity, overflow: 'visible' }}>
    <path d="M1 1V31L9.5 23.5 15 35.5 20 33.3 14.6 21.5H25.5Z" fill="#FFFFFF" stroke="#10131F" strokeWidth={1.6} strokeLinejoin="round" />
  </svg>
);
```

**File: `marketing/video/src/components/iso/ScreenBits.tsx`**
```tsx
import React from 'react';
import { C, FONT, alpha } from '../../theme.ts';

/** A sunset photo thumbnail; `selected` 0..1 draws the copy highlight. */
export const PhotoTile: React.FC<{ x: number; y: number; w: number; h: number; selected?: number }> = ({ x, y, w, h, selected = 0 }) => (
  <div style={{ position: 'absolute', left: x, top: y, width: w, height: h, borderRadius: 6, overflow: 'hidden', background: 'linear-gradient(180deg, #F7B267 0%, #F4845F 45%, #7D5BA6 100%)', boxShadow: selected > 0 ? `0 0 0 ${3 * selected}px ${C.blue}, 0 0 ${18 * selected}px ${alpha(C.blue, 0.7)}` : undefined }}>
    <div style={{ position: 'absolute', left: '58%', top: '22%', width: h * 0.26, height: h * 0.26, borderRadius: '50%', background: '#FFE8A3' }} />
    <div style={{ position: 'absolute', left: 0, right: 0, bottom: 0, height: '42%', background: 'linear-gradient(180deg, #3B2E5A, #241C3A)', clipPath: 'polygon(0 45%, 22% 10%, 45% 55%, 70% 0, 100% 40%, 100% 100%, 0 100%)' }} />
  </div>
);

export const FileGlyph: React.FC<{ size: number }> = ({ size }) => (
  <div style={{ position: 'relative', width: size * 0.78, height: size, borderRadius: 4, background: '#FFFFFF', clipPath: 'polygon(0 0, 70% 0, 100% 24%, 100% 100%, 0 100%)' }}>
    <div style={{ position: 'absolute', left: 0, right: 0, bottom: size * 0.16, height: size * 0.26, background: C.red, color: '#FFFFFF', font: `700 ${Math.round(size * 0.2)}px ${FONT.body}`, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>PDF</div>
  </div>
);

/** A desktop file icon with its name; `selected` 0..1 tints it. */
export const FileIcon: React.FC<{ x: number; y: number; label: string; selected?: number; size?: number }> = ({ x, y, label, selected = 0, size = 44 }) => (
  <div style={{ position: 'absolute', left: x, top: y, width: size * 2.4, padding: 6, borderRadius: 8, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: size * 0.14, background: selected > 0 ? alpha(C.blue, 0.35 * selected) : undefined }}>
    <FileGlyph size={size} />
    <div style={{ font: `500 ${Math.round(size * 0.32)}px ${FONT.body}`, color: '#E6EAF5', whiteSpace: 'nowrap' }}>{label}</div>
  </div>
);
```

**File: `marketing/video/src/components/iso/tour.ts`**
```ts
import { CROSS_Z, DEVICES, screenPx, yAt, type DeviceId } from './devices.tsx';
import { clamp01, lerp } from '../../anim.ts';

export type Leg = { dev: DeviceId; u0: number; u1: number; v0: number; v1: number; a: number; b: number };

/** Legs that walk the cursor at CROSS_Z across devs in order, from frame a to b at constant speed. */
export function crossLegs(devs: DeviceId[], a: number, b: number, startU = 60, endFrac = 0.55): Leg[] {
  const widths = devs.map(d => screenPx(DEVICES[d])[0]);
  const spans = widths.map((w, i) => (i === devs.length - 1 ? w * endFrac : w) - (i === 0 ? startU : 0));
  const total = spans.reduce((s, x) => s + x, 0);
  let t = a;
  return devs.map((d, i) => {
    const u0 = i === 0 ? startU : 0;
    const v = yAt(DEVICES[d], CROSS_Z);
    const len = (spans[i] / total) * (b - a);
    const leg = { dev: d, u0, u1: u0 + spans[i], v0: v, v1: v, a: Math.round(t), b: Math.round(t + len) };
    t += len;
    return leg;
  });
}

/** Cursor position at frame f (screen-local px on `dev`), or null before the first leg. */
export function tourAt(legs: Leg[], f: number): { dev: DeviceId; u: number; v: number } | null {
  if (legs.length === 0 || f < legs[0].a) return null;
  const leg = legs.find(l => f < l.b) ?? legs[legs.length - 1];
  const t = clamp01((f - leg.a) / Math.max(1, leg.b - leg.a));
  return { dev: leg.dev, u: lerp(leg.u0, leg.u1, t), v: lerp(leg.v0, leg.v1, t) };
}

/** Triangle pulse (0..1) centred on frame t — the streak flash at each hop. */
export const pulse = (f: number, t: number, half = 9) => Math.max(0, 1 - Math.abs(f - t) / half);
```

- [ ] **Step 4: Write the Lab composition, scene registry, Root and stills script**

**File: `marketing/video/src/Lab.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from './components/Backdrop.tsx';
import { Headline } from './components/Headline.tsx';
import { Captions } from './components/Captions.tsx';
import { IsoStage } from './components/iso/IsoStage.tsx';
import { DeskWorld } from './components/iso/DeskWorld.tsx';
import { Streak } from './components/iso/primitives.tsx';
import { CursorArrow } from './components/iso/Cursor.tsx';
import { CROSS_Z, DEVICES, screenLeft, screenRight } from './components/iso/devices.tsx';
import { crossLegs, pulse, tourAt } from './components/iso/tour.ts';
import { CAM } from './cams.ts';

/** Check sheet for the shared world: frames 0–44 iso camera, 45–89 frontal. */
export const Lab: React.FC = () => {
  const f = useCurrentFrame();
  const legs = crossLegs(['linux', 'main', 'laptop', 'tablet', 'phone'], 0, 44);
  const cur = tourAt(legs, f % 45);
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={f < 45 ? CAM.isoAll : CAM.frontAll}>
        <DeskWorld show={{ linux: 1 }} extraGear={{ o: 1, z: 0 }} screens={cur ? { [cur.dev]: <CursorArrow x={cur.u} y={cur.v} size={30} /> } : {}}>
          {legs.slice(0, -1).map((leg, i) => (
            <Streak key={i} x0={screenRight(DEVICES[leg.dev])} x1={screenLeft(DEVICES[legs[i + 1].dev])} z={CROSS_Z} o={Math.max(0.5, pulse(f % 45, leg.b))} />
          ))}
        </DeskWorld>
      </IsoStage>
      <Headline chip="Lab" lines={['책상 위 모든 화면을,', '하나로']} appear={-20} />
      <Captions cues={[{ text: '자막 미리보기: Snapfield는 화면을 실제 크기로 다뤄요.', start: 0, end: 3 }]} />
    </AbsoluteFill>
  );
};
```

**File: `marketing/video/src/scenes/index.ts`**
```ts
import type React from 'react';
import type { SceneProps, SfxFn } from '../types.ts';

export const SCENES: Record<number, React.FC<SceneProps>> = {};
export const SFX: Record<number, SfxFn> = {};
```

**File: `marketing/video/src/Root.tsx`**
```tsx
import React from 'react';
import { Composition } from 'remotion';
import './fonts.ts';
import { Lab } from './Lab.tsx';
import { TIMELINE } from './data.ts';
import { SCENES } from './scenes/index.ts';

export const Root: React.FC = () => (
  <>
    {TIMELINE.scenes.filter(s => SCENES[s.id]).map(s => (
      <Composition key={s.id} id={`Scene${s.id}`} component={SCENES[s.id]} width={1920} height={1080} fps={TIMELINE.fps} durationInFrames={s.frames} defaultProps={{ beats: s.beats, lineFrames: s.lineFrames, frames: s.frames }} />
    ))}
    <Composition id="Lab" component={Lab} width={1920} height={1080} fps={30} durationInFrames={90} />
  </>
);
```

**File: `marketing/video/scripts/stills.mjs`**
```js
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
```

- [ ] **Step 5: Render the Lab and inspect**

Run: `node scripts/stills.mjs Lab 20 60`
Expected: `out/stills/Lab-sheet.png`. Check frame 20 (iso): white desk with five devices standing on it (linux left, 27″ monitor on a stand, laptop with deck, tablet and phone on docks), blue/orange/green screen glows, keyboard and three mice, a cursor on one screen, faint green streaks between screens, headline top-left, caption pill bottom-centre. Frame 60 (frontal): screens face the camera in one row, bottoms at their real heights, streaks line up at one height. Fix anything misplaced (camera numbers in `cams.ts`, positions in `DeskWorld.tsx`) before moving on.

- [ ] **Step 6: Commit**

```bash
git add src scripts/stills.mjs
git commit -m "feat(video): isometric desk world, overlays and Lab check composition

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 10: Scenes 1–2 — the problem

**Files:**
- Create: `marketing/video/src/scenes/S1Problem.tsx`, `marketing/video/src/scenes/S2Pixel.tsx`
- Modify: `marketing/video/src/scenes/index.ts` (register 1, 2)

**Interfaces:**
- Consumes: everything produced in Task 9.
- Produces: `S1Problem`, `sfx1`, `S2Pixel`, `sfx2`, `DELTA_MM` (the pixel-jump size shown on screen, computed from the geometry).

- [ ] **Step 1: Write the scenes**

**File: `marketing/video/src/scenes/S1Problem.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { Flat } from '../components/iso/primitives.tsx';
import type { DeviceId } from '../components/iso/devices.tsx';
import { CAM } from '../cams.ts';
import { mixCam } from '../project.ts';
import { at, easeBack, easeInOut, lerp, prog } from '../anim.ts';
import { C, alpha } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

// Devices rise as line 1 names them: 모니터에 / 노트북, / 태블릿, / 그리고 폰까지.
const RISE: [DeviceId, number][] = [['main', 0.0], ['laptop', 0.24], ['tablet', 0.47], ['phone', 0.74]];
// The mice the highlight ring hops between during line 3, and the device each one drives.
const MICE: { x: number; y: number; dev: DeviceId }[] = [{ x: 261, y: 200, dev: 'main' }, { x: 591, y: 272, dev: 'laptop' }, { x: 928, y: 193, dev: 'tablet' }];
const HOPS = [0.3, 0.55, 0.8];

export const S1Problem: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = mixCam(CAM.isoEnter, CAM.isoWide, prog(f, 0, 45, easeInOut));
  const rise: Partial<Record<DeviceId, number>> = {}, on: Partial<Record<DeviceId, number>> = {}, show: Partial<Record<DeviceId, number>> = {};
  for (const [id, fr] of RISE) {
    const t = A(0, fr);
    show[id] = prog(f, t - 14, t - 4);
    rise[id] = prog(f, t - 4, t + 16, easeBack);
    on[id] = 0.55 * prog(f, t + 8, t + 20);
  }
  const gear = { o: prog(f, beats[2], beats[2] + 5), z: lerp(90, 0, prog(f, beats[2], beats[2] + 14, easeBack)) };
  const hop = HOPS.map(fr => A(2, fr));
  const active = hop.filter(t => f >= t).length - 1;
  const mouse = active >= 0 ? MICE[active] : null;
  const ring = mouse ? prog(f, hop[active], hop[active] + 10, easeBack) : 0;
  if (mouse) on[mouse.dev] = 1;
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam}>
        <DeskWorld desk={prog(f, 0, 18)} rise={rise} on={on} show={show} mainGear={gear} extraGear={gear}>
          {mouse && (
            <Flat x={mouse.x - 64} y={mouse.y - 64} w={128} h={128} z={2} tf={`scale(${lerp(0.6, 1, ring)})`} style={{ opacity: Math.min(1, ring), borderRadius: '50%', border: `5px solid ${C.blue}`, boxShadow: `0 0 26px ${alpha(C.blue, 0.6)}` }} />
          )}
        </DeskWorld>
      </IsoStage>
      <Headline chip="책상 위 기기들" lines={['화면은 늘었는데,', '손은 하나']} appear={beats[1] - 6} />
    </AbsoluteFill>
  );
};

export const sfx1: SfxFn = (beats, lineFrames) => [
  { frame: 2, name: 'whoosh', gain: 0.16 },
  ...RISE.map(([, fr]) => ({ frame: at(beats, lineFrames, 0, fr) + 6, name: 'pop' as const, gain: 0.28 })),
  { frame: beats[2] + 9, name: 'click', gain: 0.3 },
  ...HOPS.map(fr => ({ frame: at(beats, lineFrames, 2, fr), name: 'click' as const, gain: 0.22 })),
];
```

**File: `marketing/video/src/scenes/S2Pixel.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { PlaneLayer } from '../components/iso/primitives.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { CROSS_Z, DEVICES, K, panelPx, screenLeft, screenPx, topZ, yAt } from '../components/iso/devices.tsx';
import { CAM } from '../cams.ts';
import { mixCam } from '../project.ts';
import { at, easeInOut, lerp, prog } from '../anim.ts';
import { C, FONT } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

const main = DEVICES.main, lap = DEVICES.laptop;
const [mw, mh] = screenPx(main);
const [lw, lh] = screenPx(lap);
const vMain = yAt(main, CROSS_Z);
// A pixel-based tool keeps the cursor's relative row: 80 % down the monitor becomes 80 % down the laptop.
const vWrong = (vMain / mh) * lh;
const zWrong = topZ(lap) - vWrong;
export const DELTA_MM = Math.round((CROSS_Z - zWrong) / K);

const X0 = main.x, X1 = lap.x + panelPx(lap)[0], Z1 = topZ(main) + 60;
const u = (x: number) => x - X0, v = (z: number) => Z1 - z;

export const S2Pixel: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = mixCam(CAM.isoWide, CAM.frontPair, prog(f, 0, 40, easeInOut));
  const m0 = A(1, 0.02), m1 = A(1, 0.42), jump = A(1, 0.47);
  const p = prog(f, m0, m1, easeInOut);
  const onMain = f < jump;
  const err = prog(f, jump, jump + 10);
  const flash = f >= jump && f < jump + 24 && Math.floor((f - jump) / 6) % 2 === 0;
  const xJump = screenLeft(lap) + 14;
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam}>
        <DeskWorld glow={{ laptop: flash ? C.red : C.orange }} on={{ main: 0.9, laptop: 0.9, tablet: 0.45, phone: 0.45 }} extraGear={{ o: 1, z: 0 }}
          screens={{
            main: onMain && f >= m0 - 8 ? <CursorArrow x={lerp(170, mw - 2, p)} y={lerp(110, vMain, p)} size={36} opacity={prog(f, m0 - 8, m0)} /> : null,
            laptop: onMain ? null : <CursorArrow x={26} y={vWrong} size={36} />,
          }}>
          <PlaneLayer x0={X0} x1={X1} z0={0} z1={Z1} opacity={err}>
            <svg width={X1 - X0} height={Z1} style={{ position: 'absolute', overflow: 'visible' }}>
              <line x1={u(screenLeft(main))} x2={u(screenLeft(lap) + lw)} y1={v(CROSS_Z)} y2={v(CROSS_Z)} stroke={C.inkFaint} strokeWidth={3} strokeDasharray="10 9" />
              <line x1={u(xJump)} x2={u(xJump)} y1={v(CROSS_Z)} y2={v(zWrong) - 6} stroke={C.red} strokeWidth={5} strokeDasharray="12 8" />
              <path d={`M${u(xJump) - 12} ${v(zWrong) - 22} L${u(xJump)} ${v(zWrong) - 6} L${u(xJump) + 12} ${v(zWrong) - 22}`} fill="none" stroke={C.red} strokeWidth={5} strokeLinecap="round" strokeLinejoin="round" />
              <circle cx={u(screenLeft(lap) + 26) + 8} cy={v(zWrong) + 14} r={30} fill="none" stroke={C.red} strokeWidth={4} />
              <g transform={`translate(${u(xJump) + 40}, ${v((CROSS_Z + zWrong) / 2)})`}>
                <rect x={0} y={-26} width={200} height={52} rx={26} fill="#FFFFFF" stroke={C.red} strokeWidth={3} />
                <text x={100} y={10} textAnchor="middle" style={{ font: `600 28px ${FONT.mono}` }} fill={C.red}>{`Δ ${DELTA_MM} mm`}</text>
              </g>
            </svg>
          </PlaneLayer>
        </DeskWorld>
      </IsoStage>
      <Headline chip="픽셀 기준 도구" lines={['픽셀로 이으면,', '경계에서 튄다']} appear={beats[0] + 4} />
    </AbsoluteFill>
  );
};

export const sfx2: SfxFn = (beats, lineFrames) => [
  { frame: 2, name: 'whoosh', gain: 0.16 },
  { frame: at(beats, lineFrames, 1, 0.47), name: 'err', gain: 0.3 },
];
```

**File: `marketing/video/src/scenes/index.ts`**
```ts
import type React from 'react';
import type { SceneProps, SfxFn } from '../types.ts';
import { S1Problem, sfx1 } from './S1Problem.tsx';
import { S2Pixel, sfx2 } from './S2Pixel.tsx';

export const SCENES: Record<number, React.FC<SceneProps>> = { 1: S1Problem, 2: S2Pixel };
export const SFX: Record<number, SfxFn> = { 1: sfx1, 2: sfx2 };
```

- [ ] **Step 2: Render and inspect**

Run: `node scripts/stills.mjs Scene1 && node scripts/stills.mjs Scene2`
Expected: `Scene1-sheet.png` shows the desk arriving, devices lying flat then standing one by one, the headline from line 2, gear dropping in and a blue ring on successive mice. `Scene2-sheet.png` shows the camera turning to face the monitor and laptop, the cursor gliding right at a fixed height, then landing low on the laptop with the dashed intended-height line, the red jump arrow, the `Δ 94 mm` pill (the value comes from `DELTA_MM`) and the laptop glow flashing red. Nothing clipped by the frame edge or hidden behind the headline.

- [ ] **Step 3: Commit**

```bash
git add src/scenes
git commit -m "feat(video): scenes 1-2 — cluttered desk and the pixel jump

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 11: Scenes 3–4 — the physical plane and every device

**Files:**
- Create: `marketing/video/src/scenes/S3Plane.tsx`, `marketing/video/src/scenes/S4Devices.tsx`
- Modify: `marketing/video/src/scenes/index.ts` (register 3, 4)

**Interfaces:**
- Consumes: Task 9 components; `Lockup`, `Keys`.
- Produces: `S3Plane`, `sfx3`, `S4Devices`, `sfx4`.

- [ ] **Step 1: Write the scenes**

**File: `marketing/video/src/scenes/S3Plane.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { Lockup } from '../components/Logo.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { PlaneLayer, Streak } from '../components/iso/primitives.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { CROSS_Z, DEVICES, K, centerX, panelPx, screenLeft, screenRight, topZ, type DeviceId } from '../components/iso/devices.tsx';
import { crossLegs, pulse, tourAt } from '../components/iso/tour.ts';
import { CAM } from '../cams.ts';
import { mixCam } from '../project.ts';
import { at, easeBack, easeInOut, lerp, prog } from '../anim.ts';
import { C, FONT, alpha } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

const IDS: DeviceId[] = ['main', 'laptop', 'tablet', 'phone'];
const X0 = -330, X1 = 1180, Z1 = 470;
const u = (x: number) => x - X0, v = (z: number) => Z1 - z;
const GAP_MM = Math.round((DEVICES.tablet.x - (DEVICES.laptop.x + panelPx(DEVICES.laptop)[0])) / K);
const GRID = [0.1, 0.1, 0.22, 0.22].map((a, i) => `linear-gradient(${i % 2 ? '90deg, ' : ''}${alpha(C.blue, a)} ${i < 2 ? 1 : 1.5}px, transparent ${i < 2 ? 1 : 1.5}px)`).join(', ');
const GRID_SIZE = `${10 * K}px ${10 * K}px, ${10 * K}px ${10 * K}px, ${100 * K}px ${100 * K}px, ${100 * K}px ${100 * K}px`;

/** Real-size dimension label above a device (right of it for the narrow phone). */
const DimLabel: React.FC<{ id: DeviceId; p: number }> = ({ id, p }) => {
  const d = DEVICES[id];
  const [pw, ph] = panelPx(d);
  if (id === 'phone') {
    const x = u(d.x + pw + 18), top = v(topZ(d) + d.bezel), bottom = top + ph;
    return (
      <g opacity={Math.min(1, p)} transform={`translate(${(1 - p) * 12}, 0)`}>
        <path d={`M${x} ${top}V${bottom}M${x - 8} ${top}H${x + 8}M${x - 8} ${bottom}H${x + 8}`} stroke={C.inkDim} strokeWidth={2} fill="none" />
        <text x={x + 18} y={top + ph / 2 - 6} style={{ font: `600 26px ${FONT.mono}` }} fill={C.ink}>{d.inch}</text>
        <text x={x + 18} y={top + ph / 2 + 22} style={{ font: `600 19px ${FONT.mono}` }} fill={C.inkDim}>{`${d.mm[0]}×${d.mm[1]} mm`}</text>
      </g>
    );
  }
  const cx = u(centerX(d)), y = v(topZ(d) + d.bezel) - 16;
  return (
    <g opacity={Math.min(1, p)} transform={`translate(0, ${(1 - p) * 12})`}>
      <path d={`M${cx - pw / 2 + 6} ${y}H${cx + pw / 2 - 6}M${cx - pw / 2 + 6} ${y - 8}V${y + 8}M${cx + pw / 2 - 6} ${y - 8}V${y + 8}`} stroke={C.inkDim} strokeWidth={2} fill="none" />
      <text x={cx} y={y - 40} textAnchor="middle" style={{ font: `600 26px ${FONT.mono}` }} fill={C.ink}>{d.inch}</text>
      <text x={cx} y={y - 14} textAnchor="middle" style={{ font: `600 19px ${FONT.mono}` }} fill={C.inkDim}>{`${d.mm[0]}×${d.mm[1]} mm`}</text>
    </g>
  );
};

export const S3Plane: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = mixCam(CAM.frontPair, CAM.frontAll, prog(f, A(1, 0), A(1, 0.35), easeInOut));
  const logoIn = prog(f, beats[0] - 10, beats[0] + 8, easeBack);
  const logoOut = prog(f, beats[1] - 6, beats[1] + 8);
  const veil = Math.min(prog(f, beats[0] - 12, beats[0]), 1 - logoOut);
  const grid = prog(f, A(1, 0.2), A(1, 0.5));
  const labels = IDS.map((_, i) => prog(f, A(1, 0.45 + 0.09 * i), A(1, 0.45 + 0.09 * i) + 10, easeBack));
  const legs = crossLegs(IDS, A(2, 0.02), A(2, 0.9));
  const cur = tourAt(legs, f);
  const curX = cur ? screenLeft(DEVICES[cur.dev]) + cur.u : screenLeft(DEVICES.main);
  const same = prog(f, legs[1].a, legs[1].a + 10, easeBack);
  const gap = prog(f, legs[2].a - 4, legs[2].a + 8, easeBack);
  const seam1 = (DEVICES.main.x + panelPx(DEVICES.main)[0] + DEVICES.laptop.x) / 2;
  const seam2 = (DEVICES.laptop.x + panelPx(DEVICES.laptop)[0] + DEVICES.tablet.x) / 2;
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam}>
        <DeskWorld on={{ main: 0.9, laptop: 0.9, tablet: 0.9, phone: 0.9 }} extraGear={{ o: 1, z: 0 }} screens={cur ? { [cur.dev]: <CursorArrow x={cur.u} y={cur.v} size={32} /> } : {}}>
          <PlaneLayer x0={-980} x1={1140} z0={0} z1={540} dy={-5} opacity={grid}>
            <div style={{ position: 'absolute', inset: 0, borderRadius: 24, backgroundImage: GRID, backgroundSize: GRID_SIZE, maskImage: 'radial-gradient(closest-side, #000 55%, transparent 100%)' }} />
          </PlaneLayer>
          <PlaneLayer x0={X0} x1={X1} z0={0} z1={Z1}>
            <svg width={X1 - X0} height={Z1} style={{ position: 'absolute', overflow: 'visible' }}>
              {IDS.map((id, i) => <DimLabel key={id} id={id} p={labels[i]} />)}
              {cur && <line x1={u(screenLeft(DEVICES.main))} x2={u(curX)} y1={v(CROSS_Z)} y2={v(CROSS_Z)} stroke={C.green} strokeWidth={4} strokeLinecap="round" />}
              <g opacity={Math.min(1, same)} transform={`translate(${u(seam1)}, ${v(CROSS_Z) + 34})`}>
                <rect x={-72} y={0} width={144} height={40} rx={20} fill="#FFFFFF" stroke={C.green} strokeWidth={2} />
                <text y={28} textAnchor="middle" style={{ font: `600 22px ${FONT.body}` }} fill={C.ink}>같은 높이</text>
              </g>
              <g opacity={Math.min(1, gap)} transform={`translate(${u(seam2)}, ${v(CROSS_Z) + 34})`}>
                <path d="M-16 -14V0H16V-14" fill="none" stroke={C.green} strokeWidth={3} />
                <rect x={-86} y={10} width={172} height={40} rx={20} fill="#FFFFFF" stroke={C.green} strokeWidth={2} />
                <text y={38} textAnchor="middle" style={{ font: `600 21px ${FONT.body}` }} fill={C.ink}>{`간격 ${GAP_MM} mm`}</text>
              </g>
            </svg>
          </PlaneLayer>
          {legs.slice(0, -1).map((leg, i) => (
            <Streak key={i} x0={screenRight(DEVICES[leg.dev])} x1={screenLeft(DEVICES[legs[i + 1].dev])} z={CROSS_Z} o={pulse(f, leg.b)} />
          ))}
        </DeskWorld>
      </IsoStage>
      <AbsoluteFill style={{ background: C.bgTop, opacity: veil * 0.9 }} />
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', opacity: Math.min(1, logoIn) * (1 - logoOut), transform: `scale(${lerp(0.85, 1, logoIn) - 0.06 * logoOut})` }}>
        <Lockup icon={200} text={128} />
      </AbsoluteFill>
      <Headline chip="Snapfield의 방식" lines={['실제 크기 그대로,', '하나의 평면']} appear={beats[1] + 6} />
    </AbsoluteFill>
  );
};

export const sfx3: SfxFn = (beats, lineFrames) => [
  { frame: beats[0] - 12, name: 'whoosh', gain: 0.2 },
  { frame: beats[0] + 2, name: 'ding', gain: 0.18 },
  ...[0, 1, 2, 3].map(i => ({ frame: at(beats, lineFrames, 1, 0.45 + 0.09 * i) + 4, name: 'pop' as const, gain: 0.16 })),
];
```

**File: `marketing/video/src/scenes/S4Devices.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { Keys } from '../components/Overlay.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { Flat, Panel, Streak } from '../components/iso/primitives.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { CROSS_Z, DEVICES, centerX, screenLeft, screenRight, topZ, type DeviceId } from '../components/iso/devices.tsx';
import { crossLegs, pulse, tourAt } from '../components/iso/tour.ts';
import { CAM } from '../cams.ts';
import { mixCam } from '../project.ts';
import { at, easeBack, easeInOut, lerp, prog } from '../anim.ts';
import { C, FONT, alpha } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

const CHIPS: { id: DeviceId; text: string; dot: string; frac: number }[] = [
  { id: 'main', text: 'Windows · 조작', dot: C.blue, frac: 0.02 },
  { id: 'laptop', text: 'Windows', dot: C.orange, frac: 0.08 },
  { id: 'tablet', text: 'Android', dot: C.orange, frac: 0.34 },
  { id: 'phone', text: 'Android', dot: C.green, frac: 0.4 },
  { id: 'linux', text: 'Linux', dot: C.orange, frac: 0.68 },
];
const LINUX_RISE = 0.6;
const DX = 1010, DY = 170; // desk space → SVG space (the desk starts at x −1010, y −170)
const HUB_FROM: [number, number] = [0, 70];
const HUB_TO: [DeviceId, number, number][] = [
  ['linux', centerX(DEVICES.linux), 44],
  ['laptop', centerX(DEVICES.laptop), 214],
  ['tablet', centerX(DEVICES.tablet), 40],
  ['phone', centerX(DEVICES.phone), 40],
];
const bez = (a: [number, number], c: [number, number], b: [number, number], t: number): [number, number] => [
  (1 - t) ** 2 * a[0] + 2 * (1 - t) * t * c[0] + t * t * b[0],
  (1 - t) ** 2 * a[1] + 2 * (1 - t) * t * c[1] + t * t * b[1],
];

/** OS chip floating above a device, in the device plane. */
const StandingChip: React.FC<{ id: DeviceId; text: string; dot: string; p: number }> = ({ id, text, dot, p }) => {
  if (p <= 0) return null;
  const d = DEVICES[id];
  const w = 64 + text.length * 16;
  return (
    <Panel x={centerX(d) - w / 2} y={8} w={w} h={48} elev={topZ(d) + d.bezel + 26}>
      <div style={{ position: 'absolute', inset: 0, borderRadius: 24, display: 'flex', alignItems: 'center', justifyContent: 'center', gap: 10, background: '#FFFFFF', boxShadow: `0 0 0 1.5px ${C.deskEdge}, 0 8px 18px rgba(40,52,90,0.14)`, font: `600 24px ${FONT.body}`, color: C.ink, opacity: Math.min(1, p), transform: `scale(${lerp(0.7, 1, p)})` }}>
        <span style={{ width: 12, height: 12, borderRadius: 6, background: dot }} />
        {text}
      </div>
    </Panel>
  );
};

export const S4Devices: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = mixCam(CAM.frontAll, CAM.isoAll, prog(f, 0, 42, easeInOut));
  const declutter = prog(f, 6, 24);
  const lr = A(0, LINUX_RISE);
  const draw = prog(f, A(1, 0), A(1, 0.35), easeInOut);
  const legs = crossLegs(['linux', 'main', 'laptop', 'tablet', 'phone'], A(1, 0.45), A(1, 0.95));
  const cur = tourAt(legs, f);
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam}>
        <DeskWorld show={{ linux: prog(f, lr - 12, lr - 2) }} rise={{ linux: prog(f, lr, lr + 18, easeBack) }}
          on={{ main: 1, laptop: 0.9, tablet: 0.9, phone: 0.9, linux: 0.9 * prog(f, lr + 10, lr + 22) }}
          extraGear={{ o: 1 - declutter, z: -14 * declutter }}
          screens={cur ? { [cur.dev]: <CursorArrow x={cur.u} y={cur.v} size={30} /> } : {}}>
          <Flat x={-DX} y={-DY} w={2160} h={640} z={1.5}>
            <svg width={2160} height={640} style={{ position: 'absolute', overflow: 'visible' }}>
              {HUB_TO.map(([id, x, y]) => {
                const a: [number, number] = [HUB_FROM[0] + DX, HUB_FROM[1] + DY];
                const b: [number, number] = [x + DX, y + DY];
                const c: [number, number] = [(a[0] + b[0]) / 2, Math.max(a[1], b[1]) + 150];
                return (
                  <g key={id}>
                    <path d={`M${a[0]} ${a[1]} Q${c[0]} ${c[1]} ${b[0]} ${b[1]}`} fill="none" stroke={alpha(C.blue, 0.55)} strokeWidth={6} strokeLinecap="round" pathLength={1} strokeDasharray="1 1" strokeDashoffset={1 - draw} />
                    {draw >= 1 && [0, 1, 2].map(k => { const [px, py] = bez(a, c, b, ((f - A(1, 0.35)) / 40 + k / 3) % 1); return <circle key={k} cx={px} cy={py} r={9} fill={C.orange} />; })}
                  </g>
                );
              })}
              <circle cx={HUB_FROM[0] + DX} cy={HUB_FROM[1] + DY} r={14 * draw} fill={C.blue} />
            </svg>
          </Flat>
          {CHIPS.map(c => <StandingChip key={c.id} id={c.id} text={c.text} dot={c.dot} p={prog(f, A(0, c.frac), A(0, c.frac) + 12, easeBack)} />)}
          {legs.slice(0, -1).map((leg, i) => <Streak key={i} x0={screenRight(DEVICES[leg.dev])} x1={screenLeft(DEVICES[legs[i + 1].dev])} z={CROSS_Z} o={pulse(f, leg.b)} />)}
        </DeskWorld>
      </IsoStage>
      <Headline chip="지원 기기" lines={['PC · 안드로이드 · 리눅스,', '한 평면에']} size={84} appear={beats[0] + 8} />
      <Keys keys={['Ctrl', 'Alt', '← →']} label="기기 전환" x={1300} y={112} p={prog(f, A(1, 0.58), A(1, 0.58) + 10, easeBack)} />
    </AbsoluteFill>
  );
};

export const sfx4: SfxFn = (beats, lineFrames) => [
  { frame: 2, name: 'whoosh', gain: 0.16 },
  { frame: at(beats, lineFrames, 0, LINUX_RISE) + 6, name: 'pop', gain: 0.28 },
  ...CHIPS.map(c => ({ frame: at(beats, lineFrames, 0, c.frac) + 3, name: 'click' as const, gain: 0.14 })),
  { frame: at(beats, lineFrames, 1, 0), name: 'whoosh', gain: 0.12 },
];
```

**File: `marketing/video/src/scenes/index.ts`**
```ts
import type React from 'react';
import type { SceneProps, SfxFn } from '../types.ts';
import { S1Problem, sfx1 } from './S1Problem.tsx';
import { S2Pixel, sfx2 } from './S2Pixel.tsx';
import { S3Plane, sfx3 } from './S3Plane.tsx';
import { S4Devices, sfx4 } from './S4Devices.tsx';

export const SCENES: Record<number, React.FC<SceneProps>> = { 1: S1Problem, 2: S2Pixel, 3: S3Plane, 4: S4Devices };
export const SFX: Record<number, SfxFn> = { 1: sfx1, 2: sfx2, 3: sfx3, 4: sfx4 };
```

- [ ] **Step 2: Render and inspect**

Run: `node scripts/stills.mjs Scene3 && node scripts/stills.mjs Scene4`
Expected: Scene 3 — white veil with the Stack lockup landing on "스냅필드", then the headline; the mm grid rising behind the screens; four dimension labels that do not overlap one another; the green line growing with the cursor, "같은 높이" at the first seam and "간격 32 mm" at the laptop–tablet gap. Scene 4 — camera swings back to iso, the extra keyboards and mice sink away, OS chips pop above devices in word order, the Linux monitor rises on the left, curved hub lines draw from the main monitor with orange dots flowing, the cursor tours every screen, the `Ctrl + Alt + ← →` chip shows top-right clear of the headline.

- [ ] **Step 3: Commit**

```bash
git add src/scenes
git commit -m "feat(video): scenes 3-4 — the physical plane and every device

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 12: Scene 5 — keyboard and clipboard

**Files:**
- Create: `marketing/video/src/scenes/S5Input.tsx`
- Modify: `marketing/video/src/scenes/index.ts` (register 5)

**Interfaces:**
- Consumes: `project` (Task 5), `Flyer`, `Keys`, `Swap`, `PhotoTile`, `FileIcon`, `FileGlyph` (Task 9).
- Produces: `S5Input`, `sfx5`.

- [ ] **Step 1: Write the scene**

**File: `marketing/video/src/scenes/S5Input.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { Flyer, Keys } from '../components/Overlay.tsx';
import { Swap } from '../components/Icons.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { Streak } from '../components/iso/primitives.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { FileGlyph, FileIcon, PhotoTile } from '../components/iso/ScreenBits.tsx';
import { CROSS_Z, DEVICES, centerX, screenLeft, screenRight, topZ, type DeviceId } from '../components/iso/devices.tsx';
import { crossLegs, pulse, tourAt } from '../components/iso/tour.ts';
import { CAM } from '../cams.ts';
import { mixCam, project } from '../project.ts';
import { at, easeBack, easeInOut, easeOut, lerp, prog } from '../anim.ts';
import { C, FONT, alpha } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

// Dubeolsik composition of "사진 보낼게요", one entry per keystroke (finals migrate as in the app's IME).
const TYPED = ['ㅅ', '사', '샂', '사지', '사진', '사진 ', '사진 ㅂ', '사진 보', '사진 본', '사진 보내', '사진 보낼', '사진 보낽', '사진 보낼게', '사진 보낼겡', '사진 보낼게요'];
// Desk-keyboard key per step: T K W L S space Q H S O F R P D Y.
const KEYSEQ = [19, 36, 16, 37, 30, 48, 15, 34, 30, 23, 32, 18, 24, 31, 20];
const typeAt = (k: number) => 0.02 + (0.42 * k) / (TYPED.length - 1);
const CALLOUT: [number, number] = [1330, 170];

const Bubble: React.FC<{ side: 'left' | 'right'; children: React.ReactNode }> = ({ side, children }) => (
  <div style={{ alignSelf: side === 'left' ? 'flex-start' : 'flex-end', font: `500 24px ${FONT.body}`, color: side === 'left' ? C.ink : '#FFFFFF', background: side === 'left' ? '#E6EAF2' : C.blue, padding: '12px 18px', borderRadius: side === 'left' ? '20px 20px 20px 6px' : '20px 20px 6px 20px' }}>{children}</div>
);

/** Magnified phone chat, so the Hangul typing on the tiny phone is readable. */
const ChatCallout: React.FC<{ p: number; typed: string; caret: boolean; sent: boolean; image: number }> = ({ p, typed, caret, sent, image }) => {
  if (p <= 0) return null;
  return (
    <div style={{ position: 'absolute', left: CALLOUT[0], top: CALLOUT[1], width: 430, height: 700, opacity: Math.min(1, p), transform: `translateY(${(1 - p) * 30}px)` }}>
      <div style={{ position: 'absolute', inset: 0, borderRadius: 46, background: C.bezel, boxShadow: `0 0 0 3px ${alpha(C.green, 0.9)}, 0 0 36px ${alpha(C.green, 0.45)}, 0 30px 60px rgba(40,52,90,0.25)` }} />
      <div style={{ position: 'absolute', inset: 12, borderRadius: 36, overflow: 'hidden', background: '#F4F6FB' }}>
        <div style={{ height: 78, display: 'flex', alignItems: 'flex-end', padding: '0 26px 14px', font: `700 24px ${FONT.body}`, color: C.ink, background: '#FFFFFF', borderBottom: '1px solid #E3E8F2' }}>민지</div>
        <div style={{ padding: 22, display: 'flex', flexDirection: 'column', gap: 14 }}>
          <Bubble side="left">어제 찍은 사진 있어?</Bubble>
          {sent && <Bubble side="right">사진 보낼게요</Bubble>}
          {image > 0 && (
            <div style={{ alignSelf: 'flex-end', position: 'relative', width: 230, height: 150, borderRadius: '18px 18px 6px 18px', overflow: 'hidden', opacity: Math.min(1, image), transform: `scale(${lerp(0.85, 1, image)})`, transformOrigin: '100% 100%' }}>
              <PhotoTile x={0} y={0} w={230} h={150} />
            </div>
          )}
        </div>
        <div style={{ position: 'absolute', left: 16, right: 16, bottom: 18, height: 64, borderRadius: 32, background: '#FFFFFF', boxShadow: 'inset 0 0 0 1.5px #D9DFEA', display: 'flex', alignItems: 'center', padding: '0 12px 0 24px', gap: 10 }}>
          <div style={{ flex: 1, font: `500 28px ${FONT.body}`, color: C.ink, whiteSpace: 'pre', overflow: 'hidden' }}>
            {typed}
            <span style={{ display: 'inline-block', width: 3, height: 30, marginLeft: 2, verticalAlign: -5, background: caret ? C.blue : 'transparent' }} />
          </div>
          <div style={{ width: 44, height: 44, borderRadius: 22, background: C.blue }} />
        </div>
      </div>
    </div>
  );
};

export const S5Input: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = f < beats[2] ? mixCam(CAM.isoAll, CAM.isoPhone, prog(f, 0, 30, easeInOut)) : mixCam(CAM.isoPhone, CAM.isoPair, prog(f, beats[2], A(2, 0.25), easeInOut));
  const legs = crossLegs(['main', 'laptop', 'tablet', 'phone'], A(0, 0.05), A(0, 0.85));
  const cur = tourAt(legs, f);
  const keyGlow = prog(f, A(0, 0.3), A(0, 0.6)) * (1 - prog(f, beats[2], beats[2] + 10));
  const typedN = TYPED.filter((_, k) => f >= A(1, typeAt(k))).length;
  const pressed = typedN > 0 && f - A(1, typeAt(typedN - 1)) < 4 ? [KEYSEQ[typedN - 1]] : [];
  const sentAt = A(1, 0.48);
  const callout = prog(f, beats[1] - 8, beats[1] + 6, easeOut) * (1 - prog(f, beats[2] - 4, beats[2] + 8));
  const copyAt = A(1, 0.52), flyA = A(1, 0.56), flyB = A(1, 0.76);
  const photoSel = prog(f, copyAt - 4, copyAt + 4) * (1 - prog(f, flyB, flyB + 10));
  const both = prog(f, A(1, 0.84), A(1, 0.84) + 10, easeBack) * (1 - prog(f, beats[2] - 4, beats[2] + 8));
  const fileA = A(2, 0.22), fileB = A(2, 0.56);
  const landed = prog(f, fileB, fileB + 10, easeBack);
  const main = DEVICES.main, lap = DEVICES.laptop, phone = DEVICES.phone;
  const photoPt = project(cam, screenLeft(main) + 160, 0, topZ(main) - 125);
  const filePt = project(cam, screenLeft(main) + 412, 0, topZ(main) - 66);
  const lapPt = project(cam, screenLeft(lap) + 70, 0, topZ(lap) - 62);
  const phonePt = project(cam, centerX(phone), 0, topZ(phone) - 60);
  const cursorOn = (id: DeviceId) => (cur && cur.dev === id ? <CursorArrow x={cur.u} y={cur.v} size={30} /> : null);
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam}>
        <DeskWorld on={{ main: 1, laptop: 0.9, tablet: 0.7, phone: 1 }} keyGlow={keyGlow} pressed={pressed}
          screens={{
            main: <><PhotoTile x={60} y={60} w={200} h={130} selected={photoSel} /><FileIcon x={360} y={30} label="기획안.pdf" selected={prog(f, A(2, 0.05), A(2, 0.05) + 6)} />{cursorOn('main')}</>,
            laptop: <>{landed > 0 && <div style={{ position: 'absolute', inset: 0, opacity: Math.min(1, landed), transform: `scale(${lerp(0.6, 1, landed)})`, transformOrigin: '60px 50px' }}><FileIcon x={20} y={16} label="기획안.pdf" /></div>}{cursorOn('laptop')}</>,
            tablet: cursorOn('tablet'),
            phone: cursorOn('phone'),
          }}>
          {legs.slice(0, -1).map((leg, i) => <Streak key={i} x0={screenRight(DEVICES[leg.dev])} x1={screenLeft(DEVICES[legs[i + 1].dev])} z={CROSS_Z} o={pulse(f, leg.b)} />)}
        </DeskWorld>
      </IsoStage>
      {callout > 0 && (
        <svg width={1920} height={1080} style={{ position: 'absolute', left: 0, top: 0, opacity: Math.min(1, callout) }}>
          <line x1={phonePt[0] + 24} y1={phonePt[1]} x2={CALLOUT[0]} y2={CALLOUT[1] + 330} stroke={alpha(C.green, 0.85)} strokeWidth={3} strokeDasharray="8 8" />
        </svg>
      )}
      <ChatCallout p={callout} typed={f < sentAt ? TYPED[typedN - 1] ?? '' : ''} caret={Math.floor(f / 15) % 2 === 0} sent={f >= sentAt} image={prog(f, flyB, flyB + 10, easeBack)} />
      <Keys keys={['Ctrl', 'C']} x={photoPt[0] - 70} y={photoPt[1] - 120} p={prog(f, copyAt - 2, copyAt + 8, easeBack) * (1 - prog(f, flyA + 6, flyA + 14))} />
      <Flyer from={photoPt} to={[CALLOUT[0] + 300, CALLOUT[1] + 420]} p={prog(f, flyA, flyB, easeInOut)}>
        <div style={{ position: 'relative', width: 150, height: 98, borderRadius: 10, overflow: 'hidden', boxShadow: '0 0 0 3px #FFFFFF' }}><PhotoTile x={0} y={0} w={150} h={98} /></div>
      </Flyer>
      {both > 0 && (
        <div style={{ position: 'absolute', left: CALLOUT[0] + 40, top: CALLOUT[1] + 720, display: 'flex', alignItems: 'center', gap: 10, opacity: Math.min(1, both), transform: `translateY(${(1 - Math.min(1, both)) * 12}px)`, font: `600 24px ${FONT.body}`, color: C.ink, background: '#FFFFFF', border: `1.5px solid ${C.deskEdge}`, borderRadius: 999, padding: '8px 20px' }}>
          <Swap size={26} />텍스트 · 이미지 양방향
        </div>
      )}
      <Flyer from={filePt} to={lapPt} p={prog(f, fileA, fileB, easeInOut)} arc={140}><FileGlyph size={72} /></Flyer>
      <Headline chip="입력 · 클립보드" lines={['키보드도, 클립보드도', '따라온다']} appear={beats[0] + 4} />
    </AbsoluteFill>
  );
};

export const sfx5: SfxFn = (beats, lineFrames) => {
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  return [
    ...TYPED.map((_, k) => ({ frame: A(1, typeAt(k)), name: 'key' as const, gain: 0.2 })),
    { frame: A(1, 0.52), name: 'click', gain: 0.24 },
    { frame: A(1, 0.56), name: 'whoosh', gain: 0.18 },
    { frame: A(1, 0.76), name: 'pop', gain: 0.24 },
    { frame: A(2, 0.22), name: 'whoosh', gain: 0.18 },
    { frame: A(2, 0.56), name: 'pop', gain: 0.24 },
  ];
};
```

**File: `marketing/video/src/scenes/index.ts`**
```ts
import type React from 'react';
import type { SceneProps, SfxFn } from '../types.ts';
import { S1Problem, sfx1 } from './S1Problem.tsx';
import { S2Pixel, sfx2 } from './S2Pixel.tsx';
import { S3Plane, sfx3 } from './S3Plane.tsx';
import { S4Devices, sfx4 } from './S4Devices.tsx';
import { S5Input, sfx5 } from './S5Input.tsx';

export const SCENES: Record<number, React.FC<SceneProps>> = { 1: S1Problem, 2: S2Pixel, 3: S3Plane, 4: S4Devices, 5: S5Input };
export const SFX: Record<number, SfxFn> = { 1: sfx1, 2: sfx2, 3: sfx3, 4: sfx4, 5: sfx5 };
```

- [ ] **Step 2: Render and inspect**

Run: `node scripts/stills.mjs Scene5`
Expected: the cursor hops to the phone and the keyboard glows; the chat callout (right) shows "사진 보" / "사진 보낽"-style intermediate composition, then the sent bubble; a `Ctrl + C` chip over the photo on the monitor, the photo flying into the chat as an image bubble, the "텍스트 · 이미지 양방향" chip; then the PDF flying from the monitor onto the laptop screen. The dashed leader line starts at the phone. Nothing overlaps the headline.

- [ ] **Step 3: Commit**

```bash
git add src/scenes
git commit -m "feat(video): scene 5 — keyboard follows the cursor, two-way clipboard

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 13: App UI kit and scene 6 — the layout canvas

**Files:**
- Create: `marketing/video/src/components/ui/AppWindow.tsx`, `marketing/video/src/components/ui/CanvasCard.tsx`, `marketing/video/src/components/ui/Pin.tsx`, `marketing/video/src/scenes/S6Canvas.tsx`
- Modify: `marketing/video/src/scenes/index.ts` (register 6)

**Interfaces:**
- Produces: `AppWindow({x,y,w,h,tab,title?,right?,children})` (content area starts 108 px below the top), `PresetButton({active})`, `PresetMenu({x,y,w,p,hover})`, `StatusBar({text})`, `Toast({title,message,p,right?,bottom?})`, `CardKind`, `CanvasCard({x,y,w,h,kind,remote,label,lifted?})`, `SeamArrows({x,y0,y1,f,o})`, `PinBoxes({digits,active,scale?})`, `S6Canvas`, `sfx6`.

- [ ] **Step 1: Write the UI kit**

**File: `marketing/video/src/components/ui/AppWindow.tsx`**
```tsx
import React from 'react';
import { C, FONT, alpha } from '../../theme.ts';
import { StackMark } from '../Logo.tsx';
import { Check, ChevronDown } from '../Icons.tsx';

const TABS = ['연결', '모니터 배치', '설정'];

/** Snapfield main-window chrome: title bar, segmented tabs; children fill the area from top 108. */
export const AppWindow: React.FC<{ x: number; y: number; w: number; h: number; tab: number; title?: string; right?: React.ReactNode; children: React.ReactNode }> = ({ x, y, w, h, tab, title = 'Snapfield', right, children }) => (
  <div style={{ position: 'absolute', left: x, top: y, width: w, height: h, borderRadius: 14, overflow: 'hidden', background: C.app.bg, boxShadow: `0 0 0 1px ${C.app.line}, 0 40px 90px rgba(0,0,0,0.55)` }}>
    <div style={{ height: 44, display: 'flex', alignItems: 'center', gap: 10, padding: '0 16px', background: C.app.panel, borderBottom: `1px solid ${C.app.line}` }}>
      <StackMark size={22} />
      <span style={{ font: `500 16px ${FONT.body}`, color: C.app.text }}>{title}</span>
      <span style={{ font: `500 14px ${FONT.body}`, color: C.app.faint }}>v0.16.9</span>
      <span style={{ marginLeft: 'auto', display: 'flex', gap: 22 }}>{[0, 1, 2].map(i => <span key={i} style={{ width: 12, height: 12, borderRadius: 3, border: `1.5px solid ${C.app.faint}` }} />)}</span>
    </div>
    <div style={{ height: 64, display: 'flex', alignItems: 'center', padding: '0 20px' }}>
      {TABS.map((t, i) => (
        <div key={t} style={{ font: `500 17px ${FONT.body}`, padding: '9px 20px', marginLeft: i ? -1 : 0, color: i === tab ? '#FFFFFF' : C.app.text, background: i === tab ? C.blue : C.app.raised, border: `1px solid ${i === tab ? C.blue : C.app.line}`, borderRadius: i === 0 ? '8px 0 0 8px' : i === TABS.length - 1 ? '0 8px 8px 0' : 0 }}>{t}</div>
      ))}
      <div style={{ marginLeft: 'auto' }}>{right}</div>
    </div>
    <div style={{ position: 'absolute', left: 0, right: 0, top: 108, bottom: 0 }}>{children}</div>
  </div>
);

export const PresetButton: React.FC<{ active: boolean }> = ({ active }) => (
  <div style={{ width: 132, height: 40, display: 'flex', alignItems: 'center', justifyContent: 'center', gap: 8, borderRadius: 8, background: active ? alpha(C.blue, 0.22) : C.app.raised, border: `1px solid ${active ? C.blue : C.app.line}`, font: `500 17px ${FONT.body}`, color: C.app.text }}>
    프리셋 <ChevronDown />
  </div>
);

export const PresetMenu: React.FC<{ x: number; y: number; w: number; p: number; hover: number }> = ({ x, y, w, p, hover }) => (
  <div style={{ position: 'absolute', left: x, top: y, width: w, padding: 6, borderRadius: 12, background: C.app.raised, boxShadow: `0 0 0 1px ${C.app.line}, 0 24px 50px rgba(0,0,0,0.5)`, opacity: p, transform: `translateY(${(1 - p) * -8}px)` }}>
    {['사무실', '집'].map((t, i) => (
      <div key={t} style={{ height: 44, display: 'flex', alignItems: 'center', gap: 12, padding: '0 14px', borderRadius: 8, background: hover === i ? alpha(C.blue, 0.24) : 'transparent', font: `500 18px ${FONT.body}`, color: C.app.text }}>
        <span style={{ width: 18, display: 'flex' }}>{i === 0 && <Check />}</span>
        {t}
      </div>
    ))}
    <div style={{ height: 1, background: C.app.line, margin: '6px 8px' }} />
    <div style={{ height: 44, display: 'flex', alignItems: 'center', padding: '0 14px 0 44px', font: `500 17px ${FONT.body}`, color: C.app.dim }}>현재 배치를 프리셋으로 저장…</div>
  </div>
);

export const StatusBar: React.FC<{ text: string }> = ({ text }) => (
  <div style={{ position: 'absolute', left: 0, right: 0, bottom: 0, height: 40, display: 'flex', alignItems: 'center', padding: '0 18px', borderTop: `1px solid ${C.app.line}`, background: C.app.panel, font: `500 15px ${FONT.body}`, color: C.app.dim }}>
    {text}
    <span style={{ marginLeft: 'auto', font: `600 14px ${FONT.mono}` }}>100%</span>
  </div>
);

export const Toast: React.FC<{ title: string; message: string; p: number; right?: number; bottom?: number }> = ({ title, message, p, right = 24, bottom = 64 }) => (p <= 0 ? null : (
  <div style={{ position: 'absolute', right, bottom, width: 360, padding: '14px 18px 14px 20px', borderRadius: 12, background: C.app.raised, borderLeft: `4px solid ${C.green}`, boxShadow: `0 0 0 1px ${C.app.line}, 0 18px 40px rgba(0,0,0,0.45)`, opacity: Math.min(1, p), transform: `translateX(${(1 - Math.min(1, p)) * 40}px)` }}>
    <div style={{ font: `700 19px ${FONT.body}`, color: C.app.text }}>{title}</div>
    <div style={{ font: `400 15px ${FONT.body}`, color: C.app.dim, marginTop: 4 }}>{message}</div>
  </div>
));
```

**File: `marketing/video/src/components/ui/CanvasCard.tsx`**
```tsx
import React from 'react';
import { C, FONT, alpha } from '../../theme.ts';

export type CardKind = 'monitor' | 'laptop' | 'handheld';

/** A device card as the app's calibration canvas draws it (blue = this PC, orange = remote). */
export const CanvasCard: React.FC<{ x: number; y: number; w: number; h: number; kind: CardKind; remote: boolean; label: string; lifted?: number }> = ({ x, y, w, h, kind, remote, label, lifted = 0 }) => {
  const glow = remote ? C.orange : C.blue;
  const r = kind === 'handheld' ? 10 : 8;
  return (
    <div style={{ position: 'absolute', left: x, top: y, width: w, height: h, zIndex: lifted > 0 ? 2 : 1, transform: `scale(${1 + 0.04 * lifted})`, filter: lifted > 0 ? `drop-shadow(0 ${16 * lifted}px ${20 * lifted}px rgba(0,0,0,0.55))` : undefined }}>
      {kind === 'monitor' && (
        <>
          <div style={{ position: 'absolute', left: w / 2 - 8, top: h, width: 16, height: 16, background: '#2A2F40' }} />
          <div style={{ position: 'absolute', left: w / 2 - 40, top: h + 14, width: 80, height: 6, borderRadius: 3, background: '#2A2F40' }} />
        </>
      )}
      {kind === 'laptop' && <div style={{ position: 'absolute', left: -10, right: -10, top: h, height: 10, borderRadius: '0 0 6px 6px', background: remote ? '#5A3F24' : '#2E3A5C' }} />}
      <div style={{ position: 'absolute', inset: 0, borderRadius: r, background: '#141522', boxShadow: `0 0 0 2px ${glow}, 0 0 18px ${alpha(glow, 0.45)}` }}>
        <div style={{ position: 'absolute', inset: 5, borderRadius: r - 3, background: 'linear-gradient(180deg, #171826, #0D0E17)', display: 'flex', alignItems: 'center', justifyContent: 'center', textAlign: 'center', padding: 4, font: `600 ${Math.max(12, Math.min(20, Math.round(w / 9)))}px ${FONT.body}`, color: C.app.text, lineHeight: 1.2 }}>{label}</div>
        {kind === 'handheld' && <div style={{ position: 'absolute', left: '50%', top: 8, width: 6, height: 6, marginLeft: -3, borderRadius: 3, background: '#2A2F40' }} />}
      </div>
    </div>
  );
};

/** The app's green ‹·› markers along a vertical seam where the cursor can cross, drifting sideways. */
export const SeamArrows: React.FC<{ x: number; y0: number; y1: number; f: number; o: number }> = ({ x, y0, y1, f, o }) => {
  if (o <= 0 || y1 - y0 < 20) return null;
  const n = Math.max(1, Math.floor((y1 - y0) / 34));
  return (
    <>
      {Array.from({ length: n }, (_, i) => {
        const d = (f / 20 + i / 3) % 1;
        return <div key={i} style={{ position: 'absolute', left: x - 20 + d * 12, top: y0 + ((i + 0.5) * (y1 - y0)) / n - 13, font: `700 20px ${FONT.body}`, color: C.green, opacity: o * Math.sin(Math.PI * d), letterSpacing: 1 }}>‹·›</div>;
      })}
    </>
  );
};
```

**File: `marketing/video/src/components/ui/Pin.tsx`**
```tsx
import React from 'react';
import { C, FONT, alpha } from '../../theme.ts';

/** Six code boxes; the active one glows blue and typed digits are green, as in the app's PIN entry. */
export const PinBoxes: React.FC<{ digits: string; active: number; scale?: number }> = ({ digits, active, scale = 1.5 }) => (
  <div style={{ display: 'flex', gap: 12 * scale }}>
    {Array.from({ length: 6 }, (_, i) => (
      <div key={i} style={{ width: 42 * scale, height: 50 * scale, borderRadius: 8 * scale, display: 'flex', alignItems: 'center', justifyContent: 'center', background: C.app.raised, border: `${1.5 * scale}px solid ${i === active ? C.blue : C.app.line}`, boxShadow: i === active ? `0 0 ${14 * scale}px ${alpha(C.blue, 0.6)}` : undefined, font: `600 ${26 * scale}px ${FONT.mono}`, color: C.green }}>{digits[i] ?? ''}</div>
    ))}
  </div>
);
```

- [ ] **Step 2: Write scene 6**

**File: `marketing/video/src/scenes/S6Canvas.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { AppWindow, PresetButton, PresetMenu, StatusBar, Toast } from '../components/ui/AppWindow.tsx';
import { CanvasCard, SeamArrows, type CardKind } from '../components/ui/CanvasCard.tsx';
import { CAM } from '../cams.ts';
import { mixCam } from '../project.ts';
import { at, easeInOut, lerp, prog } from '../anim.ts';
import { C } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

type Id = 'linux' | 'main' | 'laptop' | 'tablet' | 'phone';
const ORDER: Id[] = ['linux', 'main', 'laptop', 'tablet', 'phone'];
// Card sizes at 0.55 canvas px per mm, like the app's calibration canvas.
const SIZE: Record<Id, [number, number]> = { linux: [292, 164], main: [329, 185], laptop: [166, 104], tablet: [130, 81], phone: [35, 78] };
const KIND: Record<Id, CardKind> = { linux: 'monitor', main: 'monitor', laptop: 'laptop', tablet: 'handheld', phone: 'handheld' };
const LABEL: Record<Id, string> = { linux: '리눅스 · 24"', main: '이 PC · 27"', laptop: '노트북 · 14"', tablet: '태블릿', phone: '폰' };
const OFFICE: Record<Id, [number, number]> = { linux: [250, 222], main: [560, 200], laptop: [893, 317], tablet: [1080, 322], phone: [1226, 322] };
const HOME: Record<Id, [number, number]> = { linux: [196, 150], main: [520, 300], laptop: [182, 420], tablet: [862, 330], phone: [1010, 360] };
const LAPTOP_START: [number, number] = [1010, 520];
const WIN = { x: 160, y: 176, w: 1600, h: 800 };
const CANVAS: [number, number] = [WIN.x, WIN.y + 108];
const PRESET: [number, number] = [WIN.x + WIN.w - 20 - 66, WIN.y + 44 + 32];
const MENU = { x: WIN.x + WIN.w - 20 - 280, y: WIN.y + 108 + 4, w: 280 };
const HOME_ITEM: [number, number] = [MENU.x + 70, MENU.y + 6 + 44 + 22];

export const S6Canvas: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = mixCam(CAM.isoPair, CAM.intoMain, prog(f, 0, 32, easeInOut));
  const ui = prog(f, 26, 40);
  const grab = A(0, 0.14), drop = beats[1] - 2;
  const dragP = prog(f, grab + 4, drop, easeInOut);
  const lap: [number, number] = [lerp(LAPTOP_START[0], OFFICE.laptop[0], dragP), lerp(LAPTOP_START[1], OFFICE.laptop[1], dragP)];
  const dragging = f >= grab && f < drop;
  const mainRight = OFFICE.main[0] + SIZE.main[0];
  const seam = f < drop ? (dragging && Math.abs(lap[0] - (mainRight + 4)) < 70 ? 1 : 0) : 1 - prog(f, drop + 36, drop + 44);
  const saved = prog(f, A(1, 0.18), A(1, 0.18) + 10) * (1 - prog(f, beats[2] + 10, beats[2] + 18));
  const menuOpen = f >= A(2, 0.17) && f < A(2, 0.5);
  const homeP = prog(f, A(2, 0.52), A(2, 0.8), easeInOut);
  const applied = prog(f, A(2, 0.8), A(2, 0.8) + 10);
  const pos = (id: Id): [number, number] => {
    const from = id === 'laptop' ? lap : OFFICE[id];
    return [lerp(from[0], HOME[id][0], homeP), lerp(from[1], HOME[id][1], homeP)];
  };
  const lapCentre = (): [number, number] => { const [x, y] = pos('laptop'); return [CANVAS[0] + x + SIZE.laptop[0] / 2, CANVAS[1] + y + SIZE.laptop[1] / 2]; };
  const go = (a: [number, number], b: [number, number], p: number): [number, number] => [lerp(a[0], b[0], p), lerp(a[1], b[1], p)];
  const cursor: [number, number] =
    f < grab ? go([1300, 860], lapCentre(), prog(f, A(0, 0.02), grab, easeInOut))
      : f < beats[2] ? lapCentre()
        : f < A(2, 0.3) ? go(lapCentre(), PRESET, prog(f, beats[2], A(2, 0.14), easeInOut))
          : go(PRESET, HOME_ITEM, prog(f, A(2, 0.3), A(2, 0.42), easeInOut));
  return (
    <AbsoluteFill>
      <Backdrop tone="dark" />
      {ui < 1 && (
        <AbsoluteFill style={{ opacity: 1 - ui }}>
          <Backdrop />
          <IsoStage cam={cam}><DeskWorld screenBg={{ main: C.app.bg }} on={{ main: 1 }} /></IsoStage>
        </AbsoluteFill>
      )}
      <AbsoluteFill style={{ opacity: ui, transform: `scale(${lerp(0.97, 1, ui)})` }}>
        <AppWindow {...WIN} tab={1} right={<PresetButton active={menuOpen} />}>
          <div style={{ position: 'absolute', inset: 0, background: `linear-gradient(180deg, ${C.app.canvasTop}, ${C.app.bg})` }} />
          {ORDER.map(id => { const [x, y] = pos(id); return <CanvasCard key={id} x={x} y={y} w={SIZE[id][0]} h={SIZE[id][1]} kind={KIND[id]} remote={id !== 'main'} label={LABEL[id]} lifted={id === 'laptop' && dragging ? 1 : 0} />; })}
          <SeamArrows x={mainRight + 2} y0={Math.max(OFFICE.main[1], lap[1])} y1={Math.min(OFFICE.main[1] + SIZE.main[1], lap[1] + SIZE.laptop[1])} f={f} o={seam * (1 - homeP)} />
          <StatusBar text={seam > 0 ? '초록 화살표 = 커서가 건너는 구간' : '드래그하면 통과 구간 표시'} />
          <Toast title="배치 저장됨" message="연결에 바로 반영됐어요" p={saved} />
          <Toast title="프리셋 ‘집’ 적용" message="모든 기기 배치를 한 번에 바꿨어요" p={applied} />
        </AppWindow>
        {menuOpen && <PresetMenu x={MENU.x} y={MENU.y} w={MENU.w} p={prog(f, A(2, 0.17), A(2, 0.17) + 6)} hover={f >= A(2, 0.4) ? 1 : -1} />}
        <CursorArrow x={cursor[0]} y={cursor[1]} size={40} />
      </AbsoluteFill>
      <Headline tone="light" lines={['끌어다 놓으면, 그 자리가 경계']} size={70} top={72} appear={34} />
    </AbsoluteFill>
  );
};

export const sfx6: SfxFn = (beats, lineFrames) => {
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  return [
    { frame: 0, name: 'whoosh', gain: 0.2 },
    { frame: A(0, 0.14), name: 'click', gain: 0.26 },
    { frame: beats[1] - 2, name: 'click', gain: 0.26 },
    { frame: A(1, 0.18), name: 'ding', gain: 0.16 },
    { frame: A(2, 0.16), name: 'click', gain: 0.24 },
    { frame: A(2, 0.5), name: 'click', gain: 0.24 },
    { frame: A(2, 0.8), name: 'ding', gain: 0.16 },
  ];
};
```

**File: `marketing/video/src/scenes/index.ts`**
```ts
import type React from 'react';
import type { SceneProps, SfxFn } from '../types.ts';
import { S1Problem, sfx1 } from './S1Problem.tsx';
import { S2Pixel, sfx2 } from './S2Pixel.tsx';
import { S3Plane, sfx3 } from './S3Plane.tsx';
import { S4Devices, sfx4 } from './S4Devices.tsx';
import { S5Input, sfx5 } from './S5Input.tsx';
import { S6Canvas, sfx6 } from './S6Canvas.tsx';

export const SCENES: Record<number, React.FC<SceneProps>> = { 1: S1Problem, 2: S2Pixel, 3: S3Plane, 4: S4Devices, 5: S5Input, 6: S6Canvas };
export const SFX: Record<number, SfxFn> = { 1: sfx1, 2: sfx2, 3: sfx3, 4: sfx4, 5: sfx5, 6: sfx6 };
```

- [ ] **Step 3: Render and inspect**

Run: `node scripts/stills.mjs Scene6`
Expected: the camera dives into the monitor until its dark screen fills the frame, then the Snapfield window (모니터 배치 tab active, 프리셋 button top-right) fades in under the light headline. The laptop card is dragged next to the monitor card with green `‹·›` markers on the shared edge and a lifted shadow; after the drop the "배치 저장됨" toast slides in; the preset menu opens with ✓ 사무실 / 집 (집 highlighted), and every card glides to the home arrangement with the "프리셋 ‘집’ 적용" toast.

- [ ] **Step 4: Commit**

```bash
git add src/components/ui src/scenes
git commit -m "feat(video): app UI kit and scene 6 — drag-to-place canvas and presets

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 14: Scene 7 — discovery, six-digit code, encryption

**Files:**
- Create: `marketing/video/src/scenes/S7Connect.tsx`
- Modify: `marketing/video/src/scenes/index.ts` (register 7)

**Interfaces:**
- Consumes: `AppWindow`, `Toast`, `PinBoxes`, `Lock`, `Cloud` (Tasks 9, 13).
- Produces: `S7Connect`, `sfx7`.

- [ ] **Step 1: Write the scene**

**File: `marketing/video/src/scenes/S7Connect.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { Cloud, Lock } from '../components/Icons.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { AppWindow, Toast } from '../components/ui/AppWindow.tsx';
import { PinBoxes } from '../components/ui/Pin.tsx';
import { at, easeBack, easeInOut, easeOut, lerp, prog } from '../anim.ts';
import { C, FONT, alpha } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

const ROWS = [
  { name: '리눅스 데스크톱', ip: '192.168.0.31' },
  { name: '태블릿', ip: '192.168.0.27' },
  { name: '노트북', ip: '192.168.0.24' },
];
const CODE = '482913';
const TYPE_AT = [0.18, 0.27, 0.36, 0.45, 0.54, 0.63];
const CTRL = { x: 120, y: 300, w: 880, h: 640 };
const RECV = { x: 1160, y: 340, w: 640, h: 560 };
const ROW_TOP = 70, ROW_H = 84;
// After the 7c split: controller scales 0.8 about its left edge and shifts −80; receiver about its right edge and shifts +60.
const TUNNEL = { x0: CTRL.x - 80 + CTRL.w * 0.8, x1: RECV.x + RECV.w + 60 - RECV.w * 0.8, y: 620 };
const MID = (TUNNEL.x0 + TUNNEL.x1) / 2;

const Row: React.FC<{ name: string; ip: string; p: number; connected: boolean }> = ({ name, ip, p, connected }) => (
  <div style={{ height: ROW_H - 12, marginBottom: 12, display: 'flex', alignItems: 'center', gap: 16, padding: '0 20px', borderRadius: 12, background: C.app.raised, border: `1px solid ${connected ? alpha(C.green, 0.6) : C.app.line}`, opacity: Math.min(1, p), transform: `translateY(${(1 - Math.min(1, p)) * 14}px)` }}>
    <div style={{ flex: 1 }}>
      <div style={{ font: `600 21px ${FONT.body}`, color: C.app.text }}>{name}</div>
      <div style={{ font: `600 15px ${FONT.mono}`, color: C.app.dim, marginTop: 2 }}>{ip}</div>
    </div>
    <div style={{ display: 'flex', alignItems: 'center', gap: 8, font: `500 16px ${FONT.body}`, color: C.green }}>
      <span style={{ width: 10, height: 10, borderRadius: 5, background: C.green }} />
      {connected ? '연결됨' : '온라인'}
    </div>
    <div style={{ width: 150, height: 42, borderRadius: 8, display: 'flex', alignItems: 'center', justifyContent: 'center', font: `500 17px ${FONT.body}`, color: connected ? C.app.dim : '#FFFFFF', background: connected ? 'transparent' : C.blue, border: `1px solid ${connected ? C.app.line : C.blue}` }}>{connected ? '조작 중' : '코드 입력'}</div>
  </div>
);

export const S7Connect: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const win = prog(f, 0, 16, easeOut);
  const rowP = ROWS.map((_, i) => prog(f, A(0, 0.14 + 0.2 * i), A(0, 0.14 + 0.2 * i) + 10, easeBack));
  const click = A(1, 0.04);
  const sheet = prog(f, click + 2, click + 12, easeOut) * (1 - prog(f, A(1, 0.72), A(1, 0.72) + 10));
  const typedN = TYPE_AT.filter(fr => f >= A(1, fr)).length;
  const connected = f >= A(1, 0.76);
  const toast = prog(f, A(1, 0.8), A(1, 0.8) + 10) * (1 - prog(f, beats[2] + 2, beats[2] + 10));
  const split = prog(f, beats[2], beats[2] + 22, easeInOut);
  const lock = prog(f, A(2, 0.06), A(2, 0.06) + 12, easeBack);
  const cloud = prog(f, A(2, 0.5), A(2, 0.5) + 12, easeBack);
  const lan = prog(f, A(2, 0.62), A(2, 0.62) + 12, easeBack);
  const btn: [number, number] = [CTRL.x + CTRL.w - 20 - 20 - 75, CTRL.y + 108 + ROW_TOP + 2 * ROW_H + (ROW_H - 12) / 2];
  const cp = prog(f, A(0, 0.8), click, easeInOut);
  const scale = lerp(1, 0.8, split);
  const tw = (TUNNEL.x1 - TUNNEL.x0) * split;
  return (
    <AbsoluteFill>
      <Backdrop tone="dark" />
      <AbsoluteFill style={{ opacity: win }}>
        <AbsoluteFill style={{ transformOrigin: `${CTRL.x}px ${CTRL.y + CTRL.h / 2}px`, transform: `translateX(${-80 * split}px) scale(${scale})` }}>
          <AppWindow {...CTRL} tab={0}>
            <div style={{ position: 'absolute', left: 20, right: 20, top: 16, display: 'flex', alignItems: 'center', font: `600 18px ${FONT.body}`, color: C.app.text }}>
              기기 추가
              <span style={{ display: 'flex', alignItems: 'center', gap: 8, marginLeft: 16, font: `500 15px ${FONT.body}`, color: C.app.dim }}>
                <span style={{ width: 8, height: 8, borderRadius: 4, background: C.green, opacity: 0.4 + 0.6 * Math.abs(Math.sin(f / 9)) }} />
                같은 네트워크에서 찾는 중
              </span>
            </div>
            <div style={{ position: 'absolute', left: 20, right: 20, top: ROW_TOP }}>
              {ROWS.map((r, i) => <Row key={r.name} name={r.name} ip={r.ip} p={rowP[i]} connected={connected && i === 2} />)}
            </div>
            {sheet > 0 && (
              <div style={{ position: 'absolute', left: 0, right: 0, bottom: 0, height: 330, transform: `translateY(${(1 - sheet) * 330}px)`, background: C.app.panel, borderTop: `1px solid ${C.app.line}`, borderRadius: '18px 18px 0 0', boxShadow: '0 -20px 50px rgba(0,0,0,0.45)', display: 'flex', flexDirection: 'column', alignItems: 'center', paddingTop: 34, gap: 14 }}>
                <div style={{ font: `700 24px ${FONT.body}`, color: C.app.text }}>노트북에 연결</div>
                <div style={{ font: `400 17px ${FONT.body}`, color: C.app.dim }}>수신 기기 화면에 뜬 코드 6자리</div>
                <div style={{ marginTop: 10 }}><PinBoxes digits={CODE.slice(0, typedN)} active={Math.min(typedN, 5)} scale={1.5} /></div>
                <div style={{ font: `600 15px ${FONT.mono}`, color: C.app.faint, marginTop: 6 }}>192.168.0.24 · 45654</div>
              </div>
            )}
          </AppWindow>
        </AbsoluteFill>
        <AbsoluteFill style={{ transformOrigin: `${RECV.x + RECV.w}px ${RECV.y + RECV.h / 2}px`, transform: `translateX(${60 * split}px) scale(${scale})` }}>
          <AppWindow {...RECV} tab={0} title="Snapfield · 수신 기기">
            <div style={{ position: 'absolute', left: 0, right: 0, top: 0, height: 150, padding: '26px 30px', background: connected ? 'linear-gradient(120deg, #16204A, #0A0A11 75%)' : 'linear-gradient(240deg, #2C2013, #0A0A11 75%)' }}>
              <div style={{ font: `600 18px ${FONT.body}`, color: connected ? C.blue : C.orange }}>수신 기기</div>
              <div style={{ font: `700 34px ${FONT.body}`, color: C.app.text, marginTop: 8 }}>{connected ? '조작 PC와 연결됨' : '연결을 기다리는 중'}</div>
            </div>
            <div style={{ position: 'absolute', left: 30, right: 30, top: 176 }}>
              <div style={{ font: `500 15px ${FONT.body}`, color: C.app.dim }}>IP</div>
              <div style={{ font: `600 28px ${FONT.mono}`, color: '#EBB257', marginTop: 4 }}>192.168.0.24</div>
              <div style={{ font: `500 15px ${FONT.body}`, color: C.app.dim, marginTop: 22 }}>연결 코드</div>
              <div style={{ font: `600 84px ${FONT.mono}`, color: C.green, letterSpacing: 6, marginTop: 2 }}>482 913</div>
              <div style={{ font: `400 16px ${FONT.body}`, color: C.app.faint, marginTop: 6 }}>조작 PC에서 이 코드를 입력하세요</div>
            </div>
          </AppWindow>
        </AbsoluteFill>
        {split > 0 && (
          <div style={{ position: 'absolute', left: TUNNEL.x0, top: TUNNEL.y - 46, width: tw, height: 92, borderRadius: 46, background: 'rgba(255,255,255,0.04)', border: `1.5px solid ${alpha(C.green, 0.55)}`, overflow: 'hidden' }}>
            {[0, 1, 2, 3].map(k => <div key={`r${k}`} style={{ position: 'absolute', left: 20 + (((f - beats[2]) / 50 + k / 4) % 1) * (TUNNEL.x1 - TUNNEL.x0 - 80), top: 14, width: 30, height: 26, borderRadius: 7, background: C.blue }} />)}
            {[0, 1, 2, 3].map(k => <div key={`l${k}`} style={{ position: 'absolute', left: TUNNEL.x1 - TUNNEL.x0 - 60 - (((f - beats[2]) / 60 + k / 4) % 1) * (TUNNEL.x1 - TUNNEL.x0 - 80), top: 52, width: 30, height: 26, borderRadius: 7, background: C.orange }} />)}
          </div>
        )}
        {lock > 0 && (
          <>
            <div style={{ position: 'absolute', left: MID - 66, top: TUNNEL.y - 66, width: 132, height: 132, borderRadius: 66, display: 'flex', alignItems: 'center', justifyContent: 'center', background: '#FFFFFF', boxShadow: `0 0 0 6px ${alpha(C.green, 0.6)}, 0 0 40px ${alpha(C.green, 0.5)}`, opacity: Math.min(1, lock), transform: `scale(${lerp(0.6, 1, lock)})` }}>
              <Lock size={64} color={C.ink} />
            </div>
            <div style={{ position: 'absolute', left: MID - 280, width: 560, top: TUNNEL.y + 86, textAlign: 'center', opacity: Math.min(1, lock) }}>
              <div style={{ font: `600 28px ${FONT.mono}`, color: C.app.text }}>ECDH · AES-256-GCM</div>
              <div style={{ font: `500 20px ${FONT.body}`, color: C.app.dim, marginTop: 6 }}>모든 입력과 클립보드를 종단 간 암호화</div>
            </div>
          </>
        )}
        {cloud > 0 && (
          <div style={{ position: 'absolute', left: MID - 120, top: 330, width: 240, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 8, opacity: Math.min(1, cloud), transform: `translateY(${(1 - Math.min(1, cloud)) * 14}px)` }}>
            <Cloud w={150} color={alpha(C.app.text, 0.55)} slash={C.red} />
            <div style={{ font: `600 22px ${FONT.body}`, color: '#F09A9A' }}>외부 서버 없음</div>
          </div>
        )}
        {lan > 0 && (
          <div style={{ position: 'absolute', left: MID - 170, width: 340, top: TUNNEL.y + 190, textAlign: 'center', opacity: Math.min(1, lan) }}>
            <span style={{ font: `600 22px ${FONT.body}`, color: C.app.text, background: 'rgba(255,255,255,0.06)', border: `1px solid ${C.app.line}`, borderRadius: 999, padding: '8px 20px' }}>같은 네트워크 안에서만</span>
          </div>
        )}
        {f >= A(0, 0.78) && f < click + 8 && <CursorArrow x={lerp(1020, btn[0], cp)} y={lerp(980, btn[1], cp)} size={40} />}
        <Toast title="노트북 연결됨" message="이제 커서를 밀면 노트북으로 넘어가요" p={toast} right={1920 - (CTRL.x + CTRL.w) + 24} bottom={1080 - (CTRL.y + CTRL.h) + 24} />
      </AbsoluteFill>
      <Headline tone="light" chip="연결 · 보안" lines={['코드 여섯 자리,', '서버 없이 암호화']} size={76} top={48} appear={6} />
    </AbsoluteFill>
  );
};

export const sfx7: SfxFn = (beats, lineFrames) => {
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  return [
    ...ROWS.map((_, i) => ({ frame: A(0, 0.14 + 0.2 * i) + 3, name: 'pop' as const, gain: 0.18 })),
    { frame: A(1, 0.04), name: 'click', gain: 0.26 },
    ...TYPE_AT.map(fr => ({ frame: A(1, fr), name: 'key' as const, gain: 0.22 })),
    { frame: A(1, 0.78), name: 'ding', gain: 0.2 },
    { frame: beats[2], name: 'whoosh', gain: 0.16 },
  ];
};
```

**File: `marketing/video/src/scenes/index.ts`**
```ts
import type React from 'react';
import type { SceneProps, SfxFn } from '../types.ts';
import { S1Problem, sfx1 } from './S1Problem.tsx';
import { S2Pixel, sfx2 } from './S2Pixel.tsx';
import { S3Plane, sfx3 } from './S3Plane.tsx';
import { S4Devices, sfx4 } from './S4Devices.tsx';
import { S5Input, sfx5 } from './S5Input.tsx';
import { S6Canvas, sfx6 } from './S6Canvas.tsx';
import { S7Connect, sfx7 } from './S7Connect.tsx';

export const SCENES: Record<number, React.FC<SceneProps>> = { 1: S1Problem, 2: S2Pixel, 3: S3Plane, 4: S4Devices, 5: S5Input, 6: S6Canvas, 7: S7Connect };
export const SFX: Record<number, SfxFn> = { 1: sfx1, 2: sfx2, 3: sfx3, 4: sfx4, 5: sfx5, 6: sfx6, 7: sfx7 };
```

- [ ] **Step 2: Render and inspect**

Run: `node scripts/stills.mjs Scene7`
Expected: two dark windows under the light headline — the controller's "기기 추가" list filling with three ● 온라인 rows while the receiver shows `192.168.0.24` and the green `482 913`; the cursor clicks the 노트북 row, the sheet slides up and the six boxes fill 4-8-2-9-1-3 with the blue highlight advancing; the sheet closes, the row turns "연결됨", the receiver banner turns blue, the toast appears; then both windows shrink apart around a tunnel with blue/orange packets, the lock badge and "ECDH · AES-256-GCM", the slashed cloud "외부 서버 없음" above and "같은 네트워크 안에서만" below.

- [ ] **Step 3: Commit**

```bash
git add src/scenes
git commit -m "feat(video): scene 7 — discovery, six-digit code, end-to-end encryption

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 15: Scene 8 — call to action

**Files:**
- Create: `marketing/video/src/scenes/S8Cta.tsx`
- Modify: `marketing/video/src/scenes/index.ts` (register 8)

**Interfaces:**
- Produces: `S8Cta`, `sfx8`.

- [ ] **Step 1: Write the scene**

**File: `marketing/video/src/scenes/S8Cta.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { Lockup } from '../components/Logo.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { Streak } from '../components/iso/primitives.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { CROSS_Z, DEVICES, screenLeft, screenRight } from '../components/iso/devices.tsx';
import { crossLegs, pulse, tourAt } from '../components/iso/tour.ts';
import { CAM } from '../cams.ts';
import { at, easeBack, lerp, linear, prog } from '../anim.ts';
import { C, FONT } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

const PLATFORMS: [string, string][] = [['Windows', C.blue], ['Android', C.green], ['Linux', C.orange]];
const rise = (p: number): React.CSSProperties => ({ opacity: Math.min(1, p), transform: `translateY(${(1 - Math.min(1, p)) * 16}px) scale(${lerp(0.9, 1, p)})` });

export const S8Cta: React.FC<SceneProps> = ({ beats, lineFrames, frames }) => {
  const f = useCurrentFrame();
  const cam = { ...CAM.isoCta, zoom: lerp(0.5, 0.56, prog(f, 0, frames, linear)) };
  const legs = crossLegs(['linux', 'main', 'laptop', 'tablet', 'phone'], 6, at(beats, lineFrames, 1, 0.6));
  const cur = tourAt(legs, f);
  const back = prog(f, beats[1] - 4, beats[1] + 12);
  const logo = prog(f, beats[1] - 2, beats[1] + 12, easeBack);
  const chips = prog(f, beats[1] + 10, beats[1] + 22, easeBack);
  const url = prog(f, beats[1] + 20, beats[1] + 32, easeBack);
  const end = prog(f, frames - 18, frames, linear);
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam} style={{ opacity: 1 - 0.6 * back, filter: `blur(${6 * back}px)` }}>
        <DeskWorld show={{ linux: 1 }} on={{ main: 1, laptop: 1, tablet: 1, phone: 1, linux: 1 }} screens={cur ? { [cur.dev]: <CursorArrow x={cur.u} y={cur.v} size={30} /> } : {}}>
          {legs.slice(0, -1).map((leg, i) => <Streak key={i} x0={screenRight(DEVICES[leg.dev])} x1={screenLeft(DEVICES[legs[i + 1].dev])} z={CROSS_Z} o={pulse(f, leg.b)} />)}
        </DeskWorld>
      </IsoStage>
      <Headline lines={['여러 기기를, 하나의 책상처럼']} size={104} align="center" top={116} appear={beats[0] + 2} hide={beats[1] - 6} />
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', flexDirection: 'column', gap: 34, paddingBottom: 90 }}>
        <div style={rise(logo)}><Lockup icon={150} text={112} /></div>
        <div style={{ display: 'flex', gap: 14, ...rise(chips) }}>
          {PLATFORMS.map(([t, c]) => (
            <div key={t} style={{ display: 'flex', alignItems: 'center', gap: 10, font: `600 28px ${FONT.body}`, color: C.ink, background: '#FFFFFF', border: `1.5px solid ${C.deskEdge}`, borderRadius: 999, padding: '10px 24px' }}>
              <span style={{ width: 12, height: 12, borderRadius: 6, background: c }} />
              {t}
            </div>
          ))}
        </div>
        <div style={{ font: `600 34px ${FONT.mono}`, color: '#FFFFFF', background: C.ink, borderRadius: 999, padding: '14px 34px', ...rise(url) }}>github.com/Q07K/Snapfield</div>
      </AbsoluteFill>
      <AbsoluteFill style={{ background: C.bgTop, opacity: end }} />
    </AbsoluteFill>
  );
};

export const sfx8: SfxFn = beats => [
  { frame: beats[1] - 6, name: 'whoosh', gain: 0.2 },
  { frame: beats[1] + 8, name: 'ding', gain: 0.2 },
];
```

**File: `marketing/video/src/scenes/index.ts`**
```ts
import type React from 'react';
import type { SceneProps, SfxFn } from '../types.ts';
import { S1Problem, sfx1 } from './S1Problem.tsx';
import { S2Pixel, sfx2 } from './S2Pixel.tsx';
import { S3Plane, sfx3 } from './S3Plane.tsx';
import { S4Devices, sfx4 } from './S4Devices.tsx';
import { S5Input, sfx5 } from './S5Input.tsx';
import { S6Canvas, sfx6 } from './S6Canvas.tsx';
import { S7Connect, sfx7 } from './S7Connect.tsx';
import { S8Cta, sfx8 } from './S8Cta.tsx';

export const SCENES: Record<number, React.FC<SceneProps>> = { 1: S1Problem, 2: S2Pixel, 3: S3Plane, 4: S4Devices, 5: S5Input, 6: S6Canvas, 7: S7Connect, 8: S8Cta };
export const SFX: Record<number, SfxFn> = { 1: sfx1, 2: sfx2, 3: sfx3, 4: sfx4, 5: sfx5, 6: sfx6, 7: sfx7, 8: sfx8 };
```

- [ ] **Step 2: Render and inspect**

Run: `node scripts/stills.mjs Scene8`
Expected: the full desk with all five screens glowing and the cursor gliding across; the centered headline; then the desk blurs and dims behind the Stack lockup, three platform chips and the dark `github.com/Q07K/Snapfield` pill; the last frames fade to the light background.

- [ ] **Step 3: Commit**

```bash
git add src/scenes
git commit -m "feat(video): scene 8 — call to action

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 16: Promo composition with narration, music, SFX and captions

**Files:**
- Create: `marketing/video/src/Promo.tsx`
- Modify: `marketing/video/src/Root.tsx` (add Promo)

**Interfaces:**
- Consumes: `TIMELINE`, `NARRATION` (Task 9), `SCENES`, `SFX` (Task 15), `absoluteCues` (Task 4), `mergeRanges`, `duckGain`, `db` (Task 5), audio files (Tasks 6–8).
- Produces: composition `Promo` (1920×1080, `TIMELINE.total` frames).

- [ ] **Step 1: Write the composition**

**File: `marketing/video/src/Promo.tsx`**
```tsx
import React from 'react';
import { AbsoluteFill, Audio, Sequence, staticFile, useCurrentFrame } from 'remotion';
import { NARRATION, TIMELINE } from './data.ts';
import { SCENES, SFX } from './scenes/index.ts';
import { Captions } from './components/Captions.tsx';
import { absoluteCues } from './captions.ts';
import { db, duckGain, mergeRanges, type Range } from './mix.ts';
import { C } from './theme.ts';

/** The incoming scene fades in over the outgoing one, which stays opaque underneath. */
const FadeIn: React.FC<{ frames: number; children: React.ReactNode }> = ({ frames, children }) => {
  const f = useCurrentFrame();
  return <AbsoluteFill style={{ opacity: frames <= 0 ? 1 : Math.min(1, f / frames) }}>{children}</AbsoluteFill>;
};

export const Promo: React.FC = () => {
  const { scenes, lines, total, fps } = TIMELINE;
  const overlap = Math.round(NARRATION.timing.overlap * fps);
  const speech = mergeRanges(lines.map((l): Range => [l.from, l.from + l.frames]), fps);
  const duck = { base: db(-10), duck: db(-22), ramp: Math.round(0.25 * fps), total, fadeIn: fps, fadeOut: Math.round(2.5 * fps) };
  const cues = absoluteCues(TIMELINE);
  const sfx = scenes.flatMap(s => (SFX[s.id] ? SFX[s.id](s.beats, s.lineFrames) : []).map(c => ({ ...c, frame: s.from + c.frame })));
  return (
    <AbsoluteFill style={{ background: C.bgTop }}>
      {scenes.map((s, i) => {
        const Scene = SCENES[s.id];
        return (
          <Sequence key={s.id} from={s.from} durationInFrames={s.frames} name={`Scene ${s.id}`}>
            <FadeIn frames={i === 0 ? 0 : overlap}><Scene beats={s.beats} lineFrames={s.lineFrames} frames={s.frames} /></FadeIn>
          </Sequence>
        );
      })}
      <Captions cues={cues} />
      <Audio src={staticFile('audio/bgm.mp3')} volume={f => duckGain(f, speech, duck)} />
      {lines.map(l => (
        <Sequence key={l.id} from={l.from} durationInFrames={l.frames + 6} name={`VO ${l.id}`}><Audio src={staticFile(l.file)} /></Sequence>
      ))}
      {sfx.map((c, i) => (
        <Sequence key={`${c.name}-${i}`} from={Math.max(0, c.frame)} durationInFrames={45} name={`SFX ${c.name}`}><Audio src={staticFile(`audio/sfx/${c.name}.wav`)} volume={c.gain ?? 0.25} /></Sequence>
      ))}
    </AbsoluteFill>
  );
};
```

**File: `marketing/video/src/Root.tsx`**
```tsx
import React from 'react';
import { Composition } from 'remotion';
import './fonts.ts';
import { Lab } from './Lab.tsx';
import { Promo } from './Promo.tsx';
import { TIMELINE } from './data.ts';
import { SCENES } from './scenes/index.ts';

export const Root: React.FC = () => (
  <>
    <Composition id="Promo" component={Promo} width={1920} height={1080} fps={TIMELINE.fps} durationInFrames={TIMELINE.total} />
    {TIMELINE.scenes.filter(s => SCENES[s.id]).map(s => (
      <Composition key={s.id} id={`Scene${s.id}`} component={SCENES[s.id]} width={1920} height={1080} fps={TIMELINE.fps} durationInFrames={s.frames} defaultProps={{ beats: s.beats, lineFrames: s.lineFrames, frames: s.frames }} />
    ))}
    <Composition id="Lab" component={Lab} width={1920} height={1080} fps={30} durationInFrames={90} />
  </>
);
```

- [ ] **Step 2: Render timeline stills across the whole video**

Run: `node scripts/stills.mjs Promo`
Expected: 12 evenly spaced frames in `out/stills/Promo-sheet.png`, one or two per scene, each with the right caption for that moment and no half-faded or empty frames. Also render the eight cross-fade midpoints (`scene.from + 7` for scenes 2–8, from `node scripts/timeline.mjs`) and confirm each transition blends the two scenes cleanly.

- [ ] **Step 3: Run the test suite again**

Run: `npm test`
Expected: `# pass 30`, `# fail 0`.

- [ ] **Step 4: Commit**

```bash
git add src/Promo.tsx src/Root.tsx
git commit -m "feat(video): full promo composition with ducked music, SFX and captions

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

### Task 17: Final render, verification and delivery

**Files:**
- Create: `marketing/video/scripts/render.mjs`, `marketing/video/scripts/check-vo.mjs`
- Generates (git-ignored): `marketing/video/out/snapfield-promo.mp4`, `marketing/video/out/snapfield-promo.srt`

**Interfaces:**
- Consumes: `buildTimeline`, `absoluteCues`, `toSrt`, `similarity`, `run`, `duration`, `loudness`, `generate`, `textOf`.

- [ ] **Step 1: Write the render script**

**File: `marketing/video/scripts/render.mjs`**
```js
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
```

**File: `marketing/video/scripts/check-vo.mjs`**
```js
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
```

- [ ] **Step 2: Render**

Run: `node scripts/render.mjs`
Expected: progress lines to `render 100%`, then a probe showing `h264 1920x1080 30/1`, `aac`, duration ≈ timeline seconds, and `loudness -14.x LUFS, true peak ≤ -1.0 dBTP`.

- [ ] **Step 3: Verify the output**

1. Loudness is −14 ± 1 LUFS and true peak ≤ −1.0 dBTP (from the log).
2. `ffprobe` duration equals the timeline within 0.1 s.
3. Extract 16 frames across the video and view the contact sheet:
   ```bash
   ffmpeg -hide_banner -loglevel error -y -i out/snapfield-promo.mp4 -vf "fps=16/$(ffprobe -v error -show_entries format=duration -of csv=p=0 out/snapfield-promo.mp4),scale=480:270,tile=4x4" -frames:v 1 out/final-sheet.png
   ```
   Every tile shows a finished frame with its caption; no fallback-font boxes.
4. The narration is intelligible over the music: `node scripts/check-vo.mjs 3b && node scripts/check-vo.mjs 7c` — both print `sim≥0.900` and exit 0.
5. `out/snapfield-promo.srt` has one cue per caption part, in order, starting ≈ 1.6 s.

- [ ] **Step 4: Deliver**

Send `out/snapfield-promo.mp4` and `out/snapfield-promo.srt` to the user, report duration, loudness and the chosen music candidate, and offer the other music candidates plus Remotion Studio (`npm run studio`) for revisions.

- [ ] **Step 5: Commit**

```bash
git add scripts/render.mjs scripts/check-vo.mjs
git commit -m "feat(video): render script with two-pass loudness normalization and SRT

Co-Authored-By: Claude Opus 5.5 <noreply@anthropic.com>"
```

---

## Execution notes (2026-09-28)

Deviations made while executing, all verified with stills or logs:

- **Narration verifier** — `gemini-3.5-flash` misheard 1c ("잡아야" → "줘야") three times, so the primary transcriber is the dedicated ASR model `gemini-3.5-transcribe` (answer in `audioTranscription.text`). The bar is 0.95, and a take below it passes only if a second, independent transcription (`gemini-3.1-pro-preview`) clears it: 3b had silently dropped "모든" (both models agreed → regenerated), 6b's "놓는" was one model mishearing (second opinion 1.000 → kept). The duration guard caught the TTS reading the director's notes aloud twice (2b, 3c) and regenerated them. Code blocks in Task 6 are updated to match.
- **Music** — Lyria occasionally answers `STOP` with no parts; `music.mjs` retries per candidate and uses `allSettled` (Task 8 block updated). Screening picked **m1** (acoustic indie pop): the only candidate both models rated vocals-free with low clash.
- **Length** — speech 88.4 s, timeline 106.9 s (3207 frames); no timing changes needed.
- **Cameras** — iso views zoomed in (`isoAll`/`isoCta` 0.6, `isoWide` 0.66, `isoEnter` 0.54), `frontPair` 1.35 (pixel-jump close-up), `frontAll` 1.0 (dimension labels legible); desk depth 560; iso cursors 44 px.
- **Screens** — `Device` draws faint desktop furniture (windows / app tiles) so idle screens read as live.
- **Scene 1** — resting glow 0.75. **Scene 3** — grid alpha 0.16 / 0.32.
- **Scene 4** — OS chips are flat screen-space labels positioned with `project()` (the standing chips were slanted and illegible); tablet and phone share one chip; hub lines 9 px at 0.8 alpha.
- **Scene 6** — the lifted card's `zIndex` hid the cursor and the seam markers: cursor `zIndex 50`, markers `zIndex 3`, at least two markers with an opacity floor (a single marker blinked out); preset menu 330 px, no wrap.
- **Scenes 6–7** — content fades out before the cross-fade (scene 7 finishes by `frames − 15`) and scene 7's windows/headline enter after it, so dark-UI transitions dip through the background instead of stacking text.
- **Scene 8** — zoom 0.58 → 0.66.
