import React from 'react';
import { C } from '../theme.ts';

export const Check: React.FC<{ size?: number; color?: string }> = ({ size = 18, color = C.green }) => (
  <svg width={size} height={size} viewBox="0 0 24 24"><path d="M5 12.5l4.5 4.5L19 7.5" fill="none" stroke={color} strokeWidth={3} strokeLinecap="round" strokeLinejoin="round" /></svg>
);

export const ChevronDown: React.FC<{ size?: number; color?: string }> = ({ size = 16, color = C.app.dim }) => (
  <svg width={size} height={size} viewBox="0 0 24 24"><path d="M6 9l6 6 6-6" fill="none" stroke={color} strokeWidth={2.6} strokeLinecap="round" strokeLinejoin="round" /></svg>
);

export const Lock: React.FC<{ size: number; color?: string }> = ({ size, color = C.ink }) => (
  <svg width={size} height={size} viewBox="0 0 24 24">
    <rect x="5" y="10.5" width="14" height="10" rx="2.5" fill={color} />
    <path d="M8 10.5V8a4 4 0 0 1 8 0v2.5" fill="none" stroke={color} strokeWidth={2.4} />
    <circle cx="12" cy="15.5" r="1.6" fill="#FFFFFF" />
  </svg>
);

export const Cloud: React.FC<{ w: number; color: string; slash?: string }> = ({ w, color, slash }) => (
  <svg width={w} height={w * 0.66} viewBox="0 0 150 99">
    <path d="M40 84h72a26 26 0 0 0 2-52 34 34 0 0 0-64-6A28 28 0 0 0 40 84z" fill="none" stroke={color} strokeWidth={6} strokeLinejoin="round" />
    {slash && <line x1="22" y1="92" x2="128" y2="8" stroke={slash} strokeWidth={8} strokeLinecap="round" />}
  </svg>
);

export const Swap: React.FC<{ size: number; color?: string }> = ({ size, color = C.ink }) => (
  <svg width={size} height={size} viewBox="0 0 24 24"><path d="M4 8h14m-4-4 4 4-4 4M20 16H6m4-4-4 4 4 4" fill="none" stroke={color} strokeWidth={2.2} strokeLinecap="round" strokeLinejoin="round" /></svg>
);
