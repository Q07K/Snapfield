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
