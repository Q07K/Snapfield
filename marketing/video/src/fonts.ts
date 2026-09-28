import { loadFont } from '@remotion/fonts';
import { staticFile } from 'remotion';

// Bundled OFL fonts (public/fonts) so renders never depend on system fonts.
loadFont({ family: 'Do Hyeon', url: staticFile('fonts/DoHyeon-Regular.ttf'), weight: '400' });
loadFont({ family: 'Noto Sans KR', url: staticFile('fonts/NotoSansKR-VF.ttf'), weight: '100 900' });
loadFont({ family: 'IBM Plex Mono', url: staticFile('fonts/IBMPlexMono-SemiBold.ttf'), weight: '600' });
