---
type: decision
status: 확정
created: 2026-12-22
related: [shared/requirements/mac-receiver.md, shared/design/mac-receiver.md, shared/decisions/linux-uinput-injection.md, shared/decisions/physical-mm-plane.md]
---

# 맥 수신은 Quartz 이벤트로 주입하고 화면을 포인트로 알린다

`shared/requirements/mac-receiver.md`의 설계에서 나옴.

## 맥락

- 맥에는 리눅스의 uinput 같은 사용자 공간 가상 장치가 없음. 가상 HID 장치는 드라이버 확장과 Apple의 승인이 필요함
- 맥은 화면마다 배율이 달라도 모든 화면을 하나의 포인트 좌표로 이음. 픽셀 좌표는 화면마다 따로임
- Windows 키보드의 한/영 키 자리에 해당하는 키가 맥에는 없음

## 정한 것 (AI 제안, 사용자가 설계를 승인, 2026-12-21)

- 입력은 Quartz 이벤트(`CGEventPost`, HID 단계)로 넣음. 손쉬운 사용 권한이 필요함
- 화면의 위치와 크기를 포인트로 알림. Retina 화면은 배치 캔버스에 포인트 크기(예: 1512×982)로 보임
- 조합 키는 물리 위치 그대로: Ctrl→Control, Alt→Option, Win→Command (사용자, 2026-12-21)
- 한/영 키는 키를 보내지 않고 입력 소스를 직접 바꿈
- 화면 ID는 내장이면 `mac-builtin`, 외장이면 제조사·모델·일련번호로 만듦. 다시 꽂아도 배치가 유지됨

## 버린 것

| 안 | 버린 까닭 |
| --- | --- |
| 가상 HID 장치 | 드라이버 확장, 서명, Apple 승인이 필요함. 서명 없이 배포한다는 요구와 안 맞음 |
| 화면을 실제 픽셀로 알림 | 배율이 다른 화면이 섞이면 픽셀 좌표가 이어지지 않아 여러 화면을 한 공간에 놓을 수 없음 |
| Ctrl을 Command로 바꿔 보냄 | 사용자가 물리 위치를 고름. 리눅스 수신의 원칙과도 같음 |
| 한/영에 Control+Space를 보냄 | 사용자가 단축키를 바꾸거나 껐으면 동작하지 않음 |

## 근거

- 평면은 물리 크기(mm)로 잇기 때문에 포인트로 알려도 경계에서 커서 높이가 맞음 (`shared/decisions/physical-mm-plane.md`)
- 마우스 이벤트의 위치는 소수 포인트를 받지만 조작 기기는 정수 좌표를 보냄. Retina 화면에서 커서는 1포인트(2픽셀) 단위로 움직임
- 입력 소스 전환은 구현한 맥(MacBook Air, macOS 27, 한글 두벌식 + ABC)에서 두 방향 모두 확인함

## 반영

- 코드: `src/Snapfield.MacReceiver/` (`MacInjector.cs`, `MacScreens.cs`, `MacVkMap.cs`, `InputSource.cs`)
- 문서: `shared/design/mac-receiver.md`, `shared/architecture.md`
