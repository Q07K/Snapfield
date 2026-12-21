---
type: issue
status: 해결
created: 2026-11-30
related: [shared/architecture.md, shared/guides/releases.md, shared/guides/install-guide.md, shared/decisions/run-as-admin.md, shared/conventions/release.md, shared/issues/firewall-rule-stale-exe.md]
---

# 로그인 시 자동 실행이 이전 버전을 띄우고 배터리에서 안 뜸

`shared/guides/releases.md`의 v0.16.11에서 뽑음.

## 겪은 일

- 업데이트 후 재부팅하면 이전 버전(과 그 버그)이 뜸
- 배터리로 켜면 자동 실행이 안 됨
- 전원을 뽑으면 앱이 꺼짐

## 원인

- 자동 실행 작업이 처음 켤 때의 exe(예: `Snapfield-v0.16.9.exe`)를 계속 가리킴
- 작업 스케줄러 기본값 그대로 등록됨
  - 배터리로 로그인하면 건너뜀
  - 전원을 뽑거나 3일이 지나면 Windows가 종료
  - 우선순위 '낮음'(BelowNormal)
- 트리거가 PC의 어느 계정 로그인에도 걸려 있었음

## 해결

- 앱이 시작할 때 작업이 가리키는 exe를 확인. 지금 실행 중인 릴리스 exe와 다르면 그 경로로 다시 등록
- 배터리에서도 시작, 중간에 종료되지 않음, 보통 우선순위
- 이전 버전이 만든 작업도 새 exe를 처음 실행할 때 고쳐짐
- 트리거를 이 사용자의 로그인으로 한정
- 고친 버전: v0.16.11 (exe, 2026-11-05)

## 다시 안 나게

- 자동 실행이 꺼져 있으면 건드리지 않음
- 릴리스 이름(`Snapfield-vX.Y.Z.exe`, 브라우저가 붙인 ` (1)` 포함)인 exe만 자동 실행을 가져감
- 소스 빌드(`Snapfield.App.exe`)와 이름을 바꾼 테스트 빌드는 가져가지 않음. 약속은 `shared/conventions/release.md`
