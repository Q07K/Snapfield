---
type: requirement
status: 완료
created: 2026-12-05
related: [shared/ideas/install-page.md, shared/design/install-page.md, shared/roadmap.md, shared/guides/install-guide.md]
---

# 설치 페이지 (GitHub Pages)

## 문제

- 처음 보는 사람은 Snapfield가 뭔지 모른 채 GitHub 릴리스 페이지로 감
- 자산 목록에서 어느 파일을 받을지 헷갈림
- 설치 가이드가 저장소 안 마크다운이라 링크로 건네기 어려움

## 목표와 비목표

- 목표: 링크 하나로 소개 → 다운로드 → 설정 → 연결까지
- 목표: 접속 기기에 맞는 최신 파일을 버튼 하나로
- 비목표: 영어 페이지, 방문 분석, 따로 산 도메인, 릴리스 빌드 바꾸기
- 성공 기준: 처음 보는 사람이 릴리스 페이지를 거치지 않고 맞는 파일을 받음

## 거쳐 온 길

| 종류 | 문서 |
| --- | --- |
| 아이디어 | `shared/ideas/install-page.md` |
| 결정 | |
| 설계 | `shared/design/install-page.md` |
| 구현 계획 | `shared/plans/install-page.md` |
| 이슈 | |

## 결과

- 페이지를 만듦: `site/` (HTML·CSS·JS, 이미지 5개, 약 160KB)
- 시험: `node --test "tests/site/*.test.mjs"` 10개 통과
- 배포 워크플로: `.github/workflows/pages.yml`
- 로컬에서 확인함: Windows → exe, 안드로이드 → apk와 안드로이드 탭, API 실패 → 릴리스 페이지, 폭 375에서 가로 넘침 없음, 영상 클릭 재생

## 남은 일

- ~~커밋·푸시~~ 2026-12-05 `87d782c`로 main에 푸시함
- ~~Pages 켜기~~ 2026-12-05 소스 "GitHub Actions"로 켬
- ~~배포 확인·링크~~ 2026-12-05 첫 배포 성공(실제 주소에서 exe 버튼·이미지 확인). README 링크(`docs:` 커밋)와 저장소 homepage 설정
