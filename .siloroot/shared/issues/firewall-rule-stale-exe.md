---
type: issue
status: 해결
created: 2026-11-30
related: [shared/guides/releases.md, shared/guides/install-guide.md, shared/issues/autostart-stale-version.md]
---

# 업데이트하면 기기 발견이 안 됨

`shared/guides/releases.md`의 v0.12에서 뽑음.

## 겪은 일

- 새 버전 exe로 바꾼 뒤 같은 네트워크의 기기가 발견되지 않음

## 원인

- 방화벽 규칙이 업데이트마다 옛 exe 경로를 가리킴

## 해결

- 규칙의 경로를 검사해 다르면 재등록
- 서브넷 브로드캐스트 추가
- 고친 버전: v0.12

## 다시 안 나게

- exe 경로에 묶인 등록은 시작할 때 지금 경로와 맞는지 확인함
- 같은 꼴의 문제가 자동 실행에서도 났음: `shared/issues/autostart-stale-version.md`
