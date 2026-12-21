---
type: guide
status: 사용 중
created: 2026-12-07
related: [shared/requirements/play-store-release.md, shared/ideas/play-store-release.md, shared/guides/overview.md]
---

# Play 스토어 등록정보 문구

`shared/requirements/play-store-release.md`의 스토어 등록정보 단계에서 씀. Play Console → 사용자 늘리기 → 스토어 등록정보에 붙여 넣는 원본.

## 쓸 때 지킬 것

- 앱 이름 30자, 짧은 설명 80자, 자세한 설명 4,000자 이하
- "최고", "1위" 같은 홍보 문구와 다른 제품 이름은 넣지 않음 (Play 메타데이터 정책)
- Windows PC 앱이 있어야 동작한다는 점을 앞쪽에 밝힘
- 접근성 서비스와 키보드를 쓰는 이유를 설명에 둠. 접근성 API 심사에서 확인함
- 기능이 바뀌면 이 문서와 Console을 함께 고침

## 앱 이름

```
Snapfield
```

## 한국어 (ko-KR, 기본 언어)

짧은 설명 (47자, 2026-12-07 Console에 넣은 값)

```
PC 마우스, 키보드로 폰을 조작하세요. 커서를 화면 끝으로 밀면 폰으로 넘어갑니다.
```

자세한 설명 (1,260자)

```
Snapfield는 Windows PC의 마우스와 키보드로 안드로이드 폰·태블릿을 조작하게 해 주는 앱이에요. 폰을 책상 위 모니터 하나처럼 쓸 수 있어요.

PC 화면 끝으로 커서를 밀면 그대로 폰 화면으로 넘어가요. 폰에서는 클릭이 탭, 드래그가 스와이프, 휠이 스크롤이 되고, PC 키보드로 한글과 영문을 입력할 수 있어요.

■ 이런 걸 할 수 있어요
• 커서가 실제 크기 그대로 이어져요. 27인치 모니터와 6인치 폰이 나란히 있어도 커서가 실제 높이 그대로 넘어가요.
• PC 키보드로 폰에 입력해요. 한글 조합도 PC와 똑같이 돼요.
• 클립보드를 함께 써요. 텍스트와 이미지를 PC와 폰 사이에 복사·붙여넣기 할 수 있어요.
• PC에서 PrtSc를 누르면 폰 화면을 캡처해 PC 클립보드로 가져와요.
• Win 키는 홈, Esc는 뒤로 가기처럼 PC 키로 폰을 다뤄요.
• Ctrl 3번 연타면 언제든 PC로 돌아와요.

■ 필요한 것
• Windows 10/11 PC에 Snapfield Windows 앱 (무료, https://q07k.github.io/Snapfield/)
• PC와 폰이 같은 Wi-Fi 네트워크에 있어야 해요

■ 연결 방법
1. 폰에서 Snapfield를 열고 안내에 따라 접근성 서비스와 Snapfield 키보드를 켜요.
2. 폰 화면에 6자리 연결 코드가 떠요.
3. PC의 Snapfield에서 이 폰을 고르고 연결 코드를 입력하면 끝이에요.

■ 개인정보와 보안
• 계정, 로그인, 광고, 분석 도구가 없어요.
• 외부 서버를 거치지 않아요. 입력과 클립보드는 같은 네트워크의 내 기기끼리만, 종단 간 암호화(ECDH · AES-256-GCM)로 오가요.
• 연결 코드는 폰 화면에만 표시되고 네트워크로 보내지 않아요.

■ 접근성 서비스를 쓰는 이유
Snapfield는 PC에서 넘어온 커서를 폰 화면에 그리고, 클릭·드래그·스크롤을 탭과 제스처로 대신 수행하기 위해 접근성 서비스 API를 사용해요. PC 커서가 폰에 있는 동안 키보드를 Snapfield 키보드로 바꾸고, 커서가 떠나면 원래 키보드로 되돌릴 때도 이 API를 써요(설정에서 끌 수 있어요). PC에서 PrtSc를 누를 때만 화면을 캡처해 내 PC로 보내요. 화면 내용을 읽거나 저장하지 않으며, 어떤 데이터도 개발자나 제3자에게 보내지 않아요.

■ Snapfield 키보드를 쓰는 이유
PC에서 입력한 키를 폰에 입력하기 위한 키보드예요. 폰에서 직접 입력한 내용을 기록하거나 보내지 않아요.

개인정보처리방침: https://q07k.github.io/Snapfield/privacy.html
문의·버그 제보: https://github.com/Q07K/Snapfield/issues
```

