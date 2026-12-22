// Pure helpers for the install page: no DOM, tested with `node --test tests/site/`.

export const FALLBACK_URL = 'https://github.com/Q07K/Snapfield/releases/latest';

// Asset names follow .siloroot/shared/conventions/release.md.
const ASSET_PATTERNS = {
  exe: /^Snapfield-v[\d.]+\.exe$/,
  apk: /^Snapfield-v[\d.]+\.apk$/,
  linuxX64: /^Snapfield-Receiver-v[\d.]+-linux-x64$/,
  linuxArm64: /^Snapfield-Receiver-v[\d.]+-linux-arm64$/,
  macArm64: /^Snapfield-Receiver-v[\d.]+-macos-arm64$/,
  macX64: /^Snapfield-Receiver-v[\d.]+-macos-x64$/,
};

/**
 * @param {string} ua navigator.userAgent
 * @param {string} [uaPlatform] navigator.userAgentData.platform, when the browser has it
 * @param {number} [maxTouchPoints] navigator.maxTouchPoints
 * @returns {'windows'|'android'|'linux'|'mac'|'ios'|'other'|'ambiguous'}
 */
export function detectPlatform(ua, uaPlatform, maxTouchPoints = 0) {
  const hint = (uaPlatform || '').toLowerCase();
  if (hint) {
    if (hint.includes('windows')) return 'windows';
    if (hint.includes('android')) return 'android';
    if (hint.includes('linux') || hint.includes('chrome os')) return 'linux';
    if (hint.includes('mac')) return 'mac';
    if (hint.includes('ios')) return 'ios';
  }
  const s = ua || '';
  if (/Windows NT/i.test(s)) return 'windows';
  // Android user agents also say "Linux", so check Android first.
  if (/Android/i.test(s)) return 'android';
  if (/iPhone|iPad|iPod/i.test(s)) return 'ios';
  if (/Macintosh|Mac OS X/i.test(s)) return 'mac';
  if (/Linux|X11|CrOS/i.test(s)) {
    // Android tablets in desktop mode send an X11 Linux UA; a touch screen makes it a guess.
    return maxTouchPoints > 1 ? 'ambiguous' : 'linux';
  }
  return 'other';
}

/**
 * @param {{tag_name: string, html_url: string, assets?: {name: string, size: number, browser_download_url: string}[]}} release
 */
export function pickAssets(release) {
  const result = { version: release.tag_name, releaseUrl: release.html_url };
  for (const a of release.assets || []) {
    for (const [key, re] of Object.entries(ASSET_PATTERNS)) {
      if (re.test(a.name)) result[key] = { url: a.browser_download_url, size: a.size, name: a.name };
    }
  }
  return result;
}

/**
 * True when the release is known and carries no mac file: site/ goes live on merge,
 * the mac files only with the next version tag.
 * @param {ReturnType<typeof pickAssets>|null|undefined} picked
 */
export function macMissing(picked) {
  return Boolean(picked) && !picked.macArm64 && !picked.macX64;
}

/** @param {number} bytes */
export function formatSize(bytes) {
  const mb = bytes / (1024 * 1024);
  if (mb >= 1) return `${Math.round(mb)} MB`;
  return `${Math.round(bytes / 1024)} KB`;
}
