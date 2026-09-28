import React from 'react';
import { useCurrentFrame } from 'remotion';
import { easeOut, prog } from '../anim.ts';
import { C, FONT } from '../theme.ts';

type Props = { chip?: string; lines: string[]; appear: number; hide?: number; tone?: 'dark' | 'light'; size?: number; align?: 'left' | 'center'; top?: number };

/** Do Hyeon headline with an optional chip, rising in at `appear` (scene frames). */
export const Headline: React.FC<Props> = ({ chip, lines, appear, hide, tone = 'dark', size = 96, align = 'left', top = 92 }) => {
  const f = useCurrentFrame();
  const inP = prog(f, appear, appear + 16, easeOut);
  const outP = hide === undefined ? 0 : prog(f, hide, hide + 12);
  const o = inP * (1 - outP);
  if (o <= 0) return null;
  const dark = tone === 'dark';
  return (
    <div style={{ position: 'absolute', left: align === 'left' ? 120 : 0, right: align === 'left' ? undefined : 0, top, textAlign: align, opacity: o, transform: `translateY(${(1 - inP) * 26 - outP * 10}px)` }}>
      {chip && (
        <div style={{ display: 'inline-block', font: `500 24px ${FONT.body}`, color: dark ? C.inkDim : C.app.dim, background: dark ? '#FFFFFF' : 'rgba(255,255,255,0.06)', border: `1px solid ${dark ? C.deskEdge : C.app.line}`, borderRadius: 999, padding: '6px 18px', marginBottom: 18 }}>{chip}</div>
      )}
      {lines.map(l => (
        <div key={l} style={{ font: `${size}px/1.08 ${FONT.head}`, color: dark ? C.ink : C.app.text, letterSpacing: '-0.01em', whiteSpace: 'nowrap' }}>{l}</div>
      ))}
    </div>
  );
};
