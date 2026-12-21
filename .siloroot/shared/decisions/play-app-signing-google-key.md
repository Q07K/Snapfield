---
type: decision
status: 확정
created: 2026-12-07
related: [shared/requirements/play-store-release.md, shared/conventions/release.md]
---

# Play 앱 서명 키는 Google이 만든 키를 씀

`shared/requirements/play-store-release.md`의 첫 비공개 테스트 출시 준비에서 나옴.

## 맥락

- Play 앱 서명: Google이 앱 서명 키를 보관하고, 올린 aab로 사용자용 apk를 서명함
- 앱을 만들 때 Console이 Google 키를 이미 만들어 둠 (SHA-256 `42:27:3B…FE:7F:B5:26`, 설치 0%)
- GitHub 릴리스 apk는 CI 키스토어 키로 서명함 (SHA-256 `7B:A5:7C:26…79:6E:DF`)
- 앱 서명 키는 첫 버전을 올린 뒤 바꿀 수 없음

## 정한 것 (사용자, 2026-12-07)

- 앱 서명 키는 "Google에서 앱 서명 키를 관리 및 보호하도록 허용(권장)" 그대로 씀
- CI 키스토어 키는 업로드 키가 됨 (첫 aab를 서명한 키)
- GitHub 릴리스 apk 배포는 계속함. 서명 키는 지금 CI 키 그대로

## 버린 것

| 안 | 버린 까닭 |
| --- | --- |
| CI 키를 앱 서명 키로 업로드 (PEPK) | 기존 apk 사용자가 지우지 않고 Play 업데이트를 받는 길은 열리지만, 지금 apk 사용자가 적어 다시 설치해도 됨. 권장 옵션의 양자 컴퓨팅 대비(베타)를 씀 |

## 따라오는 일

- 기존 apk 사용자가 Play로 옮기려면 앱을 지우고 Play에서 설치해야 함. 연결 코드와 접근성 설정을 다시 함
- Play 설치본과 GitHub apk는 서로 위에 덮어 설치되지 않음. 바꾸려면 지우고 설치
- 설치 안내(`shared/guides/install-guide.md`)에 위 내용을 적어야 함. Play 게시 뒤

## 근거

- Console 앱 서명 페이지: 앱 서명 키 "사용 중", 설치한 사용자 0%, 출시 없음

## 반영

- Play Console: 권장 옵션 유지 (2026-12-07)
- 요구사항: `shared/requirements/play-store-release.md` 목표·"Play 앱 서명 키" 절 고침
- 설치 안내: 아직 (Play 게시 뒤)
