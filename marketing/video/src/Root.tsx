import React from 'react';
import { AbsoluteFill, Composition } from 'remotion';
import './fonts.ts';

// Temporary smoke composition: proves the three bundled fonts render (replaced in Task 9).
const Smoke: React.FC = () => (
  <AbsoluteFill style={{ background: '#F6F8FC', alignItems: 'center', justifyContent: 'center', gap: 28 }}>
    <div style={{ font: '96px "Do Hyeon"', color: '#1B1E2B' }}>화면은 늘었는데, 손은 하나</div>
    <div style={{ font: '500 40px "Noto Sans KR"', color: '#4B5268' }}>Snapfield는 화면을 실제 크기로 다뤄요. ‹·› … ‘집’</div>
    <div style={{ font: '600 40px "IBM Plex Mono"', color: '#5FCF8A' }}>482 913 · 597.7×336.2 mm · 27"</div>
  </AbsoluteFill>
);

export const Root: React.FC = () => <Composition id="Smoke" component={Smoke} width={1920} height={1080} fps={30} durationInFrames={30} />;
