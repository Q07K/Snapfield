export const W = 1920;
export const H = 1080;

export const C = {
  bgTop: '#F6F8FC', bgBottom: '#E3E8F2',
  desk: '#FFFFFF', deskLow: '#F1F4FA', deskEdge: '#D9DFEA',
  ink: '#1B1E2B', inkDim: '#4B5268', inkFaint: '#8A91A6',
  bezel: '#1E2230', bezelEdge: '#2D3244', screenTop: '#2A3260', screenBottom: '#151A33',
  blue: '#5B87EE', orange: '#EBA956', green: '#5FCF8A', red: '#E06A6A',
  metal: '#C5CCDA', metalLight: '#CDD4E1', metalDark: '#BCC4D3',
  key: '#E7EBF2', keyTop: '#F7F9FC', keyEdge: '#CDD4E1',
  app: { bg: '#0A0A11', panel: '#10111A', raised: '#161620', line: '#26283A', text: '#EAECF6', dim: '#9A9EAD', faint: '#5B6070', canvasTop: '#14141F' },
} as const;

export const FONT = {
  head: '"Do Hyeon", "Noto Sans KR", sans-serif',
  body: '"Noto Sans KR", sans-serif',
  mono: '"IBM Plex Mono", "Noto Sans KR", monospace',
} as const;

export function alpha(hex: string, a: number): string {
  const n = parseInt(hex.slice(1), 16);
  return `rgba(${(n >> 16) & 255}, ${(n >> 8) & 255}, ${n & 255}, ${Math.max(0, Math.min(1, a))})`;
}
