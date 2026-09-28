import React from 'react';
import { C, FONT, alpha } from '../../theme.ts';

export type CardKind = 'monitor' | 'laptop' | 'handheld';

/** A device card as the app's calibration canvas draws it (blue = this PC, orange = remote). */
export const CanvasCard: React.FC<{ x: number; y: number; w: number; h: number; kind: CardKind; remote: boolean; label: string; lifted?: number }> = ({ x, y, w, h, kind, remote, label, lifted = 0 }) => {
  const glow = remote ? C.orange : C.blue;
  const r = kind === 'handheld' ? 10 : 8;
  return (
    <div style={{ position: 'absolute', left: x, top: y, width: w, height: h, zIndex: lifted > 0 ? 2 : 1, transform: `scale(${1 + 0.04 * lifted})`, filter: lifted > 0 ? `drop-shadow(0 ${16 * lifted}px ${20 * lifted}px rgba(0,0,0,0.55))` : undefined }}>
      {kind === 'monitor' && (
        <>
          <div style={{ position: 'absolute', left: w / 2 - 8, top: h, width: 16, height: 16, background: '#2A2F40' }} />
          <div style={{ position: 'absolute', left: w / 2 - 40, top: h + 14, width: 80, height: 6, borderRadius: 3, background: '#2A2F40' }} />
        </>
      )}
      {kind === 'laptop' && <div style={{ position: 'absolute', left: -10, right: -10, top: h, height: 10, borderRadius: '0 0 6px 6px', background: remote ? '#5A3F24' : '#2E3A5C' }} />}
      <div style={{ position: 'absolute', inset: 0, borderRadius: r, background: '#141522', boxShadow: `0 0 0 2px ${glow}, 0 0 18px ${alpha(glow, 0.45)}` }}>
        <div style={{ position: 'absolute', inset: 5, borderRadius: r - 3, background: 'linear-gradient(180deg, #171826, #0D0E17)', display: 'flex', alignItems: 'center', justifyContent: 'center', textAlign: 'center', padding: 4, font: `600 ${Math.max(12, Math.min(20, Math.round(w / 9)))}px ${FONT.body}`, color: C.app.text, lineHeight: 1.2 }}>{label}</div>
        {kind === 'handheld' && <div style={{ position: 'absolute', left: '50%', top: 8, width: 6, height: 6, marginLeft: -3, borderRadius: 3, background: '#2A2F40' }} />}
      </div>
    </div>
  );
};

/** The app's green ‹·› markers along a vertical seam where the cursor can cross, drifting sideways. */
export const SeamArrows: React.FC<{ x: number; y0: number; y1: number; f: number; o: number }> = ({ x, y0, y1, f, o }) => {
  if (o <= 0 || y1 - y0 < 20) return null;
  const n = Math.max(2, Math.floor((y1 - y0) / 30));
  return (
    <>
      {Array.from({ length: n }, (_, i) => {
        const d = (f / 20 + i / 3) % 1;
        return <div key={i} style={{ position: 'absolute', left: x - 20 + d * 12, top: y0 + ((i + 0.5) * (y1 - y0)) / n - 13, font: `700 22px ${FONT.body}`, color: C.green, opacity: o * (0.4 + 0.6 * Math.sin(Math.PI * d)), letterSpacing: 1, zIndex: 3, textShadow: '0 0 8px rgba(95,207,138,0.8)' }}>‹·›</div>;
      })}
    </>
  );
};
