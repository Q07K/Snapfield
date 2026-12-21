---
type: issue
status: 해결
created: 2026-11-30
related: [shared/guides/releases.md, shared/decisions/physical-mm-plane.md, shared/issues/seam-crossing-pingpong.md]
---

# 경계를 넘을 때 대각선 방향 기기로 점프함

`shared/guides/releases.md`의 v0.15.0에서 뽑음.

## 겪은 일

- 경계를 넘으면 바로 옆이 아니라 순수 대각선 방향에 있는 기기로 커서가 점프함

## 원인

- 경계 너머 최근접 모니터를 고를 때 측면 거리 상한이 없었음

## 해결

- 최근접 모니터 선택에 측면 거리 상한을 둠
- 배치 캔버스의 통과 표시도 같은 규칙을 씀
- 고친 버전: v0.15.0 (exe, 2026-07-08)

## 다시 안 나게

- 라우팅 규칙과 캔버스 표시는 같은 규칙을 공유함. 한쪽만 고치지 않음
