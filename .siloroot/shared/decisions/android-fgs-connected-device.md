---
type: decision
status: 확정
created: 2026-12-07
related: [shared/requirements/play-store-release.md, shared/ideas/play-store-release.md]
---

# 안드로이드 수신 서비스의 포그라운드 서비스 유형은 connectedDevice

`shared/requirements/play-store-release.md`의 코드 준비 단계(targetSdk 36)에서 나옴.

## 맥락

- 수신 서비스(`ReceiverService`)는 PC 연결을 기다리며 계속 도는 포그라운드 서비스
- 지금까지 유형은 `dataSync`
- `dataSync`는 데이터 전송용. Android 15부터 하루 6시간 제한이 있어 오래 켜 두는 수신 대기와 맞지 않음
- Play Console은 aab를 올리면 포그라운드 서비스 유형마다 쓰는 이유를 선언하게 함

## 정한 것 (Claude 제안, 사용자가 v0.17.4 릴리스로 승인, 2026-12-07)

- 유형을 `connectedDevice`로 바꿈
- 권한 `FOREGROUND_SERVICE_CONNECTED_DEVICE`를 더하고 `FOREGROUND_SERVICE_DATA_SYNC`를 뺌
- Android 14부터 이 유형은 네트워크·Wi-Fi 권한 목록 중 하나가 있어야 시작됨. `CHANGE_NETWORK_STATE`(일반 권한, 묻지 않음)를 더함
- `startForeground`에 유형을 명시함 (API 29+)

## 버린 것

| 안 | 버린 까닭 |
| --- | --- |
| `dataSync` 유지 | 용도가 다르고 Android 15부터 하루 6시간 제한 |
| `specialUse` | 하위 유형 설명을 따로 달아야 하고 심사가 더 까다로움. 외부 기기(PC)와 네트워크로 이어진 상태라는 설명이 `connectedDevice`에 그대로 맞음 |

## 근거

- 에뮬레이터(Android 16, API 36)에서 수신 시작 → `isForeground=true`, `types=0x10`(connectedDevice). SecurityException 없음

## 반영

- 코드: `android/app/src/main/AndroidManifest.xml`, `ReceiverService.kt` (v0.17.4, 7e5bb8d)
- 문서: Play Console 포그라운드 서비스 선언 완료 (2026-12-07, "외부 기기로 지속적인 데이터 전송", 시연 영상)
