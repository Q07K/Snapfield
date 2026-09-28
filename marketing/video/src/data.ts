import manifest from './generated/vo-manifest.json';
import narration from '../narration.json';
import { buildTimeline, type ManifestLine, type SceneConfig, type Timing } from './timeline.ts';

export const NARRATION = narration as { timing: Timing; scenes: SceneConfig[] };
export const TIMELINE = buildTimeline(manifest.lines as ManifestLine[], NARRATION.scenes, NARRATION.timing);