## 영어 (en-US, 번역 추가)

짧은 설명 (75자)

```
Control your phone with your PC mouse and keyboard, across the screen edge.
```

자세한 설명 (2,211자)

```
Snapfield lets you control your Android phone or tablet with your Windows PC's mouse and keyboard. Your phone becomes one more screen on your desk.

Push the PC cursor off the edge of your screen and it moves onto the phone. On the phone, a click becomes a tap, a drag becomes a swipe and the mouse wheel scrolls. You can type on the phone with your PC keyboard.

■ What you can do
• Physical-size layout: even with a 27-inch monitor next to a 6-inch phone, the cursor crosses at the same real height.
• Type on the phone with your PC keyboard, including Korean input.
• Shared clipboard: copy and paste text and images between your PC and phone.
• Press PrtSc on the PC to capture the phone screen straight to the PC clipboard.
• PC keys work on the phone: Win goes Home, Esc goes Back.
• Tap Ctrl three times to jump back to your PC at any time.

■ What you need
• The free Snapfield app on a Windows 10/11 PC (https://q07k.github.io/Snapfield/)
• The PC and phone on the same Wi-Fi network

■ How to connect
1. Open Snapfield on the phone and turn on the accessibility service and the Snapfield keyboard when prompted.
2. A 6-digit pairing code appears on the phone.
3. In Snapfield on the PC, pick this phone and enter the code. Done.

■ Privacy and security
• No accounts, logins, ads or analytics.
• No external servers. Input and clipboard data travel only between your own devices on the same network, end-to-end encrypted (ECDH, AES-256-GCM).
• The pairing code is shown only on the phone and never sent over the network.

■ Why Snapfield uses the Accessibility Service
Snapfield uses the Accessibility Service API to draw the PC's cursor on the phone and to perform clicks, drags and scrolls as taps and gestures. While the PC cursor is on the phone it also uses the API to switch to the Snapfield keyboard, and switches back to your own keyboard when the cursor leaves (you can turn this off in settings). It captures the screen only when you press PrtSc on the PC, and sends that image to your own PC. It does not read or store screen content, and sends no data to the developer or any third party.

■ Why Snapfield includes a keyboard
The Snapfield keyboard types the keys you press on your PC. It does not record or send anything you type on the phone itself.

Privacy policy: https://q07k.github.io/Snapfield/privacy.html
Feedback and bug reports: https://github.com/Q07K/Snapfield/issues
```

## 스토어 설정

| 항목 | 값 |
| --- | --- |
| 앱 카테고리 | 도구 |
| 태그 | 원격 제어, 생산성 쪽에서 고름 (Console 목록에서 확인) |
| 이메일 | 스토어에 공개됨. 공개해도 되는 주소로 |
| 웹사이트 | `https://q07k.github.io/Snapfield/` |
| 개인정보처리방침 | `https://q07k.github.io/Snapfield/privacy.html` |

## 그래픽 자료

| 자료 | 규격 | 상태 |
| --- | --- | --- |
| 앱 아이콘 | 512×512 32비트 PNG, 1MB 이하 | 초안 `marketing/play-store/icon-512.png` (원본 `icon.html`, 런처 아이콘과 같은 모양) |
| 그래픽 이미지 | 1024×500 PNG·JPG | 초안 `marketing/play-store/feature-1024x500.png` (원본 `feature.html`) |
| 휴대폰 스크린샷 | 2~8장, 9:16 권장, 한 변 320~3,840px | 초안 4장 `marketing/play-store/screenshots/` (조작 중, 설정, 연결 코드, 연결됨). 에뮬레이터 화면 `raw/`를 `frame.html`로 감쌈 |

- 스크린샷은 1080×1920 에뮬레이터(AVD)에서 `adb exec-out screencap`으로 찍음. 조작 중 화면은 PC 앱에서 `127.0.0.1`로 연결(`adb forward tcp:45654 tcp:45654`)하고 커서를 넘겨서 찍음
- 스크린샷의 화면은 아직 릴리스 전 UI임. 출시 빌드에 같은 UI가 들어가야 함
- 다시 만들 때: 원본 HTML을 고친 뒤 Chrome 헤드리스로 같은 크기 스크린샷을 찍음. 아이콘은 RGB로 나오므로 `node marketing/play-store/to-rgba.cjs icon-512.png icon-512.png`로 RGBA로 바꿔 올림
