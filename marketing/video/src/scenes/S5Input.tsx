import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { Flyer, Keys } from '../components/Overlay.tsx';
import { Swap } from '../components/Icons.tsx';
import { IsoStage } from '../components/iso/IsoStage.tsx';
import { DeskWorld } from '../components/iso/DeskWorld.tsx';
import { Streak } from '../components/iso/primitives.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { FileGlyph, FileIcon, PhotoTile } from '../components/iso/ScreenBits.tsx';
import { CROSS_Z, DEVICES, centerX, screenLeft, screenRight, topZ, type DeviceId } from '../components/iso/devices.tsx';
import { crossLegs, pulse, tourAt } from '../components/iso/tour.ts';
import { CAM } from '../cams.ts';
import { mixCam, project } from '../project.ts';
import { at, easeBack, easeInOut, easeOut, lerp, prog } from '../anim.ts';
import { C, FONT, alpha } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

// Dubeolsik composition of "사진 보낼게요", one entry per keystroke (finals migrate as in the app's IME).
const TYPED = ['ㅅ', '사', '샂', '사지', '사진', '사진 ', '사진 ㅂ', '사진 보', '사진 본', '사진 보내', '사진 보낼', '사진 보낽', '사진 보낼게', '사진 보낼겡', '사진 보낼게요'];
// Desk-keyboard key per step: T K W L S space Q H S O F R P D Y.
const KEYSEQ = [19, 36, 16, 37, 30, 48, 15, 34, 30, 23, 32, 18, 24, 31, 20];
const typeAt = (k: number) => 0.02 + (0.42 * k) / (TYPED.length - 1);
const CALLOUT: [number, number] = [1330, 170];

const Bubble: React.FC<{ side: 'left' | 'right'; children: React.ReactNode }> = ({ side, children }) => (
  <div style={{ alignSelf: side === 'left' ? 'flex-start' : 'flex-end', font: `500 24px ${FONT.body}`, color: side === 'left' ? C.ink : '#FFFFFF', background: side === 'left' ? '#E6EAF2' : C.blue, padding: '12px 18px', borderRadius: side === 'left' ? '20px 20px 20px 6px' : '20px 20px 6px 20px' }}>{children}</div>
);

/** Magnified phone chat, so the Hangul typing on the tiny phone is readable. */
const ChatCallout: React.FC<{ p: number; typed: string; caret: boolean; sent: boolean; image: number }> = ({ p, typed, caret, sent, image }) => {
  if (p <= 0) return null;
  return (
    <div style={{ position: 'absolute', left: CALLOUT[0], top: CALLOUT[1], width: 430, height: 700, opacity: Math.min(1, p), transform: `translateY(${(1 - p) * 30}px)` }}>
      <div style={{ position: 'absolute', inset: 0, borderRadius: 46, background: C.bezel, boxShadow: `0 0 0 3px ${alpha(C.green, 0.9)}, 0 0 36px ${alpha(C.green, 0.45)}, 0 30px 60px rgba(40,52,90,0.25)` }} />
      <div style={{ position: 'absolute', inset: 12, borderRadius: 36, overflow: 'hidden', background: '#F4F6FB' }}>
        <div style={{ height: 78, display: 'flex', alignItems: 'flex-end', padding: '0 26px 14px', font: `700 24px ${FONT.body}`, color: C.ink, background: '#FFFFFF', borderBottom: '1px solid #E3E8F2' }}>민지</div>
        <div style={{ padding: 22, display: 'flex', flexDirection: 'column', gap: 14 }}>
          <Bubble side="left">어제 찍은 사진 있어?</Bubble>
          {sent && <Bubble side="right">사진 보낼게요</Bubble>}
          {image > 0 && (
            <div style={{ alignSelf: 'flex-end', position: 'relative', width: 230, height: 150, borderRadius: '18px 18px 6px 18px', overflow: 'hidden', opacity: Math.min(1, image), transform: `scale(${lerp(0.85, 1, image)})`, transformOrigin: '100% 100%' }}>
              <PhotoTile x={0} y={0} w={230} h={150} />
            </div>
          )}
        </div>
        <div style={{ position: 'absolute', left: 16, right: 16, bottom: 18, height: 64, borderRadius: 32, background: '#FFFFFF', boxShadow: 'inset 0 0 0 1.5px #D9DFEA', display: 'flex', alignItems: 'center', padding: '0 12px 0 24px', gap: 10 }}>
          <div style={{ flex: 1, font: `500 28px ${FONT.body}`, color: C.ink, whiteSpace: 'pre', overflow: 'hidden' }}>
            {typed}
            <span style={{ display: 'inline-block', width: 3, height: 30, marginLeft: 2, verticalAlign: -5, background: caret ? C.blue : 'transparent' }} />
          </div>
          <div style={{ width: 44, height: 44, borderRadius: 22, background: C.blue }} />
        </div>
      </div>
    </div>
  );
};

