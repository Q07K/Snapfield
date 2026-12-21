---
type: idea
status: 진행 중
created: 2026-12-06
related: [shared/requirements/play-store-release.md, shared/roadmap.md, shared/guides/install-guide.md, shared/ideas/receiver-update-check.md, shared/conventions/release.md]
---

# 안드로이드 수신 앱 Play 스토어 등록

apk 설치가 어렵다는 이야기에서 나옴 (2026-12-06). 2026-12-07 만들기 시작함: `shared/requirements/play-store-release.md`

## 만들고 싶은 것

- 안드로이드 수신 앱을 Google Play에 올려 스토어에서 설치·업데이트되게 함

## 왜

- 지금 apk 설치는 "출처를 알 수 없는 앱" 허용과 Play 프로텍트 검사 끄기를 거쳐야 함 (`shared/guides/install-guide.md` 2-1)
- 업데이트도 사용자가 apk를 다시 받아야 함. 스토어면 자동 업데이트됨 (`shared/ideas/receiver-update-check.md`의 안드로이드 쪽이 함께 풀림)
- 2027년부터 Play 밖 설치도 개발자 인증이 필요해짐. 어차피 Google 개발자 계정과 인증은 필요해짐

## 가능 여부

- 가능함. 원격 조작 앱(TeamViewer QuickSupport, AnyDesk 등)도 접근성 API로 입력을 넣고 Play에 있음
- 다만 심사가 까다로운 권한을 세 가지 씀

| 권한 | Play 요구 | 걸리는 점 |
| --- | --- | --- |
| 접근성 서비스(`canPerformGestures`, `canTakeScreenshot`) | 접근성 도구가 아니면 앱 안 고지·동의 화면과 Play Console 선언서. 쓰는 이유 영상 | 심사 거절 위험이 가장 큼. 선언과 실제 쓰임이 다르면 계정 정지까지 감 |
| 입력기(IME) | 키 입력을 다루므로 개인정보처리방침과 데이터 보안 양식 | 키를 저장·전송하지 않는다는 설명 필요 |
| 포그라운드 서비스 `dataSync` | 서비스 유형 선언서 | 계속 대기하는 수신 서비스는 `dataSync` 용도와 맞지 않음. targetSdk 35부터 하루 6시간 제한 |

## 해야 할 일

- 개발자 계정: 개인 계정 $25. 2023-11-13 이후 만든 개인 계정은 테스터 12명이 14일 연속 참여한 비공개 테스트를 거쳐야 정식 출시 가능. 조직 계정은 면제지만 D-U-N-S 번호 필요
- targetSdk: 지금 34. 2026-08-31부터 새 앱은 36이어야 함
- 포그라운드 서비스 유형을 `connectedDevice`나 `specialUse`로 바꾸고 동작 확인
- 접근성 고지·동의 화면을 앱에 더함
- 선언서용 시연 영상, 개인정보처리방침 페이지(설치 페이지와 같은 GitHub Pages에 둘 수 있음)
- 배포 형식: Play는 aab만 받음. CI에 aab 빌드 추가
- 서명: Play 앱 서명에 지금 CI 키스토어를 올리면 기존 apk 사용자도 Play 업데이트로 이어짐. Google이 새 키를 만들게 두면 기존 설치본을 지워야 함

## 떠오른 생각

- 개발자 계정은 만들었고 주소 인증이 남음 (2026-12-06). 우편 청구서가 없으면 정부24 주민등록표 등본(온라인 발급 PDF)이 후보. 선택 발급으로 추가 항목을 모두 끄고 발급함. 손으로 가린 문서는 위조로 볼 수 있어 쓰지 않음. 이름·주소가 결제 프로필과 같아야 함
- 비공개 테스트 12명을 모으기 어려우면 Play 등록 전에 설치 안내를 더 쉽게 만드는 쪽이 먼저일 수 있음
- Galaxy Store도 후보. 접근성 사용 심사는 따로 있음

## 정한 것

| 무엇 | 정한 것 |
| --- | --- |
| 계정 | 개인 계정, 판매자 아님 (2026-12-07) |
| 패키지 이름 | `com.snapfield.receiver` 그대로. 기존 apk에서 Play 업데이트로 이어지게 |
| 데이터 보안 선언 | 수집·공유 없음. 입력·클립보드는 내 기기끼리 종단 간 암호화로만 오가고 개발자 서버가 없음. Google의 종단 간 암호화 예외에 해당 (`shared/decisions/encrypted-transport-with-pairing-code.md`). 발견 비컨의 기기 이름은 같은 네트워크에만 방송됨 |
| 타겟층 | 13~15세, 16~17세, 18세 이상. 13세 미만을 빼서 가족 정책을 피함. 18세 이상만 고르면 Play가 미성년자에게 앱을 제한할 수 있다고 Console이 안내해서 청소년도 넣음 |
| 로그인 세부정보 | "예". 연결 코드(일회용 PIN)와 Windows PC(다른 기기)가 있어야 핵심 기능이 동작함. 검토자에게 연결 절차와 시연 영상을 안내함 |
| 광고·광고 ID·정부·금융·건강 | 모두 없음 |
