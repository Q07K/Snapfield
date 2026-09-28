import React from 'react';
import { C, alpha } from '../../theme.ts';
import { Flat, Panel } from './primitives.tsx';

/** World pixels per millimetre — every device shares it, so relative sizes are true to life. */
export const K = 0.92;
/** Height above the desk where the cursor crosses between screens; inside every screen's range. */
export const CROSS_Z = 130;

export type DeviceId = 'main' | 'laptop' | 'tablet' | 'phone' | 'linux';
export type DeviceKind = 'monitor' | 'laptop' | 'tablet' | 'phone';
export type DeviceSpec = { id: DeviceId; kind: DeviceKind; mm: [number, number]; bezel: number; radius: number; x: number; elev: number; glow: string; inch: string; name: string };

export const DEVICES: Record<DeviceId, DeviceSpec> = {
  main: { id: 'main', kind: 'monitor', mm: [597.7, 336.2], bezel: 10, radius: 14, x: -285, elev: 60, glow: C.blue, inch: '27"', name: '이 PC' },
  laptop: { id: 'laptop', kind: 'laptop', mm: [301.6, 188.5], bezel: 10, radius: 12, x: 321, elev: 0, glow: C.orange, inch: '14"', name: '노트북' },
  tablet: { id: 'tablet', kind: 'tablet', mm: [236.9, 148.1], bezel: 8, radius: 14, x: 648, elev: 24, glow: C.orange, inch: '11"', name: '태블릿' },
  phone: { id: 'phone', kind: 'phone', mm: [63.6, 141.3], bezel: 4, radius: 14, x: 908, elev: 20, glow: C.green, inch: '6.1"', name: '폰' },
  linux: { id: 'linux', kind: 'monitor', mm: [531.4, 298.9], bezel: 10, radius: 14, x: -834, elev: 52, glow: C.orange, inch: '24"', name: '리눅스' },
};

export const screenPx = (d: DeviceSpec): [number, number] => [d.mm[0] * K, d.mm[1] * K];
export const panelPx = (d: DeviceSpec): [number, number] => { const [w, h] = screenPx(d); return [w + 2 * d.bezel, h + 2 * d.bezel]; };
export const topZ = (d: DeviceSpec) => d.elev + d.bezel + screenPx(d)[1];
export const screenLeft = (d: DeviceSpec) => d.x + d.bezel;
export const screenRight = (d: DeviceSpec) => d.x + d.bezel + screenPx(d)[0];
export const centerX = (d: DeviceSpec) => d.x + panelPx(d)[0] / 2;
/** Screen-local y (px from the screen's top edge) of height z above the desk. */
export const yAt = (d: DeviceSpec, z: number) => topZ(d) - z;

type DeviceProps = { spec: DeviceSpec; rise?: number; on?: number; glow?: string; opacity?: number; screenBg?: string; children?: React.ReactNode };

const ghost = 'rgba(255,255,255,0.055)', ghostEdge = 'rgba(255,255,255,0.09)';
const win = (l: number, t: number, w: number, h: number): React.CSSProperties => ({ position: 'absolute', left: `${l}%`, top: `${t}%`, width: `${w}%`, height: `${h}%`, borderRadius: 4, background: ghost, boxShadow: `inset 0 0 0 1px ${ghostEdge}`, borderTop: `6px solid ${ghostEdge}` });

