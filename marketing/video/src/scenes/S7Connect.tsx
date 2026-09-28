import React from 'react';
import { AbsoluteFill, useCurrentFrame } from 'remotion';
import { Backdrop } from '../components/Backdrop.tsx';
import { Headline } from '../components/Headline.tsx';
import { Cloud, Lock } from '../components/Icons.tsx';
import { CursorArrow } from '../components/iso/Cursor.tsx';
import { AppWindow, Toast } from '../components/ui/AppWindow.tsx';
import { PinBoxes } from '../components/ui/Pin.tsx';
import { at, easeBack, easeInOut, easeOut, lerp, prog } from '../anim.ts';
import { C, FONT, alpha } from '../theme.ts';
import type { SceneProps, SfxFn } from '../types.ts';

const ROWS = [
  { name: '리눅스 데스크톱', ip: '192.168.0.31' },
  { name: '태블릿', ip: '192.168.0.27' },
  { name: '노트북', ip: '192.168.0.24' },
];
const CODE = '482913';
const TYPE_AT = [0.18, 0.27, 0.36, 0.45, 0.54, 0.63];
const CTRL = { x: 120, y: 300, w: 880, h: 640 };
const RECV = { x: 1160, y: 340, w: 640, h: 560 };
const ROW_TOP = 70, ROW_H = 84;
// After the 7c split: controller scales 0.8 about its left edge and shifts −80; receiver about its right edge and shifts +60.
const TUNNEL = { x0: CTRL.x - 80 + CTRL.w * 0.8, x1: RECV.x + RECV.w + 60 - RECV.w * 0.8, y: 620 };
const MID = (TUNNEL.x0 + TUNNEL.x1) / 2;

const Row: React.FC<{ name: string; ip: string; p: number; connected: boolean }> = ({ name, ip, p, connected }) => (
  <div style={{ height: ROW_H - 12, marginBottom: 12, display: 'flex', alignItems: 'center', gap: 16, padding: '0 20px', borderRadius: 12, background: C.app.raised, border: `1px solid ${connected ? alpha(C.green, 0.6) : C.app.line}`, opacity: Math.min(1, p), transform: `translateY(${(1 - Math.min(1, p)) * 14}px)` }}>
    <div style={{ flex: 1 }}>
      <div style={{ font: `600 21px ${FONT.body}`, color: C.app.text }}>{name}</div>
      <div style={{ font: `600 15px ${FONT.mono}`, color: C.app.dim, marginTop: 2 }}>{ip}</div>
    </div>
    <div style={{ display: 'flex', alignItems: 'center', gap: 8, font: `500 16px ${FONT.body}`, color: C.green }}>
      <span style={{ width: 10, height: 10, borderRadius: 5, background: C.green }} />
      {connected ? '연결됨' : '온라인'}
    </div>
    <div style={{ width: 150, height: 42, borderRadius: 8, display: 'flex', alignItems: 'center', justifyContent: 'center', font: `500 17px ${FONT.body}`, color: connected ? C.app.dim : '#FFFFFF', background: connected ? 'transparent' : C.blue, border: `1px solid ${connected ? C.app.line : C.blue}` }}>{connected ? '조작 중' : '코드 입력'}</div>
  </div>
);

