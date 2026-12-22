import { detectPlatform, pickAssets, macMissing, formatSize, FALLBACK_URL } from './lib.js';

const API_URL = 'https://api.github.com/repos/Q07K/Snapfield/releases/latest';
const CACHE_KEY = 'sf-release';

const PRIMARY = {
  windows: { asset: 'exe', label: 'Windows용 받기' },
  android: { asset: 'apk', label: '안드로이드용 받기' },
  linux: { asset: null, label: '리눅스용 받기' },
  // The browser cannot tell Apple Silicon from Intel, so the Mac picks a card too.
  mac: { asset: null, label: '맥용 받기' },
};

const ASSET_KEYS = ['exe', 'apk', 'linuxX64', 'linuxArm64', 'macArm64', 'macX64'];

const platform = detectPlatform(navigator.userAgent, navigator.userAgentData?.platform, navigator.maxTouchPoints);

async function loadRelease() {
  try {
    const cached = sessionStorage.getItem(CACHE_KEY);
    if (cached) return JSON.parse(cached);
  } catch { /* storage blocked: fetch instead */ }
  const res = await fetch(API_URL, { headers: { Accept: 'application/vnd.github+json' } });
  if (!res.ok) throw new Error(`GitHub API ${res.status}`);
  const picked = pickAssets(await res.json());
  // The apk and the mac files are attached by later CI jobs: don't cache a release that is still filling in.
  if (ASSET_KEYS.every((k) => picked[k])) {
    try { sessionStorage.setItem(CACHE_KEY, JSON.stringify(picked)); } catch { /* ignore */ }
  }
  return picked;
}

function setupPrimary(release) {
  const btn = document.getElementById('primary-download');
  const label = document.getElementById('primary-label');
  const ver = document.getElementById('primary-version');
  const note = document.getElementById('platform-note');
  const noMac = macMissing(release);
  const choice = platform === 'mac' && noMac ? undefined : PRIMARY[platform];

  if (platform === 'ambiguous') {
    label.textContent = '받기';
    btn.href = '#download';
    return;
  }
  if (!choice) {
    label.textContent = '받기';
    btn.href = '#download';
    ver.textContent = '';
    note.textContent = platform === 'mac'
      ? '맥용 수신기는 아직 준비 중이에요. Windows PC나 안드로이드 폰에서 이 페이지를 열어 주세요.'
      : `조작 기기는 Windows PC가 필요해요. 이 기기에서는 받을 파일이 없어요. Windows PC, ${noMac ? '' : '맥, '}안드로이드 폰에서 이 페이지를 열어 주세요.`;
    note.hidden = false;
    return;
  }

  label.textContent = choice.label;
  ver.textContent = release?.version ? `· ${release.version}` : (release === undefined ? '· 최신 버전' : '');

  if (choice.asset === null) {
    btn.href = '#download';
    return;
  }
  const asset = release?.[choice.asset];
  btn.href = asset ? asset.url : (release?.releaseUrl || FALLBACK_URL);
  document.querySelector(`.dl[data-asset="${choice.asset}"]`)?.classList.add('is-primary');
}

function fillDownloads(release) {
  for (const card of document.querySelectorAll('.dl[data-asset]')) {
    const asset = release?.[card.dataset.asset];
    if (asset) {
      card.href = asset.url;
      card.querySelector('[data-field="name"]').textContent = asset.name;
      card.querySelector('[data-field="size"]').textContent = `· ${formatSize(asset.size)}`;
    } else {
      card.href = release?.releaseUrl || FALLBACK_URL;
    }
  }
  if (release?.releaseUrl) document.getElementById('release-link').href = release.releaseUrl;
  if (release?.version) document.getElementById('footer-version').textContent = release.version;
}

function hideMissingMac(release) {
  if (!macMissing(release)) return;
  for (const el of document.querySelectorAll('[data-needs="mac"]')) el.hidden = true;
  // On a Mac its tab was the open one.
  if (document.querySelector('[role="tab"][aria-selected="true"]').hidden) {
    document.querySelector('[role="tab"]:not([hidden])').click();
  }
}

function setupTabs() {
  const tabs = [...document.querySelectorAll('[role="tab"]')];
  const select = (tab, focus) => {
    for (const t of tabs) {
      const on = t === tab;
      t.setAttribute('aria-selected', String(on));
      t.tabIndex = on ? 0 : -1;
      document.getElementById(t.getAttribute('aria-controls')).hidden = !on;
    }
    if (focus) tab.focus();
  };
  tabs.forEach((tab) => {
    tab.addEventListener('click', () => select(tab, false));
    tab.addEventListener('keydown', (e) => {
      const step = { ArrowRight: 1, ArrowLeft: -1 }[e.key];
      if (!step) return;
      e.preventDefault();
      const shown = tabs.filter((t) => !t.hidden);
      select(shown[(shown.indexOf(tab) + step + shown.length) % shown.length], true);
    });
  });
  // Panels are all visible in the HTML so the steps still read without JS.
  select(tabs.find((t) => t.dataset.platform === platform) || tabs[0], false);
}

function setupVideo() {
  const box = document.getElementById('video');
  box.addEventListener('click', () => {
    const iframe = document.createElement('iframe');
    iframe.src = `https://www.youtube-nocookie.com/embed/${box.dataset.youtube}?autoplay=1&rel=0`;
    iframe.title = 'Snapfield 홍보 영상';
    iframe.allow = 'autoplay; encrypted-media; picture-in-picture; fullscreen';
    iframe.allowFullscreen = true;
    const frame = document.createElement('div');
    frame.className = 'video';
    frame.append(iframe);
    box.replaceWith(frame);
  }, { once: true });
}

setupTabs();
setupVideo();
setupPrimary(null);

loadRelease()
  .then((release) => { setupPrimary(release); fillDownloads(release); hideMissingMac(release); })
  .catch(() => { setupPrimary(undefined); fillDownloads(null); });