export const S5Input: React.FC<SceneProps> = ({ beats, lineFrames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const cam = f < beats[2] ? mixCam(CAM.isoAll, CAM.isoPhone, prog(f, 0, 30, easeInOut)) : mixCam(CAM.isoPhone, CAM.isoPair, prog(f, beats[2], A(2, 0.25), easeInOut));
  const legs = crossLegs(['main', 'laptop', 'tablet', 'phone'], A(0, 0.05), A(0, 0.85));
  const cur = tourAt(legs, f);
  const keyGlow = prog(f, A(0, 0.3), A(0, 0.6)) * (1 - prog(f, beats[2], beats[2] + 10));
  const typedN = TYPED.filter((_, k) => f >= A(1, typeAt(k))).length;
  const pressed = typedN > 0 && f - A(1, typeAt(typedN - 1)) < 4 ? [KEYSEQ[typedN - 1]] : [];
  const sentAt = A(1, 0.48);
  const callout = prog(f, beats[1] - 8, beats[1] + 6, easeOut) * (1 - prog(f, beats[2] - 4, beats[2] + 8));
  const copyAt = A(1, 0.52), flyA = A(1, 0.56), flyB = A(1, 0.76);
  const photoSel = prog(f, copyAt - 4, copyAt + 4) * (1 - prog(f, flyB, flyB + 10));
  const both = prog(f, A(1, 0.84), A(1, 0.84) + 10, easeBack) * (1 - prog(f, beats[2] - 4, beats[2] + 8));
  const fileA = A(2, 0.22), fileB = A(2, 0.56);
  const landed = prog(f, fileB, fileB + 10, easeBack);
  const main = DEVICES.main, lap = DEVICES.laptop, phone = DEVICES.phone;
  const photoPt = project(cam, screenLeft(main) + 160, 0, topZ(main) - 125);
  const filePt = project(cam, screenLeft(main) + 412, 0, topZ(main) - 66);
  const lapPt = project(cam, screenLeft(lap) + 70, 0, topZ(lap) - 62);
  const phonePt = project(cam, centerX(phone), 0, topZ(phone) - 60);
  const cursorOn = (id: DeviceId) => (cur && cur.dev === id ? <CursorArrow x={cur.u} y={cur.v} size={44} /> : null);
  return (
    <AbsoluteFill>
      <Backdrop />
      <IsoStage cam={cam}>
        <DeskWorld on={{ main: 1, laptop: 0.9, tablet: 0.7, phone: 1 }} keyGlow={keyGlow} pressed={pressed}
          screens={{
            main: <><PhotoTile x={60} y={60} w={200} h={130} selected={photoSel} /><FileIcon x={360} y={30} label="기획안.pdf" selected={prog(f, A(2, 0.05), A(2, 0.05) + 6)} />{cursorOn('main')}</>,
            laptop: <>{landed > 0 && <div style={{ position: 'absolute', inset: 0, opacity: Math.min(1, landed), transform: `scale(${lerp(0.6, 1, landed)})`, transformOrigin: '60px 50px' }}><FileIcon x={20} y={16} label="기획안.pdf" /></div>}{cursorOn('laptop')}</>,
            tablet: cursorOn('tablet'),
            phone: cursorOn('phone'),
          }}>
          {legs.slice(0, -1).map((leg, i) => <Streak key={i} x0={screenRight(DEVICES[leg.dev])} x1={screenLeft(DEVICES[legs[i + 1].dev])} z={CROSS_Z} o={pulse(f, leg.b)} />)}
        </DeskWorld>
      </IsoStage>
      {callout > 0 && (
        <svg width={1920} height={1080} style={{ position: 'absolute', left: 0, top: 0, opacity: Math.min(1, callout) }}>
          <line x1={phonePt[0] + 24} y1={phonePt[1]} x2={CALLOUT[0]} y2={CALLOUT[1] + 330} stroke={alpha(C.green, 0.85)} strokeWidth={3} strokeDasharray="8 8" />
        </svg>
      )}
      <ChatCallout p={callout} typed={f < sentAt ? TYPED[typedN - 1] ?? '' : ''} caret={Math.floor(f / 15) % 2 === 0} sent={f >= sentAt} image={prog(f, flyB, flyB + 10, easeBack)} />
      <Keys keys={['Ctrl', 'C']} x={photoPt[0] - 70} y={photoPt[1] - 120} p={prog(f, copyAt - 2, copyAt + 8, easeBack) * (1 - prog(f, flyA + 6, flyA + 14))} />
      <Flyer from={photoPt} to={[CALLOUT[0] + 300, CALLOUT[1] + 420]} p={prog(f, flyA, flyB, easeInOut)}>
        <div style={{ position: 'relative', width: 150, height: 98, borderRadius: 10, overflow: 'hidden', boxShadow: '0 0 0 3px #FFFFFF' }}><PhotoTile x={0} y={0} w={150} h={98} /></div>
      </Flyer>
      {both > 0 && (
        <div style={{ position: 'absolute', left: CALLOUT[0] + 40, top: CALLOUT[1] + 720, display: 'flex', alignItems: 'center', gap: 10, opacity: Math.min(1, both), transform: `translateY(${(1 - Math.min(1, both)) * 12}px)`, font: `600 24px ${FONT.body}`, color: C.ink, background: '#FFFFFF', border: `1.5px solid ${C.deskEdge}`, borderRadius: 999, padding: '8px 20px' }}>
          <Swap size={26} />텍스트 · 이미지 양방향
        </div>
      )}
      <Flyer from={filePt} to={lapPt} p={prog(f, fileA, fileB, easeInOut)} arc={140}><FileGlyph size={72} /></Flyer>
      <Headline chip="입력 · 클립보드" lines={['키보드도, 클립보드도', '따라온다']} appear={beats[0] + 4} />
    </AbsoluteFill>
  );
};

export const sfx5: SfxFn = (beats, lineFrames) => {
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  return [
    ...TYPED.map((_, k) => ({ frame: A(1, typeAt(k)), name: 'key' as const, gain: 0.2 })),
    { frame: A(1, 0.52), name: 'click', gain: 0.24 },
    { frame: A(1, 0.56), name: 'whoosh', gain: 0.18 },
    { frame: A(1, 0.76), name: 'pop', gain: 0.24 },
    { frame: A(2, 0.22), name: 'whoosh', gain: 0.18 },
    { frame: A(2, 0.56), name: 'pop', gain: 0.24 },
  ];
};
