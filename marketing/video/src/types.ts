export type SceneProps = { beats: number[]; lineFrames: number[]; frames: number };
export type SfxName = 'pop' | 'click' | 'key' | 'whoosh' | 'ding' | 'err';
export type SfxCue = { frame: number; name: SfxName; gain?: number };
export type SfxFn = (beats: number[], lineFrames: number[]) => SfxCue[];
