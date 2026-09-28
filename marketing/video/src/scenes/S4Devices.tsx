import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { Keys } from '../components/Overlay.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { Flat, Streak } from '../components/iso/primitives.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { CROSS_Z, DEVICES, centerX, screenLeft, screenRight, topZ, type DeviceId } from '../components/iso/devices.tsx';
import { crossLegs, pulse, tourAt } from '../components/iso/tour.ts';
import { CAM } from '../cams.ts';
import { mixCam, project, type Cam } from '../project.ts';
import { at, easeBack, easeInOut, lerp, prog } from '../anim.ts';
import { C, FONT, alpha } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

// Tablet and phone share one chip — side by side in the iso view their own chips would collide.
const CHIPS: { ids: DeviceId[]; text: string; dot: string; frac: number }[] = [
  { ids: ['main'], text: 'Windows · 조작 PC', dot: C.blue, frac: 0.02 },
  { ids: ['laptop'], text: 'Windows', dot: C.orange, frac: 0.08 },
  { ids: ['tablet', 'phone'], text: 'Android 태블릿 · 폰', dot: C.green, frac: 0.36 },
  { ids: ['linux'], text: 'Linux', dot: C.orange, frac: 0.68 },
];
const LINUX_RISE = 0.6;
const DX = 1010, DY = 170; // desk space → SVG space (the desk starts at x −1010, y −170)
const HUB_FROM: [number, number] = [0, 70];
const HUB_TO: [DeviceId, number, number][] = [
  ['linux', centerX(DEVICES.linux), 44],
  ['laptop', centerX(DEVICES.laptop), 214],
  ['tablet', centerX(DEVICES.tablet), 40],
  ['phone', centerX(DEVICES.phone), 40],
];
const bez = (a: [number, number], c: [number, number], b: [number, number], t: number): [number, number] => [
  (1 - t) ** 2 * a[0] + 2 * (1 - t) * t * c[0] + t * t * b[0],
  (1 - t) ** 2 * a[1] + 2 * (1 - t) * t * c[1] + t * t * b[1],
];

/** Flat OS chip pinned (via project) above the devices it names — stays upright and legible as the camera turns. */
const ScreenChip: React.FC<{ cam: Cam; ids: DeviceId[]; text: string; dot: string; p: number }> = ({ cam, ids, text, dot, p }) => {
  if (p <= 0) return null;
  const x = ids.reduce((s, id) => s + centerX(DEVICES[id]), 0) / ids.length;
  const z = Math.max(...ids.map(id => topZ(DEVICES[id]) + DEVICES[id].bezel)) + 34;
  const [sx, sy] = project(cam, x, 0, z);
  return (
    <div style={{ position: 'absolute', left: sx, top: sy, transform: `translate(-50%, -100%) scale(${lerp(0.7, 1, p)})`, transformOrigin: '50% 100%', opacity: Math.min(1, p), display: 'flex', alignItems: 'center', gap: 10, whiteSpace: 'nowrap', font: `600 26px ${FONT.body}`, color: C.ink, background: '#FFFFFF', borderRadius: 999, padding: '8px 20px', boxShadow: `0 0 0 1.5px ${C.deskEdge}, 0 10px 22px rgba(40,52,90,0.16)` }}>
      <span style={{ width: 13, height: 13, borderRadius: 7, background: dot }} />
      {text}
    </div>
  );
};

export const S4Devices: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = mixCam(CAM.frontAll, CAM.isoAll, prog(f, 0, 42, easeInOut));
  const declutter = prog(f, 6, 24);
  const lr = A(0, LINUX_RISE);
  const draw = prog(f, A(1, 0), A(1, 0.35), easeInOut);
  const legs = crossLegs(['linux', 'main', 'laptop', 'tablet', 'phone'], A(1, 0.45), A(1, 0.95));
  const cur = tourAt(legs, f);
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam}>
        <DeskWorld show={{ linux: prog(f, lr - 12, lr - 2) }} rise={{ linux: prog(f, lr, lr + 18, easeBack) }}
          on={{ main: 1, laptop: 0.9, tablet: 0.9, phone: 0.9, linux: 0.9 * prog(f, lr + 10, lr + 22) }}
          extraGear={{ o: 1 - declutter, z: -14 * declutter }}
          screens={cur ? { [cur.dev]: <CursorArrow x={cur.u} y={cur.v} size={44} /> } : {}}>
          <Flat x={-DX} y={-DY} w={2160} h={640} z={1.5}>
            <svg width={2160} height={640} style={{ position: 'absolute', overflow: 'visible' }}>
              {HUB_TO.map(([id, x, y]) => {
                const a: [number, number] = [HUB_FROM[0] + DX, HUB_FROM[1] + DY];
                const b: [number, number] = [x + DX, y + DY];
                const c: [number, number] = [(a[0] + b[0]) / 2, Math.max(a[1], b[1]) + 150];
                return (
                  <g key={id}>
                    <path d={`M${a[0]} ${a[1]} Q${c[0]} ${c[1]} ${b[0]} ${b[1]}`} fill="none" stroke={alpha(C.blue, 0.8)} strokeWidth={9} strokeLinecap="round" pathLength={1} strokeDasharray="1 1" strokeDashoffset={1 - draw} />
                    {draw >= 1 && [0, 1, 2].map(k => { const [px, py] = bez(a, c, b, ((f - A(1, 0.35)) / 40 + k / 3) % 1); return <circle key={k} cx={px} cy={py} r={12} fill={C.orange} />; })}
                  </g>
                );
              })}
              <circle cx={HUB_FROM[0] + DX} cy={HUB_FROM[1] + DY} r={14 * draw} fill={C.blue} />
            </svg>
          </Flat>
          {legs.slice(0, -1).map((leg, i) => <Streak key={i} x0={screenRight(DEVICES[leg.dev])} x1={screenLeft(DEVICES[legs[i + 1].dev])} z={CROSS_Z} o={pulse(f, leg.b)} />)}
        </DeskWorld>
      </IsoStage>
      {CHIPS.map(c => <ScreenChip key={c.text} cam={cam} ids={c.ids} text={c.text} dot={c.dot} p={prog(f, A(0, c.frac), A(0, c.frac) + 12, easeBack)} />)}
      <Headline chip="지원 기기" lines={['PC · 안드로이드 · 리눅스,', '한 평면에']} size={84} appear={beats[0] + 8} />
      <Keys keys={['Ctrl', 'Alt', '← →']} label="기기 전환" x={1300} y={112} p={prog(f, A(1, 0.58), A(1, 0.58) + 10, easeBack)} />
    </AbsoluteFill>
  );
};

export const sfx4: SfxFn = (beats, lineFrames) => [
  { frame: 2, name: 'whoosh', gain: 0.16 },
  { frame: at(beats, lineFrames, 0, LINUX_RISE) + 6, name: 'pop', gain: 0.28 },
  ...CHIPS.map(c => ({ frame: at(beats, lineFrames, 0, c.frac) + 3, name: 'click' as const, gain: 0.14 })),
  { frame: at(beats, lineFrames, 1, 0), name: 'whoosh', gain: 0.12 },
];
