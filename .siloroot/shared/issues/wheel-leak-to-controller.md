---
type: issue
status: 해결
created: 2026-11-30
related: [shared/guides/releases.md, shared/architecture.md, shared/issues/capture-freeze-on-receiver-hang.md]
---

# 원격 조작 중 무한휠이 조작 기기까지 스크롤함

`shared/guides/releases.md`의 v0.16.10에서 뽑음.

## 겪은 일

- 수신 기기 화면에서 무한휠(MX Master 프리스핀 등)을 돌리며 마우스를 살짝 움직임
- 조작 기기 화면도 잠깐씩 같이 스크롤됨

## 원인

- 원격 조작 중 이동이 들어올 때마다 훅 안에서 커서를 대기 위치로 되돌리는 주입(SendInput)을 했음
- 입력 보고 하나에 이동과 휠이 함께 실리면 이 주입이 Windows 훅 제한 시간(약 300ms)까지 멈춤
- Windows가 그 순간의 입력을 조작 기기로 그대로 넘김

## 해결

- 커서가 실제로 대기 위치를 벗어났을 때만 되돌림. 평소에는 훅 안에서 주입하지 않음
- 이동량을 실제 커서 위치 기준으로 계산. 입력이 한 번 새더라도 원격 커서가 튀지 않음
- 고친 버전: v0.16.10 (exe, 2026-11-05)

## 다시 안 나게

- 훅 콜백 안에서는 주입을 하지 않는 것을 기본으로 둠
