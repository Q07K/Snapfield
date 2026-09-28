import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { Flat } from '../components/iso/primitives.tsx';
import type { DeviceId } from '../components/iso/devices.tsx';
import { CAM } from '../cams.ts';
import { mixCam } from '../project.ts';
import { at, easeBack, easeInOut, lerp, prog } from '../anim.ts';
import { C, alpha } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

// Devices rise as line 1 names them: 모니터에 / 노트북, / 태블릿, / 그리고 폰까지.
const RISE: [DeviceId, number][] = [['main', 0.0], ['laptop', 0.24], ['tablet', 0.47], ['phone', 0.74]];
// The mice the highlight ring hops between during line 3, and the device each one drives.
const MICE: { x: number; y: number; dev: DeviceId }[] = [{ x: 261, y: 200, dev: 'main' }, { x: 591, y: 272, dev: 'laptop' }, { x: 928, y: 193, dev: 'tablet' }];
const HOPS = [0.3, 0.55, 0.8];

export const S1Problem: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = mixCam(CAM.isoEnter, CAM.isoWide, prog(f, 0, 45, easeInOut));
  const rise: Partial<Record<DeviceId, number>> = {}, on: Partial<Record<DeviceId, number>> = {}, show: Partial<Record<DeviceId, number>> = {};
  for (const [id, fr] of RISE) {
    const t = A(0, fr);
    show[id] = prog(f, t - 14, t - 4);
    rise[id] = prog(f, t - 4, t + 16, easeBack);
    on[id] = 0.75 * prog(f, t + 8, t + 20);
  }
  const gear = { o: prog(f, beats[2], beats[2] + 5), z: lerp(90, 0, prog(f, beats[2], beats[2] + 14, easeBack)) };
  const hop = HOPS.map(fr => A(2, fr));
  const active = hop.filter(t => f >= t).length - 1;
  const mouse = active >= 0 ? MICE[active] : null;
  const ring = mouse ? prog(f, hop[active], hop[active] + 10, easeBack) : 0;
  if (mouse) on[mouse.dev] = 1;
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam}>
        <DeskWorld desk={prog(f, 0, 18)} rise={rise} on={on} show={show} mainGear={gear} extraGear={gear}>
          {mouse && (
            <Flat x={mouse.x - 64} y={mouse.y - 64} w={128} h={128} z={2} tf={`scale(${lerp(0.6, 1, ring)})`} style={{ opacity: Math.min(1, ring), borderRadius: '50%', border: `5px solid ${C.blue}`, boxShadow: `0 0 26px ${alpha(C.blue, 0.6)}` }} />
          )}
        </DeskWorld>
      </IsoStage>
      <Headline chip="책상 위 기기들" lines={['화면은 늘었는데,', '손은 하나']} appear={beats[1] - 6} />
    </AbsoluteFill>
  );
};

export const sfx1: SfxFn = (beats, lineFrames) => [
  { frame: 2, name: 'whoosh', gain: 0.16 },
  ...RISE.map(([, fr]) => ({ frame: at(beats, lineFrames, 0, fr) + 6, name: 'pop' as const, gain: 0.28 })),
  { frame: beats[2] + 9, name: 'click', gain: 0.3 },
  ...HOPS.map(fr => ({ frame: at(beats, lineFrames, 2, fr), name: 'click' as const, gain: 0.22 })),
];
