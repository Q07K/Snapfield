import type { Cam } from './project.ts';

// Named camera states; scenes blend between them with mixCam.
export const CAM = {
  isoEnter: { cx: 1000, cy: 760, fx: 345, fy: 80, zoom: 0.54, tilt: 57, spin: -34 },
  isoWide: { cx: 1000, cy: 640, fx: 345, fy: 80, zoom: 0.66, tilt: 57, spin: -34 },
  frontPair: { cx: 960, cy: 960, fx: 166, fy: 0, zoom: 1.35, tilt: 88, spin: 0 },
  frontAll: { cx: 960, cy: 880, fx: 345, fy: 0, zoom: 0.85, tilt: 88, spin: 0 },
  isoAll: { cx: 990, cy: 610, fx: 70, fy: 60, zoom: 0.6, tilt: 57, spin: -34 },
  isoPhone: { cx: 900, cy: 600, fx: 600, fy: 150, zoom: 0.78, tilt: 57, spin: -34 },
  isoPair: { cx: 900, cy: 640, fx: 200, fy: 100, zoom: 0.75, tilt: 57, spin: -34 },
  intoMain: { cx: 960, cy: 1350, fx: 0, fy: 0, zoom: 3.6, tilt: 89.5, spin: 0 },
  isoCta: { cx: 990, cy: 610, fx: 70, fy: 60, zoom: 0.6, tilt: 57, spin: -34 },
} satisfies Record<string, Cam>;
