**다운로드**: 아래 `Snapfield-{tag}.exe`를 받아 실행하세요.
.NET 런타임이 내장된 포터블 단일 실행 파일이라 설치가 필요 없습니다.
v0.17.1 이상을 쓰고 있다면 앱 창 오른쪽 위의 **업데이트** 버튼으로 올릴 수 있습니다.

> 처음 실행 시 SmartScreen 경고가 뜨면 **추가 정보 → 실행**을 누르세요
> (코드 서명이 없는 exe라서 표시됩니다).

> 앱은 **관리자 권한으로 실행**됩니다 (실행 시 UAC 승인 1회) —
> 작업 관리자 등 관리자 권한 창 위에서도 원격 조작이 동작하기 위해 필요합니다.
> "로그인 시 자동 실행"을 켜면 부팅 후에는 UAC 없이 시작됩니다.

**리눅스 수신기**: `Snapfield-Receiver-*-linux-x64`(인텔/AMD) 또는
`Snapfield-Receiver-*-linux-arm64`(ARM64 — ASUS Ascent GX10, DGX Spark, 라즈베리파이 5 등) —
우분투 데스크톱(Wayland/X11)을 수신 기기로 만드는 콘솔 데몬.
`uname -m`이 `aarch64`이면 arm64 버전을 받으세요. `chmod +x` 후 실행하면
최초 1회 권한 설정을 스스로 제안합니다 (sudo 암호 1회, 재로그인 불필요).
README "리눅스 수신 기기" 절 참고.

**맥 수신기**: `Snapfield-Receiver-*-macos-arm64`(Apple Silicon) 또는
`Snapfield-Receiver-*-macos-x64`(Intel) — 맥을 수신 기기로 만드는 콘솔 데몬.
터미널에서 `xattr -d com.apple.quarantine <파일>` 과 `chmod +x <파일>` 후 실행하고,
처음에 묻는 **손쉬운 사용** 권한을 터미널 앱에 허용하세요 (서명이 없는 파일이라 필요한 절차입니다).
README "맥 수신 기기" 절 참고.
