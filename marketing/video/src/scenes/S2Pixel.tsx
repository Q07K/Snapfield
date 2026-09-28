import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { PlaneLayer } from '../components/iso/primitives.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { CROSS_Z, DEVICES, K, panelPx, screenLeft, screenPx, topZ, yAt } from '../components/iso/devices.tsx';
import { CAM } from '../cams.ts';
import { mixCam } from '../project.ts';
import { at, easeInOut, lerp, prog } from '../anim.ts';
import { C, FONT } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

const main = DEVICES.main, lap = DEVICES.laptop;
const [mw, mh] = screenPx(main);
const [lw, lh] = screenPx(lap);
const vMain = yAt(main, CROSS_Z);
// A pixel-based tool keeps the cursor's relative row: 80 % down the monitor becomes 80 % down the laptop.
const vWrong = (vMain / mh) * lh;
const zWrong = topZ(lap) - vWrong;
export const DELTA_MM = Math.round((CROSS_Z - zWrong) / K);

const X0 = main.x, X1 = lap.x + panelPx(lap)[0], Z1 = topZ(main) + 60;
const u = (x: number) => x - X0, v = (z: number) => Z1 - z;

export const S2Pixel: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = mixCam(CAM.isoWide, CAM.frontPair, prog(f, 0, 40, easeInOut));
  const m0 = A(1, 0.02), m1 = A(1, 0.42), jump = A(1, 0.47);
  const p = prog(f, m0, m1, easeInOut);
  const onMain = f < jump;
  const err = prog(f, jump, jump + 10);
  const flash = f >= jump && f < jump + 24 && Math.floor((f - jump) / 6) % 2 === 0;
  const xJump = screenLeft(lap) + 14;
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam}>
        <DeskWorld glow={{ laptop: flash ? C.red : C.orange }} on={{ main: 0.9, laptop: 0.9, tablet: 0.45, phone: 0.45 }} extraGear={{ o: 1, z: 0 }}
          screens={{
            main: onMain && f >= m0 - 8 ? <CursorArrow x={lerp(170, mw - 2, p)} y={lerp(110, vMain, p)} size={36} opacity={prog(f, m0 - 8, m0)} /> : null,
            laptop: onMain ? null : <CursorArrow x={26} y={vWrong} size={36} />,
          }}>
          <PlaneLayer x0={X0} x1={X1} z0={0} z1={Z1} opacity={err}>
            <svg width={X1 - X0} height={Z1} style={{ position: 'absolute', overflow: 'visible' }}>
              <line x1={u(screenLeft(main))} x2={u(screenLeft(lap) + lw)} y1={v(CROSS_Z)} y2={v(CROSS_Z)} stroke={C.inkFaint} strokeWidth={3} strokeDasharray="10 9" />
              <line x1={u(xJump)} x2={u(xJump)} y1={v(CROSS_Z)} y2={v(zWrong) - 6} stroke={C.red} strokeWidth={5} strokeDasharray="12 8" />
              <path d={`M${u(xJump) - 12} ${v(zWrong) - 22} L${u(xJump)} ${v(zWrong) - 6} L${u(xJump) + 12} ${v(zWrong) - 22}`} fill="none" stroke={C.red} strokeWidth={5} strokeLinecap="round" strokeLinejoin="round" />
              <circle cx={u(screenLeft(lap) + 26) + 8} cy={v(zWrong) + 14} r={30} fill="none" stroke={C.red} strokeWidth={4} />
              <g transform={`translate(${u(xJump) + 40}, ${v((CROSS_Z + zWrong) / 2)})`}>
                <rect x={0} y={-26} width={200} height={52} rx={26} fill="#FFFFFF" stroke={C.red} strokeWidth={3} />
                <text x={100} y={10} textAnchor="middle" style={{ font: `600 28px ${FONT.mono}` }} fill={C.red}>{`Δ ${DELTA_MM} mm`}</text>
              </g>
            </svg>
          </PlaneLayer>
        </DeskWorld>
      </IsoStage>
      <Headline chip="픽셀 기준 도구" lines={['픽셀로 이으면,', '경계에서 튄다']} appear={beats[0] + 4} />
    </AbsoluteFill>
  );
};

export const sfx2: SfxFn = (beats, lineFrames) => [
  { frame: 2, name: 'whoosh', gain: 0.16 },
  { frame: at(beats, lineFrames, 1, 0.47), name: 'err', gain: 0.3 },
];
