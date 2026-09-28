import React from 'react';
import { C, FONT, alpha } from '../../theme.ts';

/** A sunset photo thumbnail; `selected` 0..1 draws the copy highlight. */
export const PhotoTile: React.FC<{ x: number; y: number; w: number; h: number; selected?: number }> = ({ x, y, w, h, selected = 0 }) => (
  <div style={{ position: 'absolute', left: x, top: y, width: w, height: h, borderRadius: 6, overflow: 'hidden', background: 'linear-gradient(180deg, #F7B267 0%, #F4845F 45%, #7D5BA6 100%)', boxShadow: selected > 0 ? `0 0 0 ${3 * selected}px ${C.blue}, 0 0 ${18 * selected}px ${alpha(C.blue, 0.7)}` : undefined }}>
    <div style={{ position: 'absolute', left: '58%', top: '22%', width: h * 0.26, height: h * 0.26, borderRadius: '50%', background: '#FFE8A3' }} />
    <div style={{ position: 'absolute', left: 0, right: 0, bottom: 0, height: '42%', background: 'linear-gradient(180deg, #3B2E5A, #241C3A)', clipPath: 'polygon(0 45%, 22% 10%, 45% 55%, 70% 0, 100% 40%, 100% 100%, 0 100%)' }} />
  </div>
);

export const FileGlyph: React.FC<{ size: number }> = ({ size }) => (
  <div style={{ position: 'relative', width: size * 0.78, height: size, borderRadius: 4, background: '#FFFFFF', clipPath: 'polygon(0 0, 70% 0, 100% 24%, 100% 100%, 0 100%)' }}>
    <div style={{ position: 'absolute', left: 0, right: 0, bottom: size * 0.16, height: size * 0.26, background: C.red, color: '#FFFFFF', font: `700 ${Math.round(size * 0.2)}px ${FONT.body}`, display: 'flex', alignItems: 'center', justifyContent: 'center' }}>PDF</div>
  </div>
);

/** A desktop file icon with its name; `selected` 0..1 tints it. */
export const FileIcon: React.FC<{ x: number; y: number; label: string; selected?: number; size?: number }> = ({ x, y, label, selected = 0, size = 44 }) => (
  <div style={{ position: 'absolute', left: x, top: y, width: size * 2.4, padding: 6, borderRadius: 8, display: 'flex', flexDirection: 'column', alignItems: 'center', gap: size * 0.14, background: selected > 0 ? alpha(C.blue, 0.35 * selected) : undefined }}>
    <FileGlyph size={size} />
    <div style={{ font: `500 ${Math.round(size * 0.32)}px ${FONT.body}`, color: '#E6EAF5', whiteSpace: 'nowrap' }}>{label}</div>
  </div>
);
