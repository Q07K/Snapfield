import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { AppWindow, PresetButton, PresetMenu, StatusBar, Toast } from '../components/ui/AppWindow.tsx';
import { CanvasCard, SeamArrows, type CardKind } from '../components/ui/CanvasCard.tsx';
import { CAM } from '../cams.ts';
import { mixCam } from '../project.ts';
import { at, easeInOut, lerp, prog } from '../anim.ts';
import { C } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

type Id = 'linux' | 'main' | 'laptop' | 'tablet' | 'phone';
const ORDER: Id[] = ['linux', 'main', 'laptop', 'tablet', 'phone'];
// Card sizes at 0.55 canvas px per mm, like the app's calibration canvas.
const SIZE: Record<Id, [number, number]> = { linux: [292, 164], main: [329, 185], laptop: [166, 104], tablet: [130, 81], phone: [35, 78] };
const KIND: Record<Id, CardKind> = { linux: 'monitor', main: 'monitor', laptop: 'laptop', tablet: 'handheld', phone: 'handheld' };
const LABEL: Record<Id, string> = { linux: '리눅스 · 24"', main: '이 PC · 27"', laptop: '노트북 · 14"', tablet: '태블릿', phone: '폰' };
const OFFICE: Record<Id, [number, number]> = { linux: [250, 222], main: [560, 200], laptop: [893, 317], tablet: [1080, 322], phone: [1226, 322] };
const HOME: Record<Id, [number, number]> = { linux: [196, 150], main: [520, 300], laptop: [182, 420], tablet: [862, 330], phone: [1010, 360] };
const LAPTOP_START: [number, number] = [1010, 520];
const WIN = { x: 160, y: 176, w: 1600, h: 800 };
const CANVAS: [number, number] = [WIN.x, WIN.y + 108];
const PRESET: [number, number] = [WIN.x + WIN.w - 20 - 66, WIN.y + 44 + 32];
const MENU = { x: WIN.x + WIN.w - 20 - 330, y: WIN.y + 108 + 4, w: 330 };
const HOME_ITEM: [number, number] = [MENU.x + 70, MENU.y + 6 + 44 + 22];

export const S6Canvas: React.FC<SceneProps> = ({ beats, lineFrames, frames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = mixCam(CAM.isoPair, CAM.intoMain, prog(f, 0, 32, easeInOut));
  const ui = prog(f, 26, 40);
  const grab = A(0, 0.14), drop = beats[1] - 2;
  const dragP = prog(f, grab + 4, drop, easeInOut);
  const lap: [number, number] = [lerp(LAPTOP_START[0], OFFICE.laptop[0], dragP), lerp(LAPTOP_START[1], OFFICE.laptop[1], dragP)];
  const dragging = f >= grab && f < drop;
  const mainRight = OFFICE.main[0] + SIZE.main[0];
  const seam = f < drop ? (dragging && Math.abs(lap[0] - (mainRight + 4)) < 70 ? 1 : 0) : 1 - prog(f, drop + 36, drop + 44);
  const saved = prog(f, A(1, 0.18), A(1, 0.18) + 10) * (1 - prog(f, beats[2] + 10, beats[2] + 18));
  const menuOpen = f >= A(2, 0.17) && f < A(2, 0.5);
  const homeP = prog(f, A(2, 0.52), A(2, 0.8), easeInOut);
  const applied = prog(f, A(2, 0.8), A(2, 0.8) + 10);
  const pos = (id: Id): [number, number] => {
    const from = id === 'laptop' ? lap : OFFICE[id];
    return [lerp(from[0], HOME[id][0], homeP), lerp(from[1], HOME[id][1], homeP)];
  };
  const lapCentre = (): [number, number] => { const [x, y] = pos('laptop'); return [CANVAS[0] + x + SIZE.laptop[0] / 2, CANVAS[1] + y + SIZE.laptop[1] / 2]; };
  const go = (a: [number, number], b: [number, number], p: number): [number, number] => [lerp(a[0], b[0], p), lerp(a[1], b[1], p)];
  const cursor: [number, number] =
    f < grab ? go([1300, 860], lapCentre(), prog(f, A(0, 0.02), grab, easeInOut))
      : f < beats[2] ? lapCentre()
        : f < A(2, 0.3) ? go(lapCentre(), PRESET, prog(f, beats[2], A(2, 0.14), easeInOut))
          : go(PRESET, HOME_ITEM, prog(f, A(2, 0.3), A(2, 0.42), easeInOut));
  return (
    <AbsoluteFill>
      <Backdrop tone="dark" />
      {ui < 1 && (
        <AbsoluteFill style={{ opacity: 1 - ui }}>
          <Backdrop />
          <IsoStage cam={cam}><DeskWorld screenBg={{ main: C.app.bg }} on={{ main: 1 }} /></IsoStage>
        </AbsoluteFill>
      )}
      <AbsoluteFill style={{ opacity: ui * (1 - prog(f, frames - 16, frames - 2)), transform: `scale(${lerp(0.97, 1, ui)})` }}>
        <AppWindow {...WIN} tab={1} right={<PresetButton active={menuOpen} />}>
          <div style={{ position: 'absolute', inset: 0, background: `linear-gradient(180deg, ${C.app.canvasTop}, ${C.app.bg})` }} />
          {ORDER.map(id => { const [x, y] = pos(id); return <CanvasCard key={id} x={x} y={y} w={SIZE[id][0]} h={SIZE[id][1]} kind={KIND[id]} remote={id !== 'main'} label={LABEL[id]} lifted={id === 'laptop' && dragging ? 1 : 0} />; })}
          <SeamArrows x={mainRight + 2} y0={Math.max(OFFICE.main[1], lap[1])} y1={Math.min(OFFICE.main[1] + SIZE.main[1], lap[1] + SIZE.laptop[1])} f={f} o={seam * (1 - homeP)} />
          <StatusBar text={seam > 0 ? '초록 화살표 = 커서가 건너는 구간' : '드래그하면 통과 구간 표시'} />
          <Toast title="배치 저장됨" message="연결에 바로 반영됐어요" p={saved} />
          <Toast title="프리셋 ‘집’ 적용" message="모든 기기 배치를 한 번에 바꿨어요" p={applied} />
        </AppWindow>
        {menuOpen && <PresetMenu x={MENU.x} y={MENU.y} w={MENU.w} p={prog(f, A(2, 0.17), A(2, 0.17) + 6)} hover={f >= A(2, 0.4) ? 1 : -1} />}
        <CursorArrow x={cursor[0]} y={cursor[1]} size={40} />
      </AbsoluteFill>
      <Headline tone="light" lines={['끌어다 놓으면, 그 자리가 경계']} size={70} top={72} appear={34} hide={frames - 16} />
    </AbsoluteFill>
  );
};

export const sfx6: SfxFn = (beats, lineFrames) => {
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  return [
    { frame: 0, name: 'whoosh', gain: 0.2 },
    { frame: A(0, 0.14), name: 'click', gain: 0.26 },
    { frame: beats[1] - 2, name: 'click', gain: 0.26 },
    { frame: A(1, 0.18), name: 'ding', gain: 0.16 },
    { frame: A(2, 0.16), name: 'click', gain: 0.24 },
    { frame: A(2, 0.5), name: 'click', gain: 0.24 },
    { frame: A(2, 0.8), name: 'ding', gain: 0.16 },
  ];
};
