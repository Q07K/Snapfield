---
type: idea
status: 보류
created: 2026-11-30
related: [shared/roadmap.md, shared/ideas/update-check.md, shared/ideas/receiver-update-check.md, shared/requirements/in-app-update.md, shared/conventions/release.md, shared/decisions/binary-fast-path.md]
---

# 함께 올려야 하는 업데이트 알림

`shared/ideas/update-check.md`에서 창 안 업데이트를 만들면서 나눔.

## 만들고 싶은 것

- 통신 프로토콜이 바뀐 버전이면 업데이트 카드에 "수신 기기도 함께 업데이트"라고 알림

## 왜

- 조작 기기만 버튼으로 올리면 구버전 수신 기기와 연결이 안 됨 (v0.13.9의 예)
- 창 안 업데이트로 올리기가 쉬워져 이 실수도 쉬워짐

## 떠오른 생각

- 지금 GitHub 릴리스 본문은 CI의 고정 문구라 호환 여부가 들어 있지 않음. 앱이 읽을 표시가 없음
- 릴리스에 호환 정보를 싣는 방법이 먼저 필요함: 태그 주석, 저장소 안의 릴리스별 파일, 릴리스 자산 중 하나
- v0.17.2부터 릴리스마다 `docs/release-notes/vX.Y.Z.md`가 본문에 들어가고 카드에 보임. 여기에 ⚠ 줄을 적으면 글로는 알릴 수 있음. 눈에 띄는 경고 표시는 아직 없음
- 핸드셰이크에 프로토콜 버전을 넣으면 연결할 때 "버전이 달라 연결할 수 없음"이라고 정확히 말할 수 있음. 지금은 프로토콜 버전이 없음

## 정한 것

| 무엇 | 정한 것 |
| --- | --- |
| 만들지 | 만들기로 함. 때는 정하지 않음 (2026-11-30, 로드맵 "나중") |
