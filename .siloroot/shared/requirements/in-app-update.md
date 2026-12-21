---
type: requirement
status: 완료
created: 2026-11-30
related: [shared/ideas/update-check.md, shared/ideas/receiver-update-check.md, shared/ideas/breaking-update-notice.md, shared/roadmap.md, shared/conventions/release.md, shared/issues/autostart-stale-version.md, shared/issues/firewall-rule-stale-exe.md, shared/decisions/run-as-admin.md]
---

# 창 안에서 업데이트 (Windows exe)

## 문제

- 새 버전이 나와도 앱은 알려 주지 않음
- 올리려면 GitHub 릴리스 페이지에서 exe를 받아 기존 파일과 바꿔야 함
- 새 버전이 나온 줄 모르고 옛 버전을 계속 쓰게 됨

## 목표와 비목표

- 목표: 새 릴리스가 나오면 창 안에서 알리고, 버튼 한 번으로 받아서 새 버전으로 다시 시작
- 목표: 받은 파일이 릴리스의 exe와 같은지 확인한 뒤에만 실행
- 비목표: 안드로이드·리눅스 수신 앱의 업데이트 (`shared/ideas/receiver-update-check.md`)
- 비목표: 묻지 않고 조용히 올리는 자동 업데이트. 다시 시작할 때 연결이 끊기므로 버튼을 눌러야 진행
- 비목표: 수신 기기도 함께 올려야 하는 버전의 경고 (`shared/ideas/breaking-update-notice.md`)
- 성공 기준: 이전 버전 exe를 실행한 상태에서 릴리스 페이지를 열지 않고 새 버전으로 올라가고, 연결과 로그인 시 자동 실행이 이어짐

## 동작

| 단계 | 내용 |
| --- | --- |
| 확인 | 실행 8초 뒤와 6시간마다 GitHub 최신 릴리스를 읽음. 설정 탭 "새 버전 자동 확인"으로 끌 수 있고 "지금 확인"으로 바로 확인 |
| 알림 | 헤더 오른쪽 위에 "vX.Y.Z 업데이트" 버튼. 창이 트레이에 숨어 있으면 트레이 풍선 |
| 바뀐 내용 | 카드에 그 버전의 변경 내용을 보임 (v0.17.2부터). 릴리스 본문의 표시 사이를 읽음. 적는 법은 `shared/conventions/release.md` |
| 받기 | 버튼 → 카드의 "지금 업데이트". 실행 중인 exe와 같은 폴더에 `Snapfield-vX.Y.Z.exe`로 받고 진행률 표시 |
| 검증 | 크기와 SHA-256이 릴리스에 기록된 값과 같아야 함. 다르면 지우고 설치하지 않음. 30초 동안 아무것도 안 오면 받기를 그만둠 |
| 릴리스가 아닌 빌드 | 소스 빌드·진단 빌드·이름을 바꾼 빌드는 알림만 보이고 스스로 올리지 않음. 버튼은 릴리스 페이지를 엶 |
| 넘겨주기 | 세션과 입력 훅을 내리고 단일 실행 잠금을 푼 뒤 새 exe를 실행하고 종료 |
| 이어받기 | 새 exe가 연결을 다시 엶(조작 기기는 연결돼 있던 수신 기기 전부, 수신 기기는 대기로 돌아가고 조작 기기가 3초마다 다시 접속). 이전 릴리스 exe를 지움. 자동 실행과 방화벽 규칙은 기존 동작대로 새 exe로 옮겨짐 |

## 거쳐 온 길

| 종류 | 문서 |
| --- | --- |
| 아이디어 | `shared/ideas/update-check.md` ("정한 것" 표에 작은 결정) |
| 결정 | 따로 둔 결정 기록 없음 |
| 설계 | 없음. 위 "동작" 표가 전부 |
| 구현 계획 | 없음 |
| 이슈 | 없음 |

## 결과

- 코드: `src/Snapfield.Core/Update/`(릴리스 읽기, 내려받기, 검증), `src/Snapfield.App/ViewModels/UpdateViewModel.cs`, `src/Snapfield.App/App.xaml.cs`(넘겨주기), `src/Snapfield.App/MainWindow.xaml`(버튼, 카드, 설정 카드)
- CI: 태그 빌드가 exe 버전을 태그에서 가져옴 (`.github/workflows/release.yml`)
- main에 커밋함 (`8c51021`). 푸시하고 v0.17.1 태그를 냄 (2026-11-30)

| 확인한 것 | 방법 | 결과 |
| --- | --- | --- |
| 릴리스 읽기, 버전 비교, 검증 실패 처리 | Core 단위 테스트 | 138개 통과 (업데이트 42개 포함) |
| 실제 GitHub에서 확인·받기·해시 대조 | v0.17.0 exe(162MB)를 임시 폴더에 받음 | 31초, 해시 일치 |
| 버튼·카드·진행률·오류·설정 카드 모양 | 앱을 띄우지 않고 화면을 그려 확인 | 의도대로 그려짐 |
| 태그에서 exe 버전 가져오기 | `-p:Version=0.18.7`로 게시해 파일 버전 확인 | 0.18.7.0 |
| 새 버전 알림 | 설치된 v0.17.1에서 v0.17.2 릴리스 뒤 "지금 확인" (2026-11-30) | 확인 문구, 헤더 버튼, 알림 모두 뜸 |
| 다시 시작해 새 버전으로 넘어가기 | v0.17.1에서 버튼으로 v0.17.2로 올림 (2026-11-30) | v0.17.2로 다시 뜸 |
| 이전 exe 정리 | 업데이트 뒤 폴더 확인 | `Snapfield-v0.17.1.exe`가 지워짐. 그 전에 직접 받아 둔 v0.16.7, v0.17.0 파일은 그대로 남음 |
| 자동 실행 옮겨짐 | `schtasks /Query /TN Snapfield /XML` | `Snapfield-v0.17.2.exe`를 가리킴 |
| 연결 다시 열기 | 못 함 | 시험할 때 연결된 기기가 없었음 |

## 남은 확인

- 연결된 상태에서 올렸을 때 연결이 돌아오는지는 아직 못 봄. 다음 업데이트 때 연결해 둔 채로 올려 보면 됨
- 아래는 릴리스 없이 시험할 때 쓰는 방법 (v0.17.1 → v0.17.2는 실제 릴리스로 확인함)
- 이 코드를 낮은 버전으로 게시해 실제로 올려 봄
- 게시: `dotnet publish src/Snapfield.App/Snapfield.App.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:Version=0.17.0 -o publish-test`
- `publish-test/Snapfield.App.exe`를 `Snapfield-v0.17.0.exe`로 이름을 바꿔 빈 폴더에 둠 (릴리스 이름이어야 스스로 올림)
- 실행 중인 Snapfield를 트레이에서 종료하고 이 파일을 실행
- 볼 것: 업데이트 버튼이 뜨는지, 받은 뒤 v0.17.1으로 다시 뜨는지, 연결이 돌아오는지, `Snapfield-v0.17.0.exe`가 지워지는지, `schtasks /Query /TN Snapfield /XML`의 경로가 새 exe인지
- 주의: 이 시험은 로그인 시 자동 실행을 시험 폴더의 v0.17.1 exe로 옮김. 끝난 뒤 평소 쓰는 exe를 한 번 실행하면 되돌아감
