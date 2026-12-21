---
type: decision
status: 확정
created: 2026-11-30
related: [shared/architecture.md, shared/guides/releases.md, shared/guides/install-guide.md, shared/issues/autostart-stale-version.md, shared/ideas/desktop-code-signing.md]
---

# Windows 앱을 관리자 권한으로 실행한다

`shared/guides/releases.md`의 v0.15.0에서 뽑음.

## 맥락

- 관리자 창(작업 관리자, 관리자 명령창 등)에 포커스가 있으면 후킹과 주입이 막힘(UIPI)
- 그 순간 원격 조작이 죽음

## 정한 것

- 앱을 관리자 권한으로 실행. 실행할 때 UAC 1회
- 로그인 시 자동 실행은 레지스트리 Run 키 대신 작업 스케줄러 로그온 작업으로 등록. 부팅 후에는 UAC 없이 관리자로 시작
- 기존 Run 키 등록은 첫 실행 때 자동으로 옮김
- 적용: v0.15.0 (2026-07-08). 정한 사람: 원문에 없음

## 버린 것

- 원문에 없음

## 근거

- 관리자 권한 창 위에서도 원격 조작이 끊기지 않게 하려면 앱도 같은 권한이어야 함

## 반영

- 코드: 반영됨 (v0.15.0). 작업 스케줄러 설정 보완은 `shared/issues/autostart-stale-version.md`
- 문서: `shared/guides/install-guide.md` 1절과 문제 해결 표
- 수신 쪽에서 주입이 막히면 상태 메시지로 원인을 안내 (v0.16.8)
