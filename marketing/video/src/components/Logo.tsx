import React from 'react';
import { C, FONT } from '../theme.ts';

/** The app's "Stack" mark: two overlapping monitors and a cursor on a dark tile. */
export const StackMark: React.FC<{ size: number }> = ({ size }) => (
  <svg width={size} height={size} viewBox="0 0 256 256" style={{ display: 'block' }}>
    <rect width="256" height="256" rx="58" fill="#12162A" />
    <rect x="58" y="76" width="106" height="72" rx="13" fill="#161A2E" stroke="#EBA956" strokeWidth="7" />
    <rect x="96" y="110" width="110" height="78" rx="13" fill="#141830" stroke="#8FA8F0" strokeWidth="7" />
    <path d="M122 124V188L137 174 148 198 159 193 148 170H170Z" fill="#FFFFFF" stroke="#0D0F1C" strokeWidth="5" strokeLinejoin="round" />
  </svg>
);

export const Lockup: React.FC<{ icon: number; text: number; color?: string }> = ({ icon, text, color = C.ink }) => (
  <div style={{ display: 'flex', alignItems: 'center', gap: icon * 0.26 }}>
    <StackMark size={icon} />
    <div style={{ font: `800 ${text}px ${FONT.body}`, color, letterSpacing: '-0.03em', lineHeight: 1 }}>Snapfield</div>
  </div>
);
