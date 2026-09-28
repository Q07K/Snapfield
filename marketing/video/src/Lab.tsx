import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from './components/Backdrop.tsx';
import { Headline } from './components/Headline.tsx';
import { Captions } from './components/Captions.tsx';
import { IsoStage } from './components/iso/IsoStage.tsx';
import { DeskWorld } from './components/iso/DeskWorld.tsx';
import { Streak } from './components/iso/primitives.tsx';
import { CursorArrow } from './components/iso/Cursor.tsx';
import { CROSS_Z, DEVICES, screenLeft, screenRight } from './components/iso/devices.tsx';
import { crossLegs, pulse, tourAt } from './components/iso/tour.ts';
import { CAM } from './cams.ts';

/** Check sheet for the shared world: frames 0–44 iso camera, 45–89 frontal. */
export const Lab: React.FC = () => {
  const f = useCurrentFrame();
  const legs = crossLegs(['linux', 'main', 'laptop', 'tablet', 'phone'], 0, 44);
  const cur = tourAt(legs, f % 45);
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={f < 45 ? CAM.isoAll : CAM.frontAll}>
        <DeskWorld show={{ linux: 1 }} extraGear={{ o: 1, z: 0 }} screens={cur ? { [cur.dev]: <CursorArrow x={cur.u} y={cur.v} size={44} /> } : {}}>
          {legs.slice(0, -1).map((leg, i) => (
            <Streak key={i} x0={screenRight(DEVICES[leg.dev])} x1={screenLeft(DEVICES[legs[i + 1].dev])} z={CROSS_Z} o={Math.max(0.5, pulse(f % 45, leg.b))} />
          ))}
        </DeskWorld>
      </IsoStage>
      <Headline chip="Lab" lines={['책상 위 모든 화면을,', '하나로']} appear={-20} />
      <Captions cues={[{ text: '자막 미리보기: Snapfield는 화면을 실제 크기로 다뤄요.', start: 0, end: 3 }]} />
    </AbsoluteFill>
  );
};
