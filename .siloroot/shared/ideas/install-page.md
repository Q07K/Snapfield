---
type: idea
status: 완료
created: 2026-12-05
related: [shared/requirements/install-page.md, shared/design/install-page.md, shared/roadmap.md, shared/guides/install-guide.md, shared/ideas/desktop-code-signing.md, shared/conventions/release.md]
---

# 설치 페이지 (GitHub Pages)

"사람들이 왜 이런 도구를 잘 안 쓰나"를 이야기하다 나옴. 설치 문턱을 낮추자는 생각.

## 만들고 싶은 것

- GitHub Pages에 올리는 한 장짜리 설치 페이지
- 접속한 기기를 보고 맞는 파일 버튼을 먼저 보여 줌
  - Windows → exe
  - Android → apk
  - 리눅스 → x64 / arm64 고르기 (`uname -m` 안내)
- 기기별 3단계 안내와 스크린샷
  - Windows: SmartScreen "추가 정보 → 실행", UAC
  - Android: 출처 허용, 제한된 설정 허용, 접근성·키보드 켜기
  - 리눅스: `chmod +x`, 실행
- 연결 안 될 때: 방화벽(수신 기기 인바운드 TCP 45654), Mouse Without Borders 같이 켜짐, 2.4GHz Wi-Fi
- 홍보 영상(`marketing/video/`) 넣기

## 왜

- 지금은 GitHub 릴리스 페이지로 바로 보냄
- 처음 보는 사람에게 자산 목록, "Source code" 압축 파일이 헷갈림
- 어느 파일을 받을지 사용자가 골라야 함
- 설치 가이드가 저장소 안 마크다운이라 공유할 링크로 쓰기 어려움

## 떠오른 생각

- 자산 이름에 버전이 들어가 `releases/latest/download/` 고정 주소를 못 씀
  - 페이지 JS가 GitHub API(`releases/latest`)로 최신 자산 주소를 가져오는 쪽이 간단함 (비로그인 IP당 시간 60회)
  - 버전 없는 이름의 exe를 릴리스에 더하는 방법은 쓰지 않음. 자동 실행·창 안 업데이트가 릴리스 이름 exe만 다룸 (`shared/conventions/release.md`)
- 페이지가 못 없애는 문턱: SmartScreen, Play 프로텍트, 제한된 설정. 페이지는 안내만 쉽게 함
  - SmartScreen은 코드 서명(`shared/ideas/desktop-code-signing.md`)으로 없앰
- Pages 무료 조건: 공개 저장소
- 소스 위치 후보: `docs/` 폴더 또는 `gh-pages` 브랜치. 배포는 Actions

## 정한 것

| 무엇 | 정한 것 |
| --- | --- |
| 만들지 | 만들기로 함 (2026-12-05, 로드맵 "지금"). 요구사항 `shared/requirements/install-page.md` |
| 대상 | 처음 보는 사람, 소개부터 |
| 분위기 | 시안 A(앱 분위기, 첫 화면에 영상). 영상은 YouTube `IJqIrBOyuyI` |
