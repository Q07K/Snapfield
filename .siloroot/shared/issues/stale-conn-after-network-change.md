---
type: issue
status: 열림
created: 2026-12-13
related: [shared/issues/connect-button-no-response.md]
---

# 네트워크를 바꾼 뒤 다시 연결하면 커서가 수신 기기로 안 넘어감

## 겪은 일

- 2026-12-13, 조작 기기 GYU(노트북, v0.17.7 테스트 exe), 수신 기기 샰롯(SM-G998N)
- 00:56 Wi-Fi `new`(192.168.219.x)에서 앱을 켜고 샰롯(192.168.219.105)에 연결함
- 14:17 Wi-Fi `bigster-5G`(192.168.0.x)로 옮김. 앱은 그대로 둠
- 샰롯을 새 주소 192.168.0.44로 다시 연결함. TCP는 붙어 있음(Established, ping 11~100ms)
- 그런데 커서가 샰롯으로 안 넘어감
- 옛 주소 192.168.219.105로 SYN을 약 8초마다 계속 보냄(시간 초과 5초 + 재시도 3초)

## 원인

- 조작 기기는 연결(`Conn`)을 주소로 구분함. 옛 주소 연결과 새 주소 연결이 함께 남음
- 옛 연결도 한때 Hello를 받았기 때문에 `MachineId`가 "샰롯"으로 남아 있음
- `LinkFor(machineId)`는 목록에서 그 이름을 가진 첫 연결을 돌려줌. 먼저 만든 옛 연결이 걸림
  - 커서·버튼·키·Enter 메시지가 모두 죽은 링크로 감
  - `PeerLink.Send`는 닫힌 링크면 말없이 버림 → 폰은 아무것도 못 받음
- 옛 연결이 실패할 때마다 `OnDown`이 돎. `MachineId`가 "샰롯"이라 `ReleaseIfActive("샰롯")`가 커서를 집으로 끌어옴
- 코드: `src/Snapfield.Platform/Net/NetworkSession.cs`의 `LinkFor`, `OnDown`, `Connect`(같은 주소만 중복으로 봄)

## 해결

- 지금 당장: Snapfield를 껐다 켜고 192.168.0.44로 연결함. 새 프로세스에는 옛 주소 연결이 없음
- 코드 수정은 아직 안 함. 고칠 방향:
  - Hello로 이름을 알았을 때 같은 `MachineId`의 다른 연결이 있으면 옛 연결을 멈추고 목록에서 뺌
  - `LinkFor`는 `IsUp`인 연결만 고름

## 다시 안 나게

- 수정 뒤 확인: A 네트워크에서 연결 → Wi-Fi 바꿈 → 새 주소로 다시 연결 → 커서가 넘어가고, 옛 주소로 SYN을 더 보내지 않는지 봄
