---
type: convention
status: 사용 중
created: 2026-11-30
related: [shared/guides/releases.md, shared/architecture.md, shared/decisions/binary-fast-path.md, shared/issues/autostart-stale-version.md]
---

# 릴리스

## 빌드와 배포

- 버전 태그(`v*`)를 푸시하면 GitHub Actions(`release.yml`)가 테스트 후 빌드해 릴리스에 첨부함
- 자산은 모두 설치 과정 없는 단일 파일
- 태그는 `vX.Y.Z` 꼴만 씀. 태그 빌드는 exe 버전을 태그에서 가져오고, 꼴이 다르면 빌드가 실패함
- 태그를 푸시하면 Windows 앱이 새 버전으로 알림 (`shared/requirements/in-app-update.md`). 리눅스·안드로이드만 바뀐 릴리스도 exe 사용자에게 업데이트로 보임

| 자산 | 파일 이름 |
| --- | --- |
| exe | `Snapfield-vX.Y.Z.exe` |
| apk | `Snapfield-vX.Y.Z.apk` (CI 키스토어 서명, 덮어쓰기 업데이트) |
| linux | `Snapfield-Receiver-vX.Y.Z-linux-x64`, `Snapfield-Receiver-vX.Y.Z-linux-arm64` |
| mac | `Snapfield-Receiver-vX.Y.Z-macos-arm64`(Apple Silicon), `Snapfield-Receiver-vX.Y.Z-macos-x64`(Intel). 임시 서명(ad-hoc)만 있음 |

- mac 자산은 맥 러너의 `build-macos` 작업이 만들어 exe 작업 뒤에 붙임. Apple Silicon 실행 파일은 서명이 있어야 실행되는데 .NET 8 SDK는 맥에서만 서명함
- Play용 aab(`Snapfield-vX.Y.Z.aab`)는 릴리스에 붙이지 않음. 태그 빌드의 실행 결과물 `Snapfield-aab`로 남김
- aab와 apk는 같은 versionCode(실행 번호)로 빌드됨. 키스토어 비밀값이 없으면 aab 단계가 실패함
- `publish-play` 작업이 aab를 Play 비공개 테스트(alpha) 트랙에 올림 (`.github/scripts/play_upload.py`)
  - Play에 있는 버전 이후 `android/`가 바뀐 태그만 올림. exe·linux만 바뀐 태그는 Play를 건드리지 않음
  - 릴리스 노트는 `docs/release-notes/vX.Y.Z.md` 앞부분 500자(줄 단위)를 ko-KR로 넣음
  - 키는 `play` 환경의 `PLAY_SERVICE_ACCOUNT_JSON`. 없으면 경고만 남기고 넘어감 → Console에서 손으로 올림
  - 올린 뒤에도 Play 검토를 거쳐 테스터에게 감
  - 같은 실행을 다시 돌려도 됨. 이미 올라간 versionCode는 다시 올리지 않음

## 브랜치와 머지

- main에 직접 푸시하지 않음. 모든 변경은 브랜치 → PR → 소유자 머지 (`shared/decisions/main-pr-only-owner-merge.md`)
- 머지는 소유자(Q07K)만. AI는 사용자가 그 PR을 머지하라고 직접 말할 때만 머지함
- `v*` 태그는 소유자만 만들 수 있음. 머지된 main 커밋에 붙임
- main 머지는 설치 페이지(`site/`)를 바로 배포함. 앱 배포는 태그에서만

## 업데이트 카드에 보일 내용

- 태그를 내기 전에 `docs/release-notes/vX.Y.Z.md`를 만들어 함께 커밋함
- 사용자가 읽을 말로 짧은 불릿 몇 줄. 앱은 10줄, 한 줄 160자까지만 보여 줌
- 릴리스 빌드가 이 파일을 릴리스 본문 맨 위에 넣고, 앱의 업데이트 카드가 그 부분을 읽음
- 파일이 없으면 빌드는 경고만 남기고, 카드에는 릴리스 페이지 버튼만 보임
- 본문의 나머지 고정 문구는 `.github/release-body.md`

## 릴리스 히스토리 적는 법

- `shared/guides/releases.md`에 최신이 위로 오게 적음
- 버전 옆에 바뀐 자산을 괄호로 표기: `(exe)`, `(apk)`, `(linux)`, `(mac)`
- 표기되지 않은 자산은 함께 올릴 필요가 없음
- 원인과 고친 내용을 따로 남길 버그는 `shared/issues/`에 둠

## 호환이 깨질 때

- 통신 프로토콜이 바뀌어 구버전과 연결이 안 되면 ⚠ 표시와 함께 "조작·수신 기기를 함께 업데이트"라고 적음 (v0.13.9의 예)

## 실행 파일 이름

- 로그인 시 자동 실행은 릴리스 이름(`Snapfield-vX.Y.Z.exe`)인 exe만 가져감
- 소스 빌드(`Snapfield.App.exe`)와 이름을 바꾼 테스트 빌드는 가져가지 않음
- 창 안 업데이트는 새 exe를 릴리스 이름으로 받고, 다시 시작한 뒤 릴리스 이름인 이전 exe만 지움
- 릴리스 이름이 아닌 exe는 창 안에서 스스로 올리지 않음. 업데이트 버튼이 릴리스 페이지를 엶
