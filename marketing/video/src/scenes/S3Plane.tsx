import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { Lockup } from '../components/Logo.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { PlaneLayer, Streak } from '../components/iso/primitives.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { CROSS_Z, DEVICES, K, centerX, panelPx, screenLeft, screenRight, topZ, type DeviceId } from '../components/iso/devices.tsx';
import { crossLegs, pulse, tourAt } from '../components/iso/tour.ts';
import { CAM } from '../cams.ts';
import { mixCam } from '../project.ts';
import { at, easeBack, easeInOut, lerp, prog } from '../anim.ts';
import { C, FONT, alpha } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

const IDS: DeviceId[] = ['main', 'laptop', 'tablet', 'phone'];
const X0 = -330, X1 = 1180, Z1 = 470;
const u = (x: number) => x - X0, v = (z: number) => Z1 - z;
const GAP_MM = Math.round((DEVICES.tablet.x - (DEVICES.laptop.x + panelPx(DEVICES.laptop)[0])) / K);
const GRID = [0.16, 0.16, 0.32, 0.32].map((a, i) => `linear-gradient(${i % 2 ? '90deg, ' : ''}${alpha(C.blue, a)} ${i < 2 ? 1 : 1.5}px, transparent ${i < 2 ? 1 : 1.5}px)`).join(', ');
const GRID_SIZE = `${10 * K}px ${10 * K}px, ${10 * K}px ${10 * K}px, ${100 * K}px ${100 * K}px, ${100 * K}px ${100 * K}px`;

/** Real-size dimension label above a device (right of it for the narrow phone). */
const DimLabel: React.FC<{ id: DeviceId; p: number }> = ({ id, p }) => {
  const d = DEVICES[id];
  const [pw, ph] = panelPx(d);
  if (id === 'phone') {
    const x = u(d.x + pw + 18), top = v(topZ(d) + d.bezel), bottom = top + ph;
    return (
      <g opacity={Math.min(1, p)} transform={`translate(${(1 - p) * 12}, 0)`}>
        <path d={`M${x} ${top}V${bottom}M${x - 8} ${top}H${x + 8}M${x - 8} ${bottom}H${x + 8}`} stroke={C.inkDim} strokeWidth={2} fill="none" />
        <text x={x + 18} y={top + ph / 2 - 6} style={{ font: `600 26px ${FONT.mono}` }} fill={C.ink}>{d.inch}</text>
        <text x={x + 18} y={top + ph / 2 + 22} style={{ font: `600 19px ${FONT.mono}` }} fill={C.inkDim}>{`${d.mm[0]}×${d.mm[1]} mm`}</text>
      </g>
    );
  }
  const cx = u(centerX(d)), y = v(topZ(d) + d.bezel) - 16;
  return (
    <g opacity={Math.min(1, p)} transform={`translate(0, ${(1 - p) * 12})`}>
      <path d={`M${cx - pw / 2 + 6} ${y}H${cx + pw / 2 - 6}M${cx - pw / 2 + 6} ${y - 8}V${y + 8}M${cx + pw / 2 - 6} ${y - 8}V${y + 8}`} stroke={C.inkDim} strokeWidth={2} fill="none" />
      <text x={cx} y={y - 40} textAnchor="middle" style={{ font: `600 26px ${FONT.mono}` }} fill={C.ink}>{d.inch}</text>
      <text x={cx} y={y - 14} textAnchor="middle" style={{ font: `600 19px ${FONT.mono}` }} fill={C.inkDim}>{`${d.mm[0]}×${d.mm[1]} mm`}</text>
    </g>
  );
};