/** Faint desktop furniture so idle screens read as live screens (windows on computers, app tiles on handhelds). */
const ScreenDecor: React.FC<{ kind: DeviceKind }> = ({ kind }) => {
  if (kind === 'monitor' || kind === 'laptop') {
    return (
      <>
        <div style={{ position: 'absolute', left: 0, right: 0, top: 0, height: '4%', background: ghost }} />
        <div style={win(6, 14, 42, 50)} />
        <div style={win(54, 26, 38, 56)} />
      </>
    );
  }
  const cols = kind === 'tablet' ? 5 : 3, rows = kind === 'tablet' ? 3 : 5;
  return (
    <div style={{ position: 'absolute', inset: '10% 10% 16% 10%', display: 'grid', gridTemplateColumns: `repeat(${cols}, 1fr)`, gridTemplateRows: `repeat(${rows}, 1fr)`, gap: kind === 'tablet' ? 12 : 5 }}>
      {Array.from({ length: cols * rows }, (_, i) => <div key={i} style={{ borderRadius: kind === 'tablet' ? 8 : 3, background: ghost, boxShadow: `inset 0 0 0 1px ${ghostEdge}` }} />)}
    </div>
  );
};

/** One device with its stand/deck/dock and a glowing screen; children render in screen-local px. */
export const Device: React.FC<DeviceProps> = ({ spec, rise = 1, on = 1, glow, opacity = 1, screenBg, children }) => {
  const [pw, ph] = panelPx(spec);
  const g = glow ?? spec.glow;
  const r = Math.min(1, Math.max(0, rise));
  const cx = centerX(spec);
  return (
    <>
      <Flat x={cx - pw * 0.45} y={-70} w={pw * 0.9} h={150} z={0.5} style={{ opacity: 0.9 * r * opacity, borderRadius: '50%', background: 'radial-gradient(closest-side, rgba(30,38,70,0.22), rgba(30,38,70,0))' }} />
      {spec.kind === 'monitor' && (
        <>
          <Flat x={cx - 100} y={-46} w={200} h={70} z={1} style={{ opacity, borderRadius: 18, background: C.metalLight, boxShadow: `inset 0 0 0 1.5px ${C.metalDark}` }} />
          <Panel x={cx - 22} y={-10} w={44} h={spec.elev + 14} rise={rise} style={{ opacity, borderRadius: 6, background: C.metal }} />
        </>
      )}
      {spec.kind === 'laptop' && (
        <Flat x={spec.x - 10} y={2} w={pw + 20} h={200} z={1} style={{ opacity, borderRadius: 12, background: '#EDF0F6', boxShadow: `inset 0 0 0 1.5px ${C.metalLight}` }}>
          <div style={{ position: 'absolute', left: 22, right: 22, top: 18, height: 104, borderRadius: 6, background: 'repeating-linear-gradient(90deg, #DCE2EC 0 20px, #E7EBF2 20px 24px)' }} />
          <div style={{ position: 'absolute', left: '34%', width: '32%', top: 134, height: 52, borderRadius: 8, background: '#E2E7F0', boxShadow: `inset 0 0 0 1px ${C.metalLight}` }} />
        </Flat>
      )}
      {(spec.kind === 'tablet' || spec.kind === 'phone') && (
        <>
          <Flat x={spec.x - 8} y={-44} w={pw + 16} h={48} z={1} style={{ opacity, borderRadius: 10, background: C.metalLight }} />
          <Panel x={spec.x - 8} y={6} w={pw + 16} h={spec.elev + 4} rise={rise} style={{ opacity, borderRadius: 4, background: C.metalDark }} />
        </>
      )}
      <Panel x={spec.x} y={0} w={pw} h={ph} elev={spec.elev * r} rise={rise} style={{ opacity, borderRadius: spec.radius, background: C.bezel, boxShadow: `inset 0 0 0 1px ${C.bezelEdge}` }}>
        <div style={{ position: 'absolute', inset: spec.bezel, borderRadius: Math.max(4, spec.radius - 6), overflow: 'hidden', background: screenBg ?? `linear-gradient(180deg, ${C.screenTop}, ${C.screenBottom})`, boxShadow: `0 0 0 2px ${alpha(g, 0.35 + 0.65 * on)}, 0 0 ${8 + 22 * on}px ${alpha(g, 0.25 + 0.6 * on)}` }}>
          <ScreenDecor kind={spec.kind} />
          {children}
        </div>
      </Panel>
    </>
  );
};
