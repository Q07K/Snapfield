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
