import React from 'react';
import { Composition } from 'remotion';
import './fonts.ts';
import { Lab } from './Lab.tsx';
import { Promo } from './Promo.tsx';
import { TIMELINE } from './data.ts';
import { SCENES } from './scenes/index.ts';

export const Root: React.FC = () => (
  <>
    <Composition id="Promo" component={Promo} width={1920} height={1080} fps={TIMELINE.fps} durationInFrames={TIMELINE.total} />
    {TIMELINE.scenes.filter(s => SCENES[s.id]).map(s => (
      <Composition key={s.id} id={`Scene${s.id}`} component={SCENES[s.id]} width={1920} height={1080} fps={TIMELINE.fps} durationInFrames={s.frames} defaultProps={{ beats: s.beats, lineFrames: s.lineFrames, frames: s.frames }} />
    ))}
    <Composition id="Lab" component={Lab} width={1920} height={1080} fps={30} durationInFrames={90} />
  </>
);
