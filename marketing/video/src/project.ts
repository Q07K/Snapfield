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
