---
type: plan
status: 완료
created: 2026-12-05
related: [shared/design/install-page.md, shared/requirements/install-page.md]
---

# 설치 페이지 구현 계획

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** 처음 보는 사람이 소개를 보고 맞는 파일을 받아 설정까지 끝내는 GitHub Pages 한 장

**Architecture:** `site/`의 정적 HTML·CSS와 ES 모듈 JS. 판단 로직(기기 알아보기, 자산 고르기)은 DOM 없는 `site/lib.js`에 두고 `node --test`로 시험. `site/app.js`가 화면에 붙임. `pages.yml`이 시험 후 `site/`를 Pages로 배포

**Tech Stack:** HTML, CSS, 바닐라 JS(ES 모듈), Node 22 `node:test`, GitHub Actions

**Spec:** `shared/design/install-page.md`

## Global Constraints

- 한국어만. 용어는 `shared/conventions/glossary.md` (조작 기기, 수신 기기, 연결 코드, 배치 캔버스, 기기 전환 띠, 비상 복귀)
- 색: 바탕 `#141522`→`#0d0e17`, 글자 `#EAECF6`, 흐린 글자 `#B7BBCE`/`#828699`, 선 `#26283A`, 파랑 `#5B87EE`, 주황 `#EBA956`
- 자산 이름: `Snapfield-vX.Y.Z.exe`, `Snapfield-vX.Y.Z.apk`, `Snapfield-Receiver-vX.Y.Z-linux-x64`, `Snapfield-Receiver-vX.Y.Z-linux-arm64`
- 릴리스 API: `https://api.github.com/repos/Q07K/Snapfield/releases/latest`, 실패 시 `https://github.com/Q07K/Snapfield/releases/latest`
- 영상: `https://www.youtube-nocookie.com/embed/IJqIrBOyuyI`, 썸네일 클릭 뒤에만 iframe
- 빌드 도구·npm 의존성 없음. 외부 폰트는 Pretendard CDN 하나만, 없으면 `Malgun Gothic`
- `release.yml`은 고치지 않음

## Review Focus

- 릴리스에 자산 일부가 없음(예: apk 빌드 실패) → 그 버튼만 릴리스 페이지로, 나머지는 정상
- API가 403(시간당 60회 초과)·오프라인 → 버튼이 릴리스 페이지로, 버전 칸은 "최신 버전"
- 안드로이드 UA에도 "Linux"가 들어 있음 → 안드로이드로 판단해야 함
- 아이패드 데스크톱 UA(Macintosh) → mac으로 보고 Windows 필요 안내
- 이름 꼴이 다른 자산(`.sha256` 등)이 섞임 → 무시

---

### Task 1: 판단 로직 `site/lib.js`

**Files:**
- Create: `site/lib.js`
- Test: `tests/site/lib.test.mjs`

**Interfaces:**
- Produces:
  - `detectPlatform(ua: string, uaPlatform?: string): 'windows'|'android'|'linux'|'mac'|'ios'|'other'`
  - `pickAssets(release: {tag_name, html_url, assets:[{name, size, browser_download_url}]}): {version: string, releaseUrl: string, exe?: Asset, apk?: Asset, linuxX64?: Asset, linuxArm64?: Asset}` (`Asset = {url, size, name}`)
  - `formatSize(bytes: number): string` — `162428728` → `"155 MB"`, `659857` → `"644 KB"`
  - `FALLBACK_URL = 'https://github.com/Q07K/Snapfield/releases/latest'`

- [ ] **Step 1: 시험 작성** — `detectPlatform`: Windows Chrome UA → windows, 안드로이드 Chrome UA(`Linux; Android 14`) → android, Ubuntu Firefox UA → linux, Mac Safari UA → mac, iPhone UA → ios, `uaPlatform='Windows'`가 UA보다 우선. `pickAssets`: v0.17.2 자산 4개로 각 url·`version==='v0.17.2'`; apk 없는 릴리스 → `apk===undefined`, 나머지 있음; `x.sha256` 섞여도 무시. `formatSize` 위 두 값
- [ ] **Step 2: 실패 확인** — `node --test "tests/site/*.test.mjs"` → FAIL (모듈 없음)
- [ ] **Step 3: 구현** — 자산은 정규식 `^Snapfield-v[\d.]+\.exe$` 등으로 찾음. 안드로이드 검사를 리눅스보다 먼저
- [ ] **Step 4: 통과 확인** — `node --test "tests/site/*.test.mjs"` → PASS
- [ ] **Step 5: Commit** `feat(site): platform detection and release asset picking`

