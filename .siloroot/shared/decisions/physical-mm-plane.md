---
type: decision
status: 확정
created: 2026-11-30
related: [shared/architecture.md, shared/guides/overview.md, shared/issues/seam-crossing-pingpong.md, shared/issues/diagonal-jump-routing.md]
---

# 화면을 픽셀이 아니라 실제 크기(mm) 평면으로 다룬다

`shared/guides/overview.md`의 "핵심 아이디어"에서 뽑음.

## 맥락

- 기존 공유 도구는 픽셀 좌표로 화면을 이음
- 해상도·배율이 다른 모니터가 섞이면 경계에서 커서가 엉뚱한 높이로 튐

## 정한 것

- 모든 화면을 실제 크기 그대로 하나의 mm 좌표 평면에 배치
- 커서 이동은 `픽셀 → mm 평면 → 상대 기기 픽셀` 세 단계로 변환
- 떨어져 있는 기기 사이의 간격도 평면 위 거리 그대로 건너뜀
- 정한 사람과 날짜: 원문에 없음. v0.1(좌표계 모델)부터 적용

## 버린 것

- 픽셀 좌표로 화면을 잇는 방식

## 근거

- 4K와 FHD, 27인치 모니터와 6인치 폰이 섞여도 경계에서 커서 높이가 실제 그대로 이어짐

## 반영

- 코드: 반영됨. `src/Snapfield.Core`의 `Transforms`, `Model`, `Geometry`
- 문서: `shared/architecture.md`, `shared/guides/overview.md`
