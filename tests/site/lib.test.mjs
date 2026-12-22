import { test } from 'node:test';
import assert from 'node:assert/strict';
import { detectPlatform, pickAssets, macMissing, formatSize, FALLBACK_URL } from '../../site/lib.js';

const UA = {
  winChrome: 'Mozilla/5.0 (Windows NT 10.0; Win64; x64) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Safari/537.36',
  androidChrome: 'Mozilla/5.0 (Linux; Android 14; SM-S918N) AppleWebKit/537.36 (KHTML, like Gecko) Chrome/131.0.0.0 Mobile Safari/537.36',
  ubuntuFirefox: 'Mozilla/5.0 (X11; Ubuntu; Linux x86_64; rv:133.0) Gecko/20100101 Firefox/133.0',
  macSafari: 'Mozilla/5.0 (Macintosh; Intel Mac OS X 10_15_7) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Safari/605.1.15',
  iphone: 'Mozilla/5.0 (iPhone; CPU iPhone OS 18_1 like Mac OS X) AppleWebKit/605.1.15 (KHTML, like Gecko) Version/18.1 Mobile/15E148 Safari/604.1',
};

test('detectPlatform reads the user agent', () => {
  assert.equal(detectPlatform(UA.winChrome), 'windows');
  assert.equal(detectPlatform(UA.androidChrome), 'android');
  assert.equal(detectPlatform(UA.ubuntuFirefox), 'linux');
  assert.equal(detectPlatform(UA.macSafari), 'mac');
  assert.equal(detectPlatform(UA.iphone), 'ios');
  assert.equal(detectPlatform(''), 'other');
});

test('detectPlatform prefers the client-hint platform', () => {
  assert.equal(detectPlatform(UA.macSafari, 'Windows'), 'windows');
  assert.equal(detectPlatform(UA.winChrome, 'Android'), 'android');
  assert.equal(detectPlatform(UA.winChrome, ''), 'windows');
});

test('detectPlatform treats an iPad desktop user agent as mac', () => {
  assert.equal(detectPlatform(UA.macSafari, undefined, 5), 'mac');
});

test('detectPlatform flags a touch device with a desktop Linux UA as ambiguous', () => {
  // Samsung Internet on Galaxy Tab and Chrome "desktop site" send X11 Linux without "Android".
  assert.equal(detectPlatform(UA.ubuntuFirefox, undefined, 5), 'ambiguous');
  assert.equal(detectPlatform(UA.ubuntuFirefox, undefined, 0), 'linux');
  assert.equal(detectPlatform(UA.ubuntuFirefox, 'Linux', 5), 'linux');
});

const base ='https://github.com/Q07K/Snapfield/releases/download/v0.17.2/';
const asset = (name, size) => ({ name, size, browser_download_url: base + name });
const release = {
  tag_name: 'v0.17.2',
  html_url: 'https://github.com/Q07K/Snapfield/releases/tag/v0.17.2',
  assets: [
    asset('Snapfield-Receiver-v0.17.2-linux-arm64', 73906500),
    asset('Snapfield-Receiver-v0.17.2-linux-x64', 66970914),
    asset('Snapfield-Receiver-v0.17.2-macos-arm64', 71728416),
    asset('Snapfield-Receiver-v0.17.2-macos-x64', 67043408),
    asset('Snapfield-v0.17.2.apk', 659857),
    asset('Snapfield-v0.17.2.exe', 162428728),
  ],
};

test('pickAssets finds every asset', () => {
  const r = pickAssets(release);
  assert.equal(r.version, 'v0.17.2');
  assert.equal(r.releaseUrl, release.html_url);
  assert.equal(r.exe.url, base + 'Snapfield-v0.17.2.exe');
  assert.equal(r.exe.size, 162428728);
  assert.equal(r.apk.url, base + 'Snapfield-v0.17.2.apk');
  assert.equal(r.linuxX64.url, base + 'Snapfield-Receiver-v0.17.2-linux-x64');
  assert.equal(r.linuxArm64.url, base + 'Snapfield-Receiver-v0.17.2-linux-arm64');
  assert.equal(r.macArm64.url, base + 'Snapfield-Receiver-v0.17.2-macos-arm64');
  assert.equal(r.macX64.url, base + 'Snapfield-Receiver-v0.17.2-macos-x64');
});

test('pickAssets leaves the mac assets undefined on a release from before them', () => {
  const r = pickAssets({ ...release, assets: release.assets.filter((a) => !a.name.includes('-macos-')) });
  assert.equal(r.macArm64, undefined);
  assert.equal(r.macX64, undefined);
  assert.ok(r.exe && r.apk && r.linuxX64 && r.linuxArm64);
});

test('macMissing is true only for a known release without mac files', () => {
  const withMac = (part) => pickAssets({ ...release, assets: release.assets.filter((a) => !a.name.includes('-macos-') || a.name.includes(part)) });
  assert.equal(macMissing(withMac('none')), true);
  assert.equal(macMissing(withMac('-macos-')), false);
  assert.equal(macMissing(withMac('-macos-arm64')), false);
  // Not loaded yet, or the API failed: nothing is known, so the page keeps the mac parts.
  assert.equal(macMissing(null), false);
  assert.equal(macMissing(undefined), false);
});

test('pickAssets leaves a missing asset undefined', () => {
  const r = pickAssets({ ...release, assets: release.assets.filter((a) => !a.name.endsWith('.apk')) });
  assert.equal(r.apk, undefined);
  assert.ok(r.exe && r.linuxX64 && r.linuxArm64 && r.macArm64 && r.macX64);
});

test('pickAssets ignores files with other names', () => {
  const r = pickAssets({
    ...release,
    assets: [asset('Snapfield-v0.17.2.exe.sha256', 64), asset('Snapfield.App.exe', 10), ...release.assets],
  });
  assert.equal(r.exe.name, 'Snapfield-v0.17.2.exe');
});

test('pickAssets tolerates a release without assets', () => {
  const r = pickAssets({ tag_name: 'v1.0.0', html_url: 'x' });
  assert.equal(r.version, 'v1.0.0');
  assert.equal(r.exe, undefined);
});

test('formatSize', () => {
  assert.equal(formatSize(162428728), '155 MB');
  assert.equal(formatSize(659857), '644 KB');
});

test('FALLBACK_URL points at the latest release page', () => {
  assert.equal(FALLBACK_URL, 'https://github.com/Q07K/Snapfield/releases/latest');
});