export const S3Plane: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = mixCam(CAM.frontPair, CAM.frontAll, prog(f, A(1, 0), A(1, 0.35), easeInOut));
  const logoIn = prog(f, beats[0] - 10, beats[0] + 8, easeBack);
  const logoOut = prog(f, beats[1] - 6, beats[1] + 8);
  const veil = Math.min(prog(f, beats[0] - 12, beats[0]), 1 - logoOut);
  const grid = prog(f, A(1, 0.2), A(1, 0.5));
  const labels = IDS.map((_, i) => prog(f, A(1, 0.45 + 0.09 * i), A(1, 0.45 + 0.09 * i) + 10, easeBack));
  const legs = crossLegs(IDS, A(2, 0.02), A(2, 0.9));
  const cur = tourAt(legs, f);
  const curX = cur ? screenLeft(DEVICES[cur.dev]) + cur.u : screenLeft(DEVICES.main);
  const same = prog(f, legs[1].a, legs[1].a + 10, easeBack);
  const gap = prog(f, legs[2].a - 4, legs[2].a + 8, easeBack);
  const seam1 = (DEVICES.main.x + panelPx(DEVICES.main)[0] + DEVICES.laptop.x) / 2;
  const seam2 = (DEVICES.laptop.x + panelPx(DEVICES.laptop)[0] + DEVICES.tablet.x) / 2;
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam}>
        <DeskWorld on={{ main: 0.9, laptop: 0.9, tablet: 0.9, phone: 0.9 }} extraGear={{ o: 1, z: 0 }} screens={cur ? { [cur.dev]: <CursorArrow x={cur.u} y={cur.v} size={32} /> } : {}}>
          <PlaneLayer x0={-980} x1={1140} z0={0} z1={540} dy={-5} opacity={grid}>
            <div style={{ position: 'absolute', inset: 0, borderRadius: 24, backgroundImage: GRID, backgroundSize: GRID_SIZE, maskImage: 'radial-gradient(closest-side, #000 55%, transparent 100%)' }} />
          </PlaneLayer>
          <PlaneLayer x0={X0} x1={X1} z0={0} z1={Z1}>
            <svg width={X1 - X0} height={Z1} style={{ position: 'absolute', overflow: 'visible' }}>
              {IDS.map((id, i) => <DimLabel key={id} id={id} p={labels[i]} />)}
              {cur && <line x1={u(screenLeft(DEVICES.main))} x2={u(curX)} y1={v(CROSS_Z)} y2={v(CROSS_Z)} stroke={C.green} strokeWidth={4} strokeLinecap="round" />}
              <g opacity={Math.min(1, same)} transform={`translate(${u(seam1)}, ${v(CROSS_Z) + 34})`}>
                <rect x={-72} y={0} width={144} height={40} rx={20} fill="#FFFFFF" stroke={C.green} strokeWidth={2} />
                <text y={28} textAnchor="middle" style={{ font: `600 22px ${FONT.body}` }} fill={C.ink}>같은 높이</text>
              </g>
              <g opacity={Math.min(1, gap)} transform={`translate(${u(seam2)}, ${v(CROSS_Z) + 34})`}>
                <path d="M-16 -14V0H16V-14" fill="none" stroke={C.green} strokeWidth={3} />
                <rect x={-86} y={10} width={172} height={40} rx={20} fill="#FFFFFF" stroke={C.green} strokeWidth={2} />
                <text y={38} textAnchor="middle" style={{ font: `600 21px ${FONT.body}` }} fill={C.ink}>{`간격 ${GAP_MM} mm`}</text>
              </g>
            </svg>
          </PlaneLayer>
          {legs.slice(0, -1).map((leg, i) => (
            <Streak key={i} x0={screenRight(DEVICES[leg.dev])} x1={screenLeft(DEVICES[legs[i + 1].dev])} z={CROSS_Z} o={pulse(f, leg.b)} />
          ))}
        </DeskWorld>
      </IsoStage>
      <AbsoluteFill style={{ background: C.bgTop, opacity: veil * 0.9 }} />
      <AbsoluteFill style={{ alignItems: 'center', justifyContent: 'center', opacity: Math.min(1, logoIn) * (1 - logoOut), transform: `scale(${lerp(0.85, 1, logoIn) - 0.06 * logoOut})` }}>
        <Lockup icon={200} text={128} />
      </AbsoluteFill>
      <Headline chip="Snapfield의 방식" lines={['실제 크기 그대로,', '하나의 평면']} appear={beats[1] + 6} />
    </AbsoluteFill>
  );
};

export const sfx3: SfxFn = (beats, lineFrames) => [
  { frame: beats[0] - 12, name: 'whoosh', gain: 0.2 },
  { frame: beats[0] + 2, name: 'ding', gain: 0.18 },
  ...[0, 1, 2, 3].map(i => ({ frame: at(beats, lineFrames, 1, 0.45 + 0.09 * i) + 4, name: 'pop' as const, gain: 0.16 })),
];
