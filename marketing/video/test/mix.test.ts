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
