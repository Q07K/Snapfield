import React from 'react';
import { AbsoluteFill, Audio, Sequence, staticFile, useCurrentFrame } from 'remotion';
import { NARRATION, TIMELINE } from './data.ts';
import { SCENES, SFX } from './scenes/index.ts';
import { Captions } from './components/Captions.tsx';
import { absoluteCues } from './captions.ts';
import { db, duckGain, mergeRanges, type Range } from './mix.ts';
import { C } from './theme.ts';

/** The incoming scene fades in over the outgoing one, which stays opaque underneath. */
const FadeIn: React.FC<{ frames: number; children: React.ReactNode }> = ({ frames, children }) => {
  const f = useCurrentFrame();
  return <AbsoluteFill style={{ opacity: frames <= 0 ? 1 : Math.min(1, f / frames) }}>{children}</AbsoluteFill>;
};

export const Promo: React.FC = () => {
  const { scenes, lines, total, fps } = TIMELINE;
  const overlap = Math.round(NARRATION.timing.overlap * fps);
  const speech = mergeRanges(lines.map((l): Range => [l.from, l.from + l.frames]), fps);
  const duck = { base: db(-10), duck: db(-22), ramp: Math.round(0.25 * fps), total, fadeIn: fps, fadeOut: Math.round(2.5 * fps) };
  const cues = absoluteCues(TIMELINE);
  const sfx = scenes.flatMap(s => (SFX[s.id] ? SFX[s.id](s.beats, s.lineFrames) : []).map(c => ({ ...c, frame: s.from + c.frame })));
  return (
    <AbsoluteFill style={{ background: C.bgTop }}>
      {scenes.map((s, i) => {
        const Scene = SCENES[s.id];
        return (
          <Sequence key={s.id} from={s.from} durationInFrames={s.frames} name={`Scene ${s.id}`}>
            <FadeIn frames={i === 0 ? 0 : overlap}><Scene beats={s.beats} lineFrames={s.lineFrames} frames={s.frames} /></FadeIn>
          </Sequence>
        );
      })}
      <Captions cues={cues} />
      <Audio src={staticFile('audio/bgm.mp3')} volume={f => duckGain(f, speech, duck)} />
      {lines.map(l => (
        <Sequence key={l.id} from={l.from} durationInFrames={l.frames + 6} name={`VO ${l.id}`}><Audio src={staticFile(l.file)} /></Sequence>
      ))}
      {sfx.map((c, i) => (
        <Sequence key={`${c.name}-${i}`} from={Math.max(0, c.frame)} durationInFrames={45} name={`SFX ${c.name}`}><Audio src={staticFile(`audio/sfx/${c.name}.wav`)} volume={c.gain ?? 0.25} /></Sequence>
      ))}
    </AbsoluteFill>
  );
};
