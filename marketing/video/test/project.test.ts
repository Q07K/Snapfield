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