export const S7Connect: React.FC<SceneProps> = ({ beats, lineFrames, frames }) => {
  const f = useCurrentFrame();
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  const win = prog(f, 8, 22, easeOut);
  const rowP = ROWS.map((_, i) => prog(f, A(0, 0.14 + 0.2 * i), A(0, 0.14 + 0.2 * i) + 10, easeBack));
  const click = A(1, 0.04);
  const sheet = prog(f, click + 2, click + 12, easeOut) * (1 - prog(f, A(1, 0.72), A(1, 0.72) + 10));
  const typedN = TYPE_AT.filter(fr => f >= A(1, fr)).length;
  const connected = f >= A(1, 0.76);
  const toast = prog(f, A(1, 0.8), A(1, 0.8) + 10) * (1 - prog(f, beats[2] + 2, beats[2] + 10));
  const split = prog(f, beats[2], beats[2] + 22, easeInOut);
  const lock = prog(f, A(2, 0.06), A(2, 0.06) + 12, easeBack);
  const cloud = prog(f, A(2, 0.5), A(2, 0.5) + 12, easeBack);
  const lan = prog(f, A(2, 0.62), A(2, 0.62) + 12, easeBack);
  const btn: [number, number] = [CTRL.x + CTRL.w - 20 - 20 - 75, CTRL.y + 108 + ROW_TOP + 2 * ROW_H + (ROW_H - 12) / 2];
  const cp = prog(f, A(0, 0.8), click, easeInOut);
  const scale = lerp(1, 0.8, split);
  const tw = (TUNNEL.x1 - TUNNEL.x0) * split;
  return (
    <AbsoluteFill>
      <Backdrop tone="dark" />
      <AbsoluteFill style={{ opacity: win * (1 - prog(f, frames - 26, frames - 15)) }}>
        <AbsoluteFill style={{ transformOrigin: `${CTRL.x}px ${CTRL.y + CTRL.h / 2}px`, transform: `translateX(${-80 * split}px) scale(${scale})` }}>
          <AppWindow {...CTRL} tab={0}>
            <div style={{ position: 'absolute', left: 20, right: 20, top: 16, display: 'flex', alignItems: 'center', font: `600 18px ${FONT.body}`, color: C.app.text }}>
              기기 추가
              <span style={{ display: 'flex', alignItems: 'center', gap: 8, marginLeft: 16, font: `500 15px ${FONT.body}`, color: C.app.dim }}>
                <span style={{ width: 8, height: 8, borderRadius: 4, background: C.green, opacity: 0.4 + 0.6 * Math.abs(Math.sin(f / 9)) }} />
                같은 네트워크에서 찾는 중
              </span>
            </div>
            <div style={{ position: 'absolute', left: 20, right: 20, top: ROW_TOP }}>
              {ROWS.map((r, i) => <Row key={r.name} name={r.name} ip={r.ip} p={rowP[i]} connected={connected && i === 2} />)}
            </div>
            {sheet > 0 && (
              <div style={{ position: 'absolute', left: 0, right: 0, bottom: 0, height: 330, transform: `translateY(${(1 - sheet) * 330}px)`, background: C.app.panel, borderTop: `1px solid ${C.app.line}`, borderRadius: '18px 18px 0 0', boxShadow: '0 -20px 50px rgba(0,0,0,0.45)', display: 'flex', flexDirection: 'column', alignItems: 'center', paddingTop: 34, gap: 14 }}>
                <div style={{ font: `700 24px ${FONT.body}`, color: C.app.text }}>노트북에 연결</div>
                <div style={{ font: `400 17px ${FONT.body}`, color: C.app.dim }}>수신 기기 화면에 뜬 코드 6자리</div>
                <div style={{ marginTop: 10 }}><PinBoxes digits={CODE.slice(0, typedN)} active={Math.min(typedN, 5)} scale={1.5} /></div>
                <div style={{ font: `600 15px ${FONT.mono}`, color: C.app.faint, marginTop: 6 }}>192.168.0.24 · 45654</div>
              </div>
            )}
          </AppWindow>
        </AbsoluteFill>
        <AbsoluteFill style={{ transformOrigin: `${RECV.x + RECV.w}px ${RECV.y + RECV.h / 2}px`, transform: `translateX(${60 * split}px) scale(${scale})` }}>
          <AppWindow {...RECV} tab={0} title="Snapfield · 수신 기기">
            <div style={{ position: 'absolute', left: 0, right: 0, top: 0, height: 150, padding: '26px 30px', background: connected ? 'linear-gradient(120deg, #16204A, #0A0A11 75%)' : 'linear-gradient(240deg, #2C2013, #0A0A11 75%)' }}>
              <div style={{ font: `600 18px ${FONT.body}`, color: connected ? C.blue : C.orange }}>수신 기기</div>
              <div style={{ font: `700 34px ${FONT.body}`, color: C.app.text, marginTop: 8 }}>{connected ? '조작 PC와 연결됨' : '연결을 기다리는 중'}</div>
            </div>
            <div style={{ position: 'absolute', left: 30, right: 30, top: 176 }}>
              <div style={{ font: `500 15px ${FONT.body}`, color: C.app.dim }}>IP</div>
              <div style={{ font: `600 28px ${FONT.mono}`, color: '#EBB257', marginTop: 4 }}>192.168.0.24</div>
              <div style={{ font: `500 15px ${FONT.body}`, color: C.app.dim, marginTop: 22 }}>연결 코드</div>
              <div style={{ font: `600 84px ${FONT.mono}`, color: C.green, letterSpacing: 6, marginTop: 2 }}>482 913</div>
              <div style={{ font: `400 16px ${FONT.body}`, color: C.app.faint, marginTop: 6 }}>조작 PC에서 이 코드를 입력하세요</div>
            </div>
          </AppWindow>
        </AbsoluteFill>
        {split > 0 && (
          <div style={{ position: 'absolute', left: TUNNEL.x0, top: TUNNEL.y - 46, width: tw, height: 92, borderRadius: 46, background: 'rgba(255,255,255,0.04)', border: `1.5px solid ${alpha(C.green, 0.55)}`, overflow: 'hidden' }}>
            {[0, 1, 2, 3].map(k => <div key={`r${k}`} style={{ position: 'absolute', left: 20 + (((f - beats[2]) / 50 + k / 4) % 1) * (TUNNEL.x1 - TUNNEL.x0 - 80), top: 14, width: 30, height: 26, borderRadius: 7, background: C.blue }} />)}
            {[0, 1, 2, 3].map(k => <div key={`l${k}`} style={{ position: 'absolute', left: TUNNEL.x1 - TUNNEL.x0 - 60 - (((f - beats[2]) / 60 + k / 4) % 1) * (TUNNEL.x1 - TUNNEL.x0 - 80), top: 52, width: 30, height: 26, borderRadius: 7, background: C.orange }} />)}
          </div>
        )}
        {lock > 0 && (
          <>
            <div style={{ position: 'absolute', left: MID - 66, top: TUNNEL.y - 66, width: 132, height: 132, borderRadius: 66, display: 'flex', alignItems: 'center', justifyContent: 'center', background: '#FFFFFF', boxShadow: `0 0 0 6px ${alpha(C.green, 0.6)}, 0 0 40px ${alpha(C.green, 0.5)}`, opacity: Math.min(1, lock), transform: `scale(${lerp(0.6, 1, lock)})` }}>
              <Lock size={64} color={C.ink} />
            </div>
            <div style={{ position: 'absolute', left: MID - 280, width: 560, top: TUNNEL.y + 86, textAlign: 'center', opacity: Math.min(1, lock) }}>
              <div style={{ font: `600 28px ${FONT.mono}`, color: C.app.text }}>ECDH · AES-256-GCM</div>
              <div style={{ font: `500 20px ${FONT.body}`, color: C.app.dim, marginTop: 6 }}>모든 입력과 클립보드를 종단 간 암호화</div>
            </div>
          </>
        )}
        {cloud > 0 && (
          <div style={{ position: 'absolute', left: MID - 120, top: 330, width: 240, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: 8, opacity: Math.min(1, cloud), transform: `translateY(${(1 - Math.min(1, cloud)) * 14}px)` }}>
            <Cloud w={150} color={alpha(C.app.text, 0.55)} slash={C.red} />
            <div style={{ font: `600 22px ${FONT.body}`, color: '#F09A9A' }}>외부 서버 없음</div>
          </div>
        )}
        {lan > 0 && (
          <div style={{ position: 'absolute', left: MID - 170, width: 340, top: TUNNEL.y + 190, textAlign: 'center', opacity: Math.min(1, lan) }}>
            <span style={{ font: `600 22px ${FONT.body}`, color: C.app.text, background: 'rgba(255,255,255,0.06)', border: `1px solid ${C.app.line}`, borderRadius: 999, padding: '8px 20px' }}>같은 네트워크 안에서만</span>
          </div>
        )}
        {f >= A(0, 0.78) && f < click + 8 && <CursorArrow x={lerp(1020, btn[0], cp)} y={lerp(980, btn[1], cp)} size={40} />}
        <Toast title="노트북 연결됨" message="이제 커서를 밀면 노트북으로 넘어가요" p={toast} right={1920 - (CTRL.x + CTRL.w) + 24} bottom={1080 - (CTRL.y + CTRL.h) + 24} />
      </AbsoluteFill>
      <Headline tone="light" chip="연결 · 보안" lines={['코드 여섯 자리,', '서버 없이 암호화']} size={76} top={48} appear={18} hide={frames - 26} />
    </AbsoluteFill>
  );
};

export const sfx7: SfxFn = (beats, lineFrames) => {
  const A = (i: number, fr = 0) => at(beats, lineFrames, i, fr);
  return [
    ...ROWS.map((_, i) => ({ frame: A(0, 0.14 + 0.2 * i) + 3, name: 'pop' as const, gain: 0.18 })),
    { frame: A(1, 0.04), name: 'click', gain: 0.26 },
    ...TYPE_AT.map(fr => ({ frame: A(1, fr), name: 'key' as const, gain: 0.22 })),
    { frame: A(1, 0.78), name: 'ding', gain: 0.2 },
    { frame: beats[2], name: 'whoosh', gain: 0.16 },
  ];
};
