---
type: design
status: 확정
created: 2026-12-22
related: [shared/requirements/mac-receiver.md, shared/decisions/mac-quartz-event-injection.md, shared/decisions/linux-uinput-injection.md, shared/architecture.md, shared/conventions/release.md, shared/issues/clipboard-echo-loop.md]
---

# 맥 수신 기기 설계

`shared/requirements/mac-receiver.md`의 설계. 맥을 평면 위의 모니터로 만드는 터미널 데몬.

## 견준 방식

| 안 | 내용 | 결과 |
| --- | --- | --- |
| A | 리눅스 수신을 본떠 새 프로젝트. 세션 코드는 복사 | 버림. 세션이 둘이 되어 하트비트 같은 수정을 두 번 해야 함 |
| B | 세션을 Core로 옮기고 맥은 플랫폼 부분만 구현 | 고름 |
| C | Swift 네이티브로 새로 작성 | 버림. 프로토콜 구현이 C#, Kotlin에 이어 셋이 됨 |

## 구조

- `ReceiverSession`을 `src/Snapfield.Core/Net/`으로 옮김. 주입과 클립보드는 인터페이스로 받음
  - `IInputInjector`: `MoveTo`, `Button`, `Wheel`, `Key`, `ReleaseAll`
  - `IReceiverClipboard`: `TextChanged`, `ImageChanged`, `Status`, `Apply`, `ApplyPng`
- 연결 코드 저장과 로컬 IP 찾기는 `ReceiverHost`로 옮김. 리눅스의 `receiver.json`은 꼴이 그대로라 리눅스에 저장된 코드가 유지됨
- 리눅스 수신: `UinputInjector`, `LinuxClipboard`가 인터페이스를 구현. 동작은 그대로
- 맥 수신: `src/Snapfield.MacReceiver` (.NET 8 콘솔, `osx-arm64`·`osx-x64`)

## 맥 수신의 부품

| 파일 | 하는 일 |
| --- | --- |
| `Program.cs` | 옵션, 권한 확인, 시작 안내. 주 스레드는 작업 큐를 돎 |
| `MacInjector.cs` | Quartz 이벤트로 커서·버튼·휠·키를 넣음 |
| `MacClipboard.cs` | NSPasteboard로 텍스트·이미지를 읽고 씀 |
| `MacScreens.cs` | 화면의 위치, 크기, 물리 크기(mm)를 읽음 |
| `MacVkMap.cs` | Windows 키 코드 → 맥 키 코드 |
| `InputSource.cs` | 한/영: 입력 소스를 한글↔영문으로 바꿈 |
| `InputMath.cs` | 휠 누적(`WheelSteps`), 클릭 횟수(`ClickTracker`), 반복 누름 거르기(`PressOnce`) |
| `Native.cs` | CoreGraphics, CoreFoundation, Objective-C 런타임 선언 |
| `MenuBar.cs` | 앱 묶음으로 실행했을 때의 메뉴 막대 항목 |
| `MainThread.cs` | 주 스레드에서 해야 하는 일을 넘기는 큐 |

## 세부

- 좌표: 화면을 포인트 단위로 알림. 까닭은 `shared/decisions/mac-quartz-event-injection.md`
- 드래그: 버튼을 누른 채 움직이면 이동이 아니라 그 버튼의 드래그 이벤트로 보냄. 그러지 않으면 선택과 창 끌기가 따라오지 않음
- 더블클릭: 같은 버튼을 0.5초 안에 4포인트 안에서 다시 누르면 클릭 횟수를 올려 이벤트에 실음
- 휠: Windows 델타 40당 한 줄(한 칸 120 = 세 줄). 남는 값은 누적하고 방향이 바뀌면 버림. 가로는 부호를 뒤집음
- 조합 키: 눌린 조합 키를 추적해 모든 키·마우스 이벤트에 실음. 그래야 Shift+클릭, Command+클릭이 됨
- 키 반복: 눌린 키의 다시 누름은 자동 반복으로 표시. 조합 키는 반복하지 않음
- 한/영: 키를 보내지 않고 입력 소스를 바꿈. 길게 눌러 반복된 누름은 무시하고 첫 누름에만 바꿈(`PressOnce`). 한/영 전용 키는 뗌이 따로 오지 않을 수 있어, 1.2초 넘게 지났거나 그 사이 다른 키를 눌렀으면 새 누름으로 봄. 영문 자판이면 한글 입력기로, 아니면 ABC나 U.S.로. 입력 소스 호출은 주 스레드에서만 함
- 클립보드: 변경 알림이 없어 0.5초마다 변경 횟수를 봄. 글과 그림이 함께 있으면 글을 보냄(Windows와 같은 순서). TIFF는 PNG로 바꿈. 되돌아온 내용은 `ClipboardEcho`로 거름. 연결이 없을 때 복사한 것은 보낸 것으로 기억하지 않음. 그래야 다시 연결한 뒤 같은 것을 복사하면 감
- `--no-clipboard`: 세션에 클립보드를 넘기지 않아 양방향 모두 꺼짐. 리눅스 수신도 같음
- 기기 이름: 첫 실행 때 맥의 LocalHostName을 `receiver.json`의 `Name`에 저장해 계속 씀. 조작 기기가 이 이름으로 배치를 찾는데, 호스트명은 DHCP나 DNS에 따라 바뀔 수 있음. `--name`이 우선하고, 준 이름은 저장하지 않음
- `--mm`: 첫 연결 전에만 뜻이 있음. 그 뒤에는 조작 기기가 저장한 크기를 씀
- 권한: 시작할 때 손쉬운 사용 권한을 확인. 없으면 시스템 창을 띄우고, 설정 위치를 안내하고, 허용될 때까지 기다림
- 끊기거나 조작 기기가 떠나면 눌린 키와 버튼을 모두 뗌. 보통 키를 먼저, 조합 키를 나중에
- `--check`: 화면, 권한, 입력 소스만 보여 주고 끝냄. 권한 창을 띄우지 않고 아무것도 넣지 않음

