import type React from 'react';
import type { SceneProps, SfxFn } from '../types.ts';
import { S1Problem, sfx1 } from './S1Problem.tsx';
import { S2Pixel, sfx2 } from './S2Pixel.tsx';

export const SCENES: Record<number, React.FC<SceneProps>> = { 1: S1Problem, 2: S2Pixel };
export const SFX: Record<number, SfxFn> = { 1: sfx1, 2: sfx2 };
