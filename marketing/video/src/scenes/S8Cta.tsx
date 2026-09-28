import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { Lockup } from '../components/Logo.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { Streak } from '../components/iso/primitives.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { CROSS_Z, DEVICES, screenLeft, screenRight } from '../components/iso/devices.tsx';
import { crossLegs, pulse, tourAt } from '../components/iso/tour.ts';
import { CAM } from '../cams.ts';
import { at, easeBack, lerp, linear, prog } from '../anim.ts';
import { C, FONT } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

const PLATFORMS: [string, string][] = [['Windows', C.blue], ['Android', C.green], ['Linux', C.orange]];
const rise = (p: number): React.CSSProperties => ({ opacity: Math.min(1, p), transform: `translateY(${(1 - Math.min(1, p)) * 16}px) scale(${lerp(0.9, 1, p)})` });

export const S8Cta: React.FC<SceneProps> = ({ beats, lineFrames, frames }) => {
  const f = useCurrentFrame();
  const cam = { ...CAM.isoCta, zoom: lerp(0.58, 0.66, prog(f, 0, frames, linear)) };
  const legs = crossLegs(['linux', 'main', 'laptop', 'tablet', 'phone'], 6, at(beats, lineFrames, 1, 0.6));
  const cur = tourAt(legs, f);
  const back = prog(f, beats[1] - 4, beats[1] + 12);
  const logo = prog(f, beats[1] - 2, beats[1] + 12, easeBack);
  const chips = prog(f, beats[1] + 10, beats[1] + 22, easeBack);
  const url = prog(f, beats[1] + 20, beats[1] + 32, easeBack);
  const end = prog(f, frames - 18, frames, linear);
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam} style={{ opacity: 1 - 0.6 * back, filter: `blur(${6 * back}px)` }}>
        <DeskWorld show={{ linux: 1 }} on={{ main: 1, laptop: 1, tablet: 1, phone: 1, linux: 1 }} screens={cur ? { [cur.dev]: <CursorArrow x={cur.u} y={cur.v} size={44} /> } : {}}>
          {legs.slice(0, -1).map((leg, i) => <Streak key={i} x0={screenRight(DEVICES[leg.dev])} x1={screenLeft(DEVICES[legs[i + 1].dev])} z={CROSS_Z} o={pulse(f, leg.b)} />)}
        </DeskWorld>
      </IsoStage>
      <Headline lines={['여러 기기를, 하나의 책상처럼']} size={104} align="center" top={116} appear={beats[0] + 2} hide={beats[1] - 6} />
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', flexDirection: 'column', gap: 34, paddingBottom: 90 }}>
        <div style={rise(logo)}><Lockup icon={150} text={112} /></div>
        <div style={{ display: 'flex', gap: 14, ...rise(chips) }}>
          {PLATFORMS.map(([t, c]) => (
            <div key={t} style={{ display: 'flex', alignItems: 'center', gap: 10, font: `600 28px ${FONT.body}`, color: C.ink, background: '#FFFFFF', border: `1.5px solid ${C.deskEdge}`, borderRadius: 999, padding: '10px 24px' }}>
              <span style={{ width: 12, height: 12, borderRadius: 6, background: c }} />
              {t}
            </div>
          ))}
        </div>
        <div style={{ font: `600 34px ${FONT.mono}`, color: '#FFFFFF', background: C.ink, borderRadius: 999, padding: '14px 34px', ...rise(url) }}>github.com/Q07K/Snapfield</div>
      </AbsoluteFill>
      <AbsoluteFill style={{ background: C.bgTop, opacity: end }} />
    </AbsoluteFill>
  );
};

export const sfx8: SfxFn = beats => [
  { frame: beats[1] - 6, name: 'whoosh', gain: 0.2 },
  { frame: beats[1] + 8, name: 'ding', gain: 0.2 },
];
