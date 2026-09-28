import React from 'react';
import { useCurrentFrame, useVideoConfig } from 'remotion';
import { activeCue } from '../captions.ts';
import type { Cue } from '../timeline.ts';
import { C, FONT } from '../theme.ts';

/** Burned-in caption pill at the bottom centre, driven by absolute cues. */
export const Captions: React.FC<{ cues: Cue[] }> = ({ cues }) => {
  const frame = useCurrentFrame();
  const { fps } = useVideoConfig();
  const t = frame / fps;
  const cue = activeCue(cues, t);
  if (!cue) return null;
  return (
    <div style={{ position: 'absolute', left: 0, right: 0, bottom: 56, display: 'flex', justifyContent: 'center', opacity: Math.min(1, (t - cue.start) / 0.12) }}>
      <div style={{ font: `500 38px ${FONT.body}`, color: C.ink, background: 'rgba(255,255,255,0.96)', padding: '10px 30px', borderRadius: 999, letterSpacing: '-0.01em', whiteSpace: 'nowrap', boxShadow: '0 10px 30px rgba(20,26,50,0.18)' }}>{cue.text}</div>
    </div>
  );
};
