---
type: requirement
status: 완료
created: 2026-11-30
related: [shared/design/2026-09-28-marketing-video-design.md, shared/plans/2026-09-28-marketing-video.md]
---

# 마케팅 영상

## 문제

- 유튜브·웹·README에 올릴 제품 소개 영상이 없음

## 목표와 비목표

- 목표: 16:9 제품 소개 영상 한 편. 모션 그래픽, 한국어 내레이션, 자막, 배경음악
- 비목표: 9:16 컷다운, 영어판, Veo 실사 영상, 실제 화면 녹화
- 성공 기준: 1920×1080 30fps H.264 + AAC, 90~120초, 최종 음량 −14 LUFS

## 거쳐 온 길

| 종류 | 문서 |
| --- | --- |
| 아이디어 | 없음 |
| 결정 | 설계 문서 1절의 결정 표 |
| 설계 | `shared/design/2026-09-28-marketing-video-design.md` |
| 구현 계획 | `shared/plans/2026-09-28-marketing-video.md` |
| 이슈 | 구현 계획 끝의 "Execution notes" |

## 결과

- 소스: `marketing/video/` (Remotion). main에 커밋됨
- 렌더 결과: `marketing/video/out/snapfield-promo.mp4`, `snapfield-promo.srt` (git 제외)

| 항목 | 목표 | 결과 |
| --- | --- | --- |
| 해상도·프레임 | 1920×1080, 30fps | 1920×1080, 30fps |
| 코덱 | H.264 + AAC | H.264 + AAC |
| 길이 | 약 112초 (90~120초) | 107.0초 |

- 구현 계획의 체크 목록 73개는 체크되지 않은 채로 남아 있음. 완료 판단은 커밋과 렌더 결과로 함
