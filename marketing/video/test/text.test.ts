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
