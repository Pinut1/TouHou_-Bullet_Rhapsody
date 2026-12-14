# 메이링 AI 일러스트 요청서 (2026-12-14)

기존 캐릭터 일러스트(루미아·치르노·에이린·카구야)와 같은 방식(AI 이미지 생성)으로 만든다.
사이트·플레이 페이지에 "캐릭터 일러스트는 AI 이미지 생성 도구로 만든 그림"이라고 이미 밝혀 둠.

## 공통 규격 (기존 그림에 맞춤)
- **1024 × 1024 PNG, 배경 투명(RGBA)** — 배경이 남아 있으면 지워서 넣기 (못 지우면 그대로 주면 Claude가 배경 제거)
- 애니 일러스트체, 깔끔한 셀 채색, 전신 또는 무릎 위, 캐릭터가 화면 가운데
- 원작 게임 그림을 넣거나 참고 이미지로 쓰지 않는다 (공식 가이드라인: 스크린샷·플레이 영상 외 게임 소재 사용 금지)

## 만들 파일 3장 → `Assets/Image/Character/Meiling/` 에 이 이름으로
| 파일 이름 | 용도 | 포즈·표정 |
|---|---|---|
| `Meiling_Normal.png` | 대화 스탠딩 (기본) | 문 앞을 지키는 자신만만한 자세, 팔짱 또는 한 손 주먹, 웃는 얼굴 |
| `Meiling_Panic.png` | 대화 스탠딩 (졸다 들킴) | 당황해서 손을 내젓는 자세, 땀방울, 볼 빨개짐 |
| `Meiling_Spell_Card.png` | 스펠카드 컷신 | 무술 자세(한 손 장타), 손에서 무지개빛 기운·꽃잎이 퍼지는 연출 |

## 프롬프트 (NovelAI 등 태그형 — 기존 파일명과 같은 형식)

공통 앞부분:
```
masterpiece, best quality, highres, 1girl, hong meiling, touhou, long red hair, side braids, hair ribbon, blue eyes, green beret with star emblem, green chinese clothes, white pants, mandarin collar, full body, simple background, white background
```

1) `Meiling_Normal`
```
(공통), confident smile, crossed arms, standing, guardian pose, looking at viewer
```

2) `Meiling_Panic`
```
(공통), flustered, sweat drop, blush, waving hands, embarrassed, open mouth, looking to the side
```

3) `Meiling_Spell_Card`
```
(공통), martial arts stance, palm strike, dynamic pose, rainbow aura, colorful energy, flower petals, glowing hands, wind, action
```

네거티브(공통):
```
lowres, bad anatomy, bad hands, extra fingers, text, watermark, signature, cropped, blurry
```

## 넣은 뒤 할 일 (Claude)
- 대화: 등장 대사는 `Meiling_Normal`, "존 거 아니에요" 줄과 격파 대사는 `Meiling_Panic`
- 스펠카드 2장 모두 `Meiling_Spell_Card`
- 임시 도형 PNG(`Meiling_Placeholder`, `Meiling_Standing_Placeholder`)는 인게임 스프라이트용으로만 남김 — 인게임 보스 스프라이트는 작은 도트라 별도 작업
- `MeilingAssetBuilder` 갱신 → 에디터 메뉴 실행(Unity CLI) → 메이링 점검 + 컷신 캡처 확인 → 개발자 OK 후 배포
