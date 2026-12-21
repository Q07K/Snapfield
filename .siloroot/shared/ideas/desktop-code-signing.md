---
type: idea
status: 보류
created: 2026-11-30
related: [shared/requirements/play-store-release.md, shared/roadmap.md, shared/guides/overview.md, shared/guides/releases.md, shared/guides/install-guide.md, shared/decisions/run-as-admin.md]
---

# 데스크톱 exe 코드 서명

`shared/guides/overview.md`의 "로드맵"과 `shared/guides/releases.md`의 "남은 아이디어"에서 뽑음.

## 만들고 싶은 것

- Windows exe에 코드 서명

## 왜

- 서명이 없어 처음 실행할 때 SmartScreen 경고가 뜸 (기기당 한 번)
- 설치 가이드가 "추가 정보 → 실행"을 안내해야 함

- 2026-12-07: Play 비공개 테스트 테스터를 모으려는데, 서명 없는 exe라 설치를 꺼린다는 이야기가 나옴 (`shared/requirements/play-store-release.md`)

## 떠오른 생각

- 서명이 없으면 SmartScreen 평판이 파일마다 쌓임. 릴리스마다 새 파일이라 매번 처음부터 경고가 뜸
- 서명하면 평판이 인증서에 쌓여 다음 버전으로 이어짐. 서명해도 처음 몇 주는 경고가 뜰 수 있음 (2024년부터 EV 인증서도 바로 신뢰받지 못함)

| 방법 | 비용 | 조건 | 게시자 표시 |
| --- | --- | --- | --- |
| SignPath Foundation | 무료 | OSI 라이선스, 공개 저장소, CI 자동 빌드, MFA. LittleBigMouse도 씀. 신청했으나 "프로젝트 관심도가 낮음"으로 거절됨 (날짜 원문에 없음) | SignPath Foundation |
| Certum 오픈소스 인증서 | 클라우드 €49/년, 카드·리더 포함 €69 (2026-11 기준) | 비상업 오픈소스만. 신원 확인. 클라우드 키(SimplySign)는 휴대폰 OTP가 필요해 CI 자동 서명이 번거로움 | Open Source Developer, 본인 이름 |
| Azure Artifact Signing | 월 $9.99 | 개인은 미국·캐나다만 | 쓸 수 없음 |
| 일반 OV 인증서 | 연 수십만 원대 | 하드웨어 토큰이나 클라우드 키 | 본인 이름 |

- 저장소는 공개지만 라이선스 파일이 없음 (2026-12-07). SignPath를 쓰려면 라이선스부터 정해야 함
- Microsoft Store(MSIX)는 개인 등록 무료이고 스토어가 서명함. 다만 관리자 실행, 작업 스케줄러 자동 실행, 창 안 업데이트가 MSIX 제약과 부딪힘 (`shared/decisions/run-as-admin.md`)

## 정한 것

| 무엇 | 정한 것 |
| --- | --- |
| 만들지 | 만들기로 함. 때는 정하지 않음 (2026-11-30, 로드맵 "나중") |
