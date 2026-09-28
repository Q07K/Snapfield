import React from 'react';
import { C, FONT, alpha } from '../../theme.ts';
import { StackMark } from '../Logo.tsx';
import { Check, ChevronDown } from '../Icons.tsx';

const TABS = ['연결', '모니터 배치', '설정'];

/** Snapfield main-window chrome: title bar, segmented tabs; children fill the area from top 108. */
export const AppWindow: React.FC<{ x: number; y: number; w: number; h: number; tab: number; title?: string; right?: React.ReactNode; children: React.ReactNode }> = ({ x, y, w, h, tab, title = 'Snapfield', right, children }) => (
  <div style={{ position: 'absolute', left: x, top: y, width: w, height: h, borderRadius: 14, overflow: 'hidden', background: C.app.bg, boxShadow: `0 0 0 1px ${C.app.line}, 0 40px 90px rgba(0,0,0,0.55)` }}>
    <div style={{ height: 44, display: 'flex', alignItems: 'center', gap: 10, padding: '0 16px', background: C.app.panel, borderBottom: `1px solid ${C.app.line}` }}>
      <StackMark size={22} />
      <span style={{ font: `500 16px ${FONT.body}`, color: C.app.text }}>{title}</span>
      <span style={{ font: `500 14px ${FONT.body}`, color: C.app.faint }}>v0.16.9</span>
      <span style={{ marginLeft: 'auto', display: 'flex', gap: 22 }}>{[0, 1, 2].map(i => <span key={i} style={{ width: 12, height: 12, borderRadius: 3, border: `1.5px solid ${C.app.faint}` }} />)}</span>
    </div>
    <div style={{ height: 64, display: 'flex', alignItems: 'center', padding: '0 20px' }}>
      {TABS.map((t, i) => (
        <div key={t} style={{ font: `500 17px ${FONT.body}`, padding: '9px 20px', marginLeft: i ? -1 : 0, color: i === tab ? '#FFFFFF' : C.app.text, background: i === tab ? C.blue : C.app.raised, border: `1px solid ${i === tab ? C.blue : C.app.line}`, borderRadius: i === 0 ? '8px 0 0 8px' : i === TABS.length - 1 ? '0 8px 8px 0' : 0 }}>{t}</div>
      ))}
      <div style={{ marginLeft: 'auto' }}>{right}</div>
    </div>
    <div style={{ position: 'absolute', left: 0, right: 0, top: 108, bottom: 0 }}>{children}</div>
  </div>
);

export const PresetButton: React.FC<{ active: boolean }> = ({ active }) => (
  <div style={{ width: 132, height: 40, display: 'flex', alignItems: 'center', justifyContent: 'center', gap: 8, borderRadius: 8, background: active ? alpha(C.blue, 0.22) : C.app.raised, border: `1px solid ${active ? C.blue : C.app.line}`, font: `500 17px ${FONT.body}`, color: C.app.text }}>
    프리셋 <ChevronDown />
  </div>
);

export const PresetMenu: React.FC<{ x: number; y: number; w: number; p: number; hover: number }> = ({ x, y, w, p, hover }) => (
  <div style={{ position: 'absolute', left: x, top: y, width: w, padding: 6, borderRadius: 12, background: C.app.raised, boxShadow: `0 0 0 1px ${C.app.line}, 0 24px 50px rgba(0,0,0,0.5)`, opacity: p, transform: `translateY(${(1 - p) * -8}px)` }}>
    {['사무실', '집'].map((t, i) => (
      <div key={t} style={{ height: 44, display: 'flex', alignItems: 'center', gap: 12, padding: '0 14px', borderRadius: 8, background: hover === i ? alpha(C.blue, 0.24) : 'transparent', font: `500 18px ${FONT.body}`, color: C.app.text }}>
        <span style={{ width: 18, display: 'flex' }}>{i === 0 && <Check />}</span>
        {t}
      </div>
    ))}
    <div style={{ height: 1, background: C.app.line, margin: '6px 8px' }} />
    <div style={{ height: 44, display: 'flex', alignItems: 'center', padding: '0 14px 0 44px', font: `500 17px ${FONT.body}`, color: C.app.dim, whiteSpace: 'nowrap' }}>현재 배치를 프리셋으로 저장…</div>
  </div>
);

export const StatusBar: React.FC<{ text: string }> = ({ text }) => (
  <div style={{ position: 'absolute', left: 0, right: 0, bottom: 0, height: 40, display: 'flex', alignItems: 'center', padding: '0 18px', borderTop: `1px solid ${C.app.line}`, background: C.app.panel, font: `500 15px ${FONT.body}`, color: C.app.dim }}>
    {text}
    <span style={{ marginLeft: 'auto', font: `600 14px ${FONT.mono}` }}>100%</span>
  </div>
);

export const Toast: React.FC<{ title: string; message: string; p: number; right?: number; bottom?: number }> = ({ title, message, p, right = 24, bottom = 64 }) => (p <= 0 ? null : (
  <div style={{ position: 'absolute', right, bottom, width: 360, padding: '14px 18px 14px 20px', borderRadius: 12, background: C.app.raised, borderLeft: `4px solid ${C.green}`, boxShadow: `0 0 0 1px ${C.app.line}, 0 18px 40px rgba(0,0,0,0.45)`, opacity: Math.min(1, p), transform: `translateX(${(1 - Math.min(1, p)) * 40}px)` }}>
    <div style={{ font: `700 19px ${FONT.body}`, color: C.app.text }}>{title}</div>
    <div style={{ font: `400 15px ${FONT.body}`, color: C.app.dim, marginTop: 4 }}>{message}</div>
  </div>
));