## 앱 묶음 (2026-12-22에 더함)

사용자가 터미널 대신 더블클릭으로 실행하기를 원해서 더함. 같은 실행 파일을 `.app`으로 감싼 것.

- 실행 파일 경로에 `.app/Contents/MacOS/`가 있으면 앱 모드로 시작함. 터미널에서 실행하면 지금까지와 같은 데몬
- 화면은 메뉴 막대 항목 하나: 상태, 연결 코드, IP와 포트, 종료. 창과 Dock 아이콘은 없음 (`LSUIElement`)
- `MenuBar.cs`가 Objective-C 런타임으로 만듦. AppKit이 주 스레드를 쓰므로 한/영 전환과 메뉴 갱신은 주 디스패치 큐로 보냄 (`MainThread.UseDispatchQueue`)
- 손쉬운 사용 권한은 터미널이 아니라 "Snapfield Receiver" 앱에 줌. 임시 서명이라 맥이 권한을 빌드마다 따로 봄. 새 버전으로 바꾸면 다시 허용해야 함
- 출력은 `~/Library/Logs/Snapfield/receiver.log`에 씀. 실행할 때마다 새로 씀
- 만드는 법: `scripts/make-mac-app.sh [rid] [version] [output-dir]`. 묶음 정보는 `src/Snapfield.MacReceiver/app/Info.plist`
- 아직: 릴리스 자산으로 붙이기(zip), 설치 페이지와 설치 가이드, 앱 아이콘, 로그인 시 자동 실행

## 넣지 않은 것

- 볼륨·미디어 키: 맥은 일반 키 이벤트로 받지 않음
- CapsLock 상태 바꾸기: 키 이벤트는 가지만 맥이 잠금 상태를 바꾸지 않을 수 있음
- 화면 구성이 바뀔 때 다시 알리기: 모니터를 꽂거나 뽑으면 데몬을 다시 실행

## 릴리스

- 자산: `Snapfield-Receiver-vX.Y.Z-macos-arm64`, `Snapfield-Receiver-vX.Y.Z-macos-x64`
- `release.yml`에 `build-macos` 작업(맥 러너). Apple Silicon 실행 파일은 임시 서명이라도 있어야 실행되는데, .NET 8 SDK는 맥에서 빌드할 때만 서명함
- 서명은 임시 서명(ad-hoc)뿐. 브라우저로 받은 파일은 격리 표시를 풀어야 실행됨: `xattr -d com.apple.quarantine`

## 테스트

- `ReceiverSessionTests`: 가짜 주입·클립보드로 실제 링크를 루프백에 붙여 Hello 응답, 입력 전달, 떠날 때와 끊길 때 키 떼기, 클립보드 양방향을 봄
- `MacReceiverTests`: 키 코드 표, 휠 누적, 클릭 횟수, 한/영 대상 고르기
- `MacNativeTests`: 맥에서만 실제 API를 부름. 화면 감지, 입력 소스 읽기, 이벤트 만들기(보내지는 않음), 따로 만든 pasteboard로 클립보드 왕복
- 손으로 볼 것: 실제 주입(커서, 드래그, 더블클릭, 휠, 조합 키, 한/영), Intel 맥, 여러 화면
