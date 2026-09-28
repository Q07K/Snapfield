import type React from 'react';
import type { SceneProps, SfxFn } from '../types.ts';

export const SCENES: Record<number, React.FC<SceneProps>> = {};
export const SFX: Record<number, SfxFn> = {};
