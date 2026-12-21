---
type: decision
status: 확정
created: 2026-11-30
related: [shared/architecture.md, shared/guides/install-guide.md, shared/guides/releases.md]
---

# 리눅스 수신은 커널 레벨 uinput으로 입력을 주입한다

`shared/guides/releases.md`의 v0.16.0~0.16.7에서 뽑음.

## 맥락

- 우분투 데스크톱을 평면 위 모니터로 만들어야 함
- Wayland와 X11 세션이 섞여 있음

## 정한 것

- `/dev/uinput` 가상 마우스·키보드로 주입
- GUI 앱이 아니라 터미널에서 실행하는 헤드리스 콘솔 데몬
- 키는 물리 위치 그대로 전달. 한/영 키는 리눅스 ibus 입력기가 처리
- 클립보드는 세션에 따라 선택: Wayland는 wl-clipboard 감시, X11은 xclip 1초 폴링 (v0.16.6)
- uinput 권한과 클립보드 패키지는 최초 실행 때 자동 설정을 제안 (v0.16.1, v0.16.5)
- 적용: v0.16.0 (2026-07-12). 정한 사람: 원문에 없음

## 버린 것

- 원문에 없음

## 근거

- 커널 레벨 주입이라 Wayland에서도 컴포지터와 무관하게 진짜 시스템 커서가 움직임
- udev `uaccess` 규칙이라 재로그인 없이 권한이 바로 적용됨

## 반영

- 코드: 반영됨. `src/Snapfield.LinuxReceiver` (x64, arm64)
- 문서: `shared/guides/install-guide.md` 3절

## 뒤에 고친 것

| 버전 | 내용 |
| --- | --- |
| v0.16.3 | ARM64 빌드 추가 |
| v0.16.4 | CRLF로 빌드된 자동 설정 스크립트가 `set: Illegal option -`으로 실패하던 버그 수정 |
| v0.16.7 | X11 클립보드 변경 감지를 내용 직접 확인으로 바꿈. 일부 환경에서 리눅스→PC 방향이 조용히 막히던 문제 해결 |
