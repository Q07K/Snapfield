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
