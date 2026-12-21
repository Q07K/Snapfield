---
type: idea
status: 보류
created: 2026-11-30
related: [shared/roadmap.md, shared/ideas/update-check.md, shared/requirements/in-app-update.md, shared/guides/install-guide.md]
---

# 수신 앱 업데이트 알림 (안드로이드·리눅스)

`shared/ideas/update-check.md`에서 Windows exe만 먼저 만들기로 하면서 나눔.

## 만들고 싶은 것

- 안드로이드 수신 앱이 새 apk가 나오면 알리고 설치까지 이어 줌
- 리눅스 수신 데몬이 새 버전을 알리거나 스스로 바꿈

## 왜

- 수신 기기는 화면을 잘 보지 않아 새 버전을 놓치기 쉬움
- 조작 기기만 올라가면 프로토콜이 바뀐 버전에서 연결이 끊김

## 떠오른 생각

- 안드로이드: apk 설치는 "출처를 알 수 없는 앱" 허용과 설치 확인 화면을 거쳐야 함. 업데이트 뒤 접근성을 껐다 켜야 하는 문제도 있음 (`shared/guides/install-guide.md`)
- 리눅스: 화면 없는 콘솔 데몬이라 알릴 창이 없음. 조작 기기 화면에 "수신 기기 버전이 낮음"으로 보이는 쪽이 맞을 수 있음
- 조작 기기가 연결된 수신 기기의 버전을 알려면 핸드셰이크에 버전을 실어야 함

## 정한 것

| 무엇 | 정한 것 |
| --- | --- |
| 만들지 | 만들기로 함. 때는 정하지 않음 (2026-11-30, 로드맵 "나중") |
