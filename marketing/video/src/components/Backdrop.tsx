import React from 'react';
import { AbsoluteFill } from 'remotion';
import { C, alpha } from '../theme.ts';

/** Scene background: the light desk-room gradient, or the app's dark Aurora ground. */
export const Backdrop: React.FC<{ tone?: 'light' | 'dark' }> = ({ tone = 'light' }) => (
  <AbsoluteFill
    style={{
      background: tone === 'light'
        ? `linear-gradient(180deg, ${C.bgTop} 0%, ${C.bgBottom} 100%)`
        : `radial-gradient(1200px 700px at 25% 20%, ${alpha(C.blue, 0.1)}, transparent 70%), radial-gradient(900px 600px at 85% 85%, ${alpha(C.orange, 0.08)}, transparent 70%), ${C.app.bg}`,
    }}
  />
);
