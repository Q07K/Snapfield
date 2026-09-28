// Downloads the OFL fonts the video uses into public/fonts (git-ignored) plus their licences.
import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const dir = path.join(root, 'public', 'fonts');
fs.mkdirSync(dir, { recursive: true });
const base = 'https://github.com/google/fonts/raw/main/ofl';
const files = {
  'DoHyeon-Regular.ttf': `${base}/dohyeon/DoHyeon-Regular.ttf`,
  'NotoSansKR-VF.ttf': `${base}/notosanskr/NotoSansKR%5Bwght%5D.ttf`,
  'IBMPlexMono-SemiBold.ttf': `${base}/ibmplexmono/IBMPlexMono-SemiBold.ttf`,
  'OFL-DoHyeon.txt': `${base}/dohyeon/OFL.txt`,
  'OFL-NotoSansKR.txt': `${base}/notosanskr/OFL.txt`,
  'OFL-IBMPlexMono.txt': `${base}/ibmplexmono/OFL.txt`,
};
for (const [name, url] of Object.entries(files)) {
  const file = path.join(dir, name);
  if (fs.existsSync(file)) { console.log('have', name); continue; }
  const res = await fetch(url);
  if (!res.ok) throw new Error(`${name}: HTTP ${res.status}`);
  fs.writeFileSync(file, Buffer.from(await res.arrayBuffer()));
  console.log('fetched', name, fs.statSync(file).size, 'bytes');
}
