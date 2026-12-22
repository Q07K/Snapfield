---
type: architecture
status: 사용 중
created: 2026-11-30
related: [shared/conventions/glossary.md, shared/conventions/release.md, shared/requirements/in-app-update.md, shared/decisions/physical-mm-plane.md, shared/decisions/binary-fast-path.md, shared/decisions/encrypted-transport-with-pairing-code.md, shared/decisions/run-as-admin.md, shared/decisions/linux-uinput-injection.md, shared/decisions/mac-quartz-event-injection.md, shared/design/mac-receiver.md, shared/issues/wheel-leak-to-controller.md, shared/issues/capture-freeze-on-receiver-hang.md, shared/issues/autostart-stale-version.md, shared/guides/overview.md]
---

# 시스템 개요

- 순수 로직과 플랫폼 코드를 나눈 모노레포
- 조작 기기(Windows PC 1대)가 수신 기기 여러 대에 접속하는 허브 구조
- 외부 서버 없이 같은 로컬 네트워크 안에서만 동작
- 용어는 `shared/conventions/glossary.md`

## 부품

| 부품 | 하는 일 |
| --- | --- |
| `src/Snapfield.Core` | Windows 의존성 없는 순수 C#. 좌표 변환(`Transforms`), 물리 배치 모델(`Model`, `Geometry`), 커서 라우팅과 경계 탐지(`Input`), 와이어 프로토콜과 발견, 리눅스·맥 수신이 함께 쓰는 수신 세션(`Net`), 배치·프리셋·설정 저장과 로그인 작업 정의(`Persistence`), 릴리스 읽기와 exe 내려받기·검증(`Update`) |
| `src/Snapfield.Platform` | Win32 쪽. 마우스·키보드 저수준 훅과 입력 엔진·주입(`Input`), 모니터 열거(`Monitors`), 네트워크 세션·클립보드 동기화·방화벽 규칙(`Net`) |
| `src/Snapfield.App` | WPF 단일 exe. 연결·모니터 배치·설정 3탭, 트레이, 기기 전환 띠와 착지 표시, 로그인 시 자동 실행, 창 안 업데이트 |
| `src/Snapfield.LinuxReceiver` | 리눅스 수신 데몬(콘솔). `/dev/uinput` 주입, 클립보드(wl-clipboard/xclip), 화면 크기 감지 |
| `src/Snapfield.MacReceiver` | 맥 수신 데몬(콘솔). Quartz 이벤트 주입, 클립보드(NSPasteboard), 화면 감지, 한/영 입력 소스 전환 |
| `android/` | Kotlin 수신 앱. 수신 서비스, 프로토콜 구현(`net`), 접근성 커서와 IME·한글 조합(`input`) |
| `tests/Snapfield.Core.Tests` | Core 단위 테스트. 맥 수신의 순수 로직과, 맥에서만 도는 네이티브 호출 테스트도 여기 있음 |
| `.github/workflows/` | `pr.yml`(PR 빌드·테스트), `release.yml`(태그 릴리스), `android.yml`(수동 APK 빌드), `pages.yml`(설치 페이지 배포) |
| `marketing/video/` | 홍보 영상(Remotion). 앱과 별개 |

## 흐름

- 커서 이동: 마우스 훅 → 픽셀을 mm 평면 좌표로 변환 → 경계 판정 → 넘어가면 상대 기기 픽셀로 변환해 전송 → 수신 기기가 주입
- 키 입력: 원격 조작 중 키보드 훅 → 커서가 있는 수신 기기로 전송
- 발견과 연결: 수신 기기가 UDP 비컨 방송(45655) → 조작 기기 목록에 표시 → TCP 접속(기본 45654) → 연결 코드로 인증하는 ECDH 핸드셰이크 → AES-256-GCM 세션
- 메시지: 커서·버튼·휠·키는 고정 바이너리, 나머지는 JSON
- 클립보드: 텍스트·이미지 양방향. PC 사이는 파일도
- 배치: 캔버스에서 드래그 → 저장 → 연결에 즉시 반영
- 릴리스: `v*` 태그 푸시 → 테스트 → exe·리눅스 x64/arm64·맥 arm64/x64·APK 빌드 → GitHub 릴리스 첨부
- 업데이트: 앱이 GitHub 최신 릴리스를 확인 → 헤더에 버튼 → 누르면 같은 폴더에 새 exe를 받아 SHA-256 대조 → 세션과 단일 실행 잠금을 내리고 새 exe 실행 → 새 exe가 연결을 다시 열고 이전 exe를 지움

## 고칠 때

- 와이어 프로토콜(핸드셰이크, 암호화, 메시지 인코딩)을 바꾸면: C# `Core/Net`과 `android/`의 Kotlin `net` 구현을 함께 고침. 리눅스·맥 수신 데몬은 Core를 참조하므로 같이 다시 빌드됨. 호환이 깨지면 `shared/conventions/release.md`의 안내 규칙을 따름
- 경계·라우팅 규칙을 바꾸면: Core 테스트와 배치 캔버스의 통과 표시(같은 규칙을 씀)를 함께 봄
- 수신 세션(`Core/Net/ReceiverSession.cs`)을 바꾸면: 리눅스와 맥 수신이 함께 바뀜. `ReceiverSessionTests`를 돌리고 두 플랫폼에서 확인
- 맥 수신의 주입이나 좌표를 바꾸면: `shared/decisions/mac-quartz-event-injection.md`, `shared/design/mac-receiver.md`를 먼저 읽음
- 훅 콜백 안의 처리를 바꾸면: `shared/issues/wheel-leak-to-controller.md`, `shared/issues/capture-freeze-on-receiver-hang.md`를 먼저 읽음
- 자동 실행을 바꾸면: `shared/decisions/run-as-admin.md`, `shared/issues/autostart-stale-version.md`를 먼저 읽음
- 릴리스 자산 이름이나 exe 버전 매기는 법을 바꾸면: `src/Snapfield.Core/Update/`와 `shared/requirements/in-app-update.md`를 함께 봄. 앱은 `Snapfield-vX.Y.Z.exe` 이름과 태그 버전으로 새 버전을 찾음. 설치 페이지의 자산 찾기(`site/lib.js`)도 같은 이름 꼴을 씀. 수신 데몬 자산 이름(`-linux-`, `-macos-`)을 바꾸면 `release.yml`과 `site/lib.js`를 함께 고침
- 설치·연결 절차나 문제 해결 안내가 바뀌면: `shared/guides/install-guide.md`와 설치 페이지(`site/index.html`)를 함께 고침. `main`에 `site/**`가 바뀌면 `pages.yml`이 `https://q07k.github.io/Snapfield/`에 배포함 (`shared/requirements/install-page.md`)
- 구조가 바뀌면: 이 문서를 같이 고침
