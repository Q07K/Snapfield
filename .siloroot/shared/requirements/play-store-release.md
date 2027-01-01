---
type: requirement
status: 진행 중
created: 2026-12-07
related: [shared/ideas/play-store-release.md, shared/decisions/play-app-signing-google-key.md, shared/guides/play-store-listing.md, shared/roadmap.md, shared/guides/install-guide.md, shared/conventions/release.md, shared/decisions/android-keyboard-auto-switch.md, shared/issues/phone-rotation-not-detected.md]
---

# 안드로이드 수신 앱 Play 스토어 출시

## 문제

- apk 설치에 "출처를 알 수 없는 앱" 허용과 Play 프로텍트 검사 끄기가 필요함
- 업데이트도 사용자가 apk를 직접 다시 받아야 함

## 목표와 비목표

- 목표: Play 스토어에서 설치하고 자동 업데이트됨
- 목표: 같은 패키지 이름(`com.snapfield.receiver`)으로 게시
- 비목표: 기존 apk 설치본 위로 Play 업데이트. 앱 서명 키가 달라 지우고 다시 설치함 (`shared/decisions/play-app-signing-google-key.md`)
- 비목표: 유료화, 광고, 앱 내 결제
- 비목표: GitHub 릴리스 apk 배포 중단
- 성공 기준: 프로덕션 트랙에 게시되고, Play에서 설치한 앱이 자동 업데이트됨

## 진행 상황

| 단계 | 상태 |
| --- | --- |
| 개발자 계정 만들기 (개인, 판매자 아님) | 완료 |
| 계정 신원·주소 인증 | 초본 준비함 |
| Play Console 앱 만들기 (`com.snapfield.receiver`, 무료) | 완료 (2026-12-07) |
| 비공개 테스트 트랙(Alpha): 테스터 목록, 의견 URL, 대한민국 | 완료 (2026-12-07). 테스터 2명 |
| 코드: targetSdk 36, 포그라운드 서비스 유형, 접근성 고지 화면 | 구현·에뮬레이터 확인 (2026-12-07). PC 연결 조작·PrtSc 캡처 확인, PC 복사 19번에 "붙여넣음" 알림 0번. v0.17.4(7e5bb8d)로 릴리스. 아래 "코드 준비" |
| CI: aab 빌드, 업로드 키 | aab 빌드 확인 (v0.17.4 실행 47816423558, versionCode 74, targetSdk 36). apk와 같은 인증서(CN=Snapfield, RSA 2048, 2056년까지, SHA-256 `7ba57c26…796edf`). CI 키는 업로드 키. 앱 서명 키는 Google 키 (2026-12-07 확정). 태그 빌드에서 alpha 트랙 자동 업로드(`publish-play`, PR #1 d3517d4). 서비스 계정 키를 `play` 환경에 넣음(2026-12-07, 승인자 없음). 실제 업로드는 다음 안드로이드 태그에서 확인 |
| 앱 설정: 개인정보처리방침, 데이터 보안, 콘텐츠 등급 등 선언 10개 | 완료 (2026-12-07). 개인정보처리방침 `site/privacy.html` (5aa7610) |
| 접근성 API·포그라운드 서비스 선언 | 완료 (2026-12-07). 접근성: 용도 앱 기능, 민감한 정보 아니요, 고지 영상. 포그라운드 서비스: 외부 기기로 지속적인 데이터 전송, 시연 영상(YouTube 일부 공개) |
| 스토어 등록정보: 아이콘, 그래픽 이미지, 스크린샷, 설명 | 완료 (2026-12-07 Console에 저장). 문구·그래픽 원본 `shared/guides/play-store-listing.md` |
| 첫 비공개 테스트 출시 (74, 0.17.4) | 출시됨 (2026-12-07 22:36 제출 → 22:56 승인, 변경사항 14개). 카테고리 도구, 태그 도구·생산성·키보드. 의견 채널 GitHub Issues(이슈 템플릿 195db94) |
| 테스트 의견 반영 v0.17.5 | 커서 크기(밀도 맞춤, 보통·크게·아주 크게), 설정 화면 분리, 접근성·키보드 꺼짐 알림. GitHub 이슈 #2 #3, PR #5 머지(86971f7), v0.17.5 태그 (2026-12-08). 키보드 자동 전환(#4)과 앱 디자인도 함께 넣음. Play 접근성 신고 영상·설명 고쳐 제출 2로 검토 중 |
| 비공개 테스트 12명 14일 | 완료. 프로덕션 액세스가 나옴 |
| 프로덕션 액세스 신청, 게시 | 액세스 받음 (2027-01-01 알림 확인). 첫 프로덕션 출시로 78 (0.17.8)을 대한민국에 전체 출시로 제출함 (2027-01-01). 사전 검사 통과, Google 검토 중. 관리형 게시가 꺼져 있어 통과하면 바로 공개됨. 회전 수정: `shared/issues/phone-rotation-not-detected.md` |

## 코드 준비

- `compileSdk`·`targetSdk` 34 → 36. AGP 8.5.2 그대로 빌드됨
- 화면이 상태바·내비게이션 바 아래까지 그려짐(edge-to-edge). 바 높이만큼 여백을 두고, 스크롤한 내용은 상태바 아래에서 잘림
- 뒤로 키: Android 16에서 `onBackPressed()`가 불리지 않아 화면이 닫혔음. API 33+는 `OnBackInvokedCallback`으로 백그라운드로 보냄
- 포그라운드 서비스 유형 `connectedDevice`: `shared/decisions/android-fgs-connected-device.md`
- 접근성 고지: 설정 단계 2를 누르면 쓰는 이유를 보이고 "동의"를 받은 뒤에만 접근성 설정을 엶. 동의는 저장하고 다시 묻지 않음. 문구는 스토어 설명의 "접근성 서비스를 쓰는 이유"와 맞춤
- 접근성 서비스가 쓰지 않던 창 변경 이벤트 구독(`typeWindowStateChanged`)을 뺌
- CI: 태그 빌드에서 `bundleRelease`로 aab를 만들어 실행 결과물(`Snapfield-aab`)로 올림. GitHub 릴리스에는 붙이지 않음. 서명 키 비밀값이 없으면 실패함

## Play 앱 서명 키 (되돌릴 수 없음)

- Google이 만든 키(권장)를 그대로 씀: `shared/decisions/play-app-signing-google-key.md`
- CI 키스토어 키는 업로드 키가 됨. aab는 지금처럼 CI에서 서명해 올림
- Play 설치본과 GitHub apk는 서로 덮어 설치되지 않음

## 거쳐 온 길

| 종류 | 문서 |
| --- | --- |
| 아이디어 | `shared/ideas/play-store-release.md` |
| 결정 | `shared/decisions/android-fgs-connected-device.md`, `shared/decisions/play-app-signing-google-key.md`, `shared/decisions/main-pr-only-owner-merge.md` |
| 설계 | |
| 구현 계획 | |
| 이슈 | `shared/issues/phone-rotation-not-detected.md` |

## 결과

아직 없음.
