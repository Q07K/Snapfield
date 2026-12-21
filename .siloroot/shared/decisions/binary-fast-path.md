---
type: decision
status: 확정
created: 2026-11-30
related: [shared/architecture.md, shared/conventions/release.md, shared/guides/releases.md]
---

# 고빈도 입력 메시지를 고정 바이너리로 보낸다

`shared/guides/releases.md`의 v0.13.9에서 뽑음.

## 맥락

- 모든 메시지를 JSON으로 보냈음
- 커서 이동처럼 자주 나가는 메시지도 한 건에 약 45바이트

## 정한 것

- 커서, 버튼, 휠, 키 메시지는 고정 바이너리로 전송
- 나머지 메시지는 JSON 그대로
- 적용: v0.13.9 (2026-07-07). 정한 사람: 원문에 없음

## 버린 것

- 원문에 없음

## 근거

| 메시지 | 전 | 후 |
| --- | --- | --- |
| 커서 이동 | 약 45 B (JSON) | 9 B (바이너리) |

## 치른 값

- 구버전 수신 기기와는 첫 입력에서 연결이 끊김. 조작·수신 기기를 함께 올려야 함
- 안드로이드 수신 앱은 v0.15.1에서 이 경로를 다시 이해하도록 고침

## 반영

- 코드: 반영됨. C# `Core/Net`과 `android/`의 Kotlin 구현
- 문서: `shared/guides/install-guide.md`의 업데이트 경고와 문제 해결 표, `shared/conventions/release.md`의 "호환이 깨질 때"
