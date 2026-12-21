---
type: design
status: 확정
created: 2026-12-05
related: [shared/requirements/install-page.md, shared/ideas/install-page.md, shared/guides/install-guide.md, shared/guides/overview.md, shared/conventions/release.md, shared/conventions/glossary.md]
---

# 설치 페이지 설계

`shared/requirements/install-page.md`의 설계. 처음 보는 사람이 소개를 보고, 받고, 설정해 연결까지 끝내는 한 장짜리 페이지.

## 의도

- 링크 하나로 Snapfield를 처음 보는 사람에게 건넴
- 소개 → 다운로드 → 기기별 설정 → 연결 안 될 때 순서
- 실패: 예쁘지만 결국 GitHub 릴리스 페이지로 다시 보내는 페이지, 잘못된 파일을 받게 하는 페이지

## 정한 것

| 무엇 | 정한 것 | 누가 |
| --- | --- | --- |
| 대상 | 처음 보는 사람. 소개부터 | 사용자 |
| 분위기 | 시안 A: 앱·홍보 영상의 어두운 남색, 첫 화면에 소개·다운로드 버튼·영상 | 사용자 |
| 영상 | YouTube `IJqIrBOyuyI` 넣기 | 사용자 |
| 언어 | 한국어만 | AI 제안 |
| 만드는 법 | 정적 HTML·CSS·JS 한 장, 빌드 도구 없음 | AI 제안 |
| 소스 자리 | 저장소 `site/` | AI 제안 |
| 배포 | GitHub Actions(`upload-pages-artifact` + `deploy-pages`), `main`에 `site/**`가 바뀔 때 | AI 제안 |
| 주소 | `https://q07k.github.io/Snapfield/` | 정해짐 |

## 견준 방법

| 방법 | 장단 | 고름 |
| --- | --- | --- |
| 정적 HTML 한 장 + Actions 배포 | 빌드 없음, 고치기 쉬움, 빠름 | ✅ |
| `docs/` 폴더를 Pages로 | 설정은 쉬움. `docs/`의 릴리스 노트·내부 설계 문서까지 공개되고 Jekyll이 마크다운을 바꿈 | ✗ |
| 정적 사이트 생성기(Astro, Vite) | 페이지가 늘면 편함. 한 장에 npm 빌드는 과함 | ✗ |

## 구성 (위에서 아래로)

1. 상단 줄: 로고, 기능 · 설치 · 문제 해결 · GitHub
2. 첫 화면
   - 제목 "책상 위 모든 화면을 마우스 하나로."
   - 한 줄 설명: PC 여러 대, 안드로이드, 리눅스. 화면 끝으로 밀면 옆 기기로
   - 다운로드 버튼: 접속 기기에 맞춘 파일과 최신 버전. 옆에 "다른 기기"
   - 작은 글: 설치 없는 단일 파일 · 무료 · 외부 서버 없음
3. 홍보 영상: 썸네일을 누르면 YouTube 재생(`youtube-nocookie.com`)
4. 기능: 실제 크기로 이어짐, 폰·리눅스 수신, 클립보드 공유, 배치 캔버스, 기기 전환 띠·비상 복귀, 종단 간 암호화
5. 어떻게 다른가: 전역 물리 평면을 그림 하나와 두세 줄로
6. 받기: 자산 넷(Windows exe, 안드로이드 apk, 리눅스 x64, 리눅스 arm64). 조작 기기는 Windows만 된다는 안내
7. 기기별 설정: Windows / 안드로이드 / 리눅스 탭, 번호 붙은 단계 (`shared/guides/install-guide.md` 기준)
8. 연결 안 될 때: 수신 기기 인바운드 TCP 45654 방화벽, Mouse Without Borders 같이 켜짐, 2.4GHz Wi-Fi, SmartScreen·Play 프로텍트
9. 바닥: GitHub, 릴리스 노트, 버전

## 동작

- 최신 릴리스: 페이지가 `api.github.com/repos/Q07K/Snapfield/releases/latest`를 읽어 자산 이름으로 주소를 찾음
  - 이름 꼴은 `shared/conventions/release.md`
  - 실패하면(시간당 60회 초과, 오프라인) 버튼이 릴리스 페이지(`/releases/latest`)로 감
  - 결과는 `sessionStorage`에 둬서 다시 읽지 않음
- 기기 알아보기: 사용자 에이전트로
  - Windows → exe
  - Android → apk
  - 리눅스 → 받기 구간으로 이동(아키텍처는 고르게 함, `uname -m` 안내)
  - macOS·iOS → "조작 기기는 Windows PC가 필요해요" + 받기 구간
- JS가 꺼져도 받기 구간의 릴리스 페이지 링크로 받을 수 있음

## 비목표

- 영어 페이지, 방문 분석, 따로 산 도메인
- 실행 파일을 Pages에 올리기. 파일은 계속 GitHub 릴리스에서 받음
- `release.yml` 바꾸기, 버전 없는 이름의 자산 더하기

## 빌더에게 맡김

- 앱 스크린샷: 홍보 영상 스틸(`marketing/video/out/stills/`)이나 앱 화면에서 몇 장 골라 줄여 씀
- 세부 문구, 간격, 반응형(폰 화면)
- 파비콘: 앱 아이콘 `src/Snapfield.App/Assets/snapfield.png`

## 사용자가 할 일

- 저장소 설정에서 Pages 소스를 "GitHub Actions"로 켜기 (AI가 대신하려면 승인 필요)
- README와 저장소 소개(homepage)에 링크 넣기는 페이지가 뜬 뒤
