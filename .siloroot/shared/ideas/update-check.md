---
type: idea
status: 완료
created: 2026-11-30
related: [shared/roadmap.md, shared/requirements/in-app-update.md, shared/ideas/receiver-update-check.md, shared/ideas/breaking-update-notice.md, shared/ideas/desktop-code-signing.md, shared/guides/overview.md, shared/guides/install-guide.md]
---

# 새 버전 자동 확인과 업데이트 알림

`shared/guides/overview.md`의 "로드맵"에서 뽑음.

## 만들고 싶은 것

- 새 버전이 나오면 앱이 알아서 확인하고 알림
- 창 안에서 버튼으로 받아 새 버전으로 다시 시작

## 왜

- 지금은 릴리스 페이지에서 새 파일을 직접 받아 교체함
- 프로토콜이 바뀐 버전은 조작·수신 기기를 함께 올려야 해서 놓치면 연결이 끊김

## 정한 것

| 무엇 | 정한 것 |
| --- | --- |
| 만들지 | 만들기로 함. 때는 정하지 않음 (2026-11-30, 로드맵 "나중") |
| 시작 | Windows exe부터 만들기 시작 (2026-11-30, 로드맵 "지금"). 요구사항은 `shared/requirements/in-app-update.md` |
| 범위 | exe만 먼저. 안드로이드·리눅스 수신 앱은 `shared/ideas/receiver-update-check.md`로 나눔 |
| 방식 | 알림 뒤 버튼을 눌러야 받고 다시 시작함. 조용한 자동 업데이트는 하지 않음. 다시 시작할 때 연결이 몇 초 끊기기 때문 |
| 새 버전 확인 | GitHub 최신 릴리스 API를 로그인 없이 읽음. 실행 8초 뒤와 6시간마다. 설정에서 끌 수 있음 |
| 파일 검증 | GitHub가 릴리스 자산마다 기록하는 SHA-256(`digest`)과 크기를 대조. 해시 파일을 따로 올리지 않음. 해시가 없는 릴리스는 설치하지 않음 |
| 검증의 한계 | 해시도 같은 GitHub에서 받으므로 전송 중 손상·바꿔치기는 막아도 계정 탈취는 못 막음. 코드 서명(`shared/ideas/desktop-code-signing.md`)이 풀 문제 |
| 받는 자리 | 실행 중인 exe와 같은 폴더에 `Snapfield-vX.Y.Z.exe`로 받음. 버전이 든 파일 이름과 자동 실행 규칙(`shared/conventions/release.md`)을 그대로 따름 |
| 버린 것 | 같은 파일 이름에 덮어쓰기. 바로가기는 살지만 `Snapfield-v0.17.0.exe`가 0.17.1을 실행하게 되어 이름이 거짓이 됨 |
| 이전 exe | 새 버전이 뜬 뒤 지움. 릴리스 이름인 파일만 지우고 소스 빌드·진단 빌드·이름을 바꾼 빌드는 건드리지 않음 |
| 릴리스가 아닌 빌드 | 소스 빌드·진단 빌드·이름을 바꾼 빌드는 스스로 올리지 않고 릴리스 페이지를 엶. 올리면 자동 실행이 빌드 폴더로 옮겨지고 진단 빌드는 로그가 멈추기 때문 |
| 연결 복원 | 조작 기기는 연결돼 있던 수신 기기 전부를 다시 연결. "실행 시 마지막 연결 자동 복원"이 꺼져 있어도 업데이트 재시작은 복원함 |
| exe 버전 | CI가 태그에서 exe 버전을 가져옴. csproj 버전을 안 올린 태그가 같은 업데이트를 끝없이 권하는 일을 막음 |
| 호환이 깨지는 버전 알림 | 이번에 넣지 않음. `shared/ideas/breaking-update-notice.md`로 나눔 |

## 알려진 한계

- 이전 exe에 걸어 둔 바로가기나 작업 표시줄 고정은 파일이 지워져 끊김
- 리눅스·안드로이드만 바뀐 릴리스도 exe 사용자에게 업데이트로 보임 (태그마다 exe가 새로 빌드됨)
- 이 기능이 든 첫 버전(v0.17.1)까지는 직접 받아 설치해야 함
