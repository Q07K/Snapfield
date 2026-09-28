// Pure timing model: narration clip lengths → scene and line frames.

export type Cue = { text: string; start: number; end: number };
export type ManifestLine = { id: string; scene: number; file: string; duration: number; cues: Cue[] };
export type SceneConfig = { id: number; lead?: number; gap?: number; tail?: number };
export type Timing = { fps: number; lead: number; gap: number; tail: number; overlap: number };
export type LineTiming = { id: string; scene: number; file: string; from: number; frames: number; cues: Cue[] };
export type SceneTiming = { id: number; from: number; frames: number; beats: number[]; lineFrames: number[] };
export type Timeline = { fps: number; total: number; scenes: SceneTiming[]; lines: LineTiming[] };

const toFrames = (sec: number, fps: number) => Math.round(sec * fps);

/**
 * Scene length = lead + Σ(line + gap between lines) + tail. Each scene after the
 * first starts `overlap` before the previous one ends (the cross-fade). Beats are
 * line starts relative to their scene; a line's `from` is absolute.
 */
export function buildTimeline(lines: ManifestLine[], scenes: SceneConfig[], t: Timing): Timeline {
  const outScenes: SceneTiming[] = [];
  const outLines: LineTiming[] = [];
  let end = 0;
  scenes.forEach((sc, idx) => {
    const own = lines.filter(l => l.scene === sc.id);
    if (own.length === 0) throw new Error(`scene ${sc.id} has no narration lines`);
    const lead = toFrames(sc.lead ?? t.lead, t.fps);
    const gap = toFrames(sc.gap ?? t.gap, t.fps);
    const tail = toFrames(sc.tail ?? t.tail, t.fps);
    const from = idx === 0 ? 0 : end - toFrames(t.overlap, t.fps);
    const beats: number[] = [];
    const lineFrames: number[] = [];
    let cursor = lead;
    own.forEach((l, i) => {
      const frames = Math.ceil(l.duration * t.fps);
      beats.push(cursor);
      lineFrames.push(frames);
      outLines.push({ id: l.id, scene: sc.id, file: l.file, from: from + cursor, frames, cues: l.cues });
      cursor += frames + (i < own.length - 1 ? gap : 0);
    });
    const frames = cursor + tail;
    outScenes.push({ id: sc.id, from, frames, beats, lineFrames });
    end = from + frames;
  });
  return { fps: t.fps, total: end, scenes: outScenes, lines: outLines };
}