### Task 2: 페이지 `site/index.html`, `site/style.css`, `site/app.js`, `site/assets/`

**Files:**
- Create: `site/index.html`, `site/style.css`, `site/app.js`, `site/assets/icon.png`, `site/assets/*.jpg`(스틸 2~3장, 폭 1280 이하)

**Interfaces:**
- Consumes: Task 1의 네 이름

- [ ] **Step 1: 구성** — 설계의 9구간 그대로. 다운로드 버튼 `#primary-download`, 받기 카드 `[data-asset="exe|apk|linuxX64|linuxArm64"]`, 설정 탭은 `role="tablist"`
- [ ] **Step 2: `app.js`** — 시작 시 `sessionStorage['sf-release']` 또는 API → `pickAssets` → 버튼·카드 채움. 실패나 자산 없음은 `FALLBACK_URL`. 플랫폼별 첫 버튼 문구: windows "Windows용 받기", android "안드로이드용 받기", linux "리눅스용 받기"(받기 구간으로 스크롤), mac/ios/other "받기"와 "조작 기기는 Windows PC가 필요해요"
- [ ] **Step 3: 확인** — 로컬 서버로 열어 콘솔 오류 없음, 버튼 주소가 `.../v0.17.2/Snapfield-v0.17.2.exe`, 폭 375에서 깨지지 않음, API 막았을 때 릴리스 페이지로
- [ ] **Step 4: Commit** `feat(site): install landing page`

### Task 3: 배포 `.github/workflows/pages.yml`

**Files:**
- Create: `.github/workflows/pages.yml`

- [ ] **Step 1: 작성** — `on: push: branches [main], paths ['site/**', 'tests/site/**', '.github/workflows/pages.yml']` + `workflow_dispatch`. 권한 `pages: write`, `id-token: write`, `contents: read`. 잡: checkout → setup-node 22 → `node --test "tests/site/*.test.mjs"` → `actions/configure-pages@v5` → `actions/upload-pages-artifact@v3` (path `site`) → `actions/deploy-pages@v4`
- [ ] **Step 2: 확인** — YAML 문법 확인. 실제 배포는 저장소 Pages 소스를 "GitHub Actions"로 켠 뒤
- [ ] **Step 3: Commit** `ci: deploy site/ to GitHub Pages`

## 진행 중 바꾼 것

- 시험 명령: Node 22는 `node --test tests/site/`처럼 폴더를 주면 모듈로 읽어 실패함. 글롭 `node --test "tests/site/*.test.mjs"`로 바꿈 (계획·워크플로 모두)
- 커밋 단계: 사용자가 커밋을 요청하지 않아 커밋하지 않고 끝냄
- 영상: iframe을 `<button>` 안에 넣지 않고, 클릭하면 버튼을 iframe 담은 `div`로 바꿈
- 문제 해결의 방화벽 안내: 실제 사례(리눅스 ufw)에 맞춰 `sudo ufw allow 45654/tcp`를 적음
- 최종 리뷰 반영: 터치 기기인데 UA가 데스크톱 리눅스면(갤럭시 탭 삼성 인터넷 등) `ambiguous`로 보고 일반 "받기" 버튼을 보임. API 실패 때 버전 칸 "최신 버전". 자산이 다 붙지 않은 릴리스는 캐시하지 않음. 설정 패널은 HTML에서 모두 보이고 JS가 숨김. 배포 취소 끔(`cancel-in-progress: false`). 문제 해결의 "방화벽 창이 뜨면 허용" 문구를 뺌(자동 등록과 어긋남). 시험 10개
- 미룬 것: 탭 Home/End 키와 패널 `tabindex`, 문제 해결에 SmartScreen·Play 프로텍트 항목
- 미룬 것 중 설치 가이드 옛 내용은 2026-12-05 처리함: `docs/install-guide.md`와 `shared/guides/install-guide.md`에 창 안 업데이트·다운로드 페이지 링크를 넣고 방화벽 문구를 맞춤 (`eed1826`)
