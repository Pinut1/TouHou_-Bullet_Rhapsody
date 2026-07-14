# 대화 시스템 가이드

> 작성일: 2026-04-12  
> 대상: 팀원 / 대사 작성 담당자

---

## 개요

보스 입장 대사를 **JSON 텍스트 파일**로 관리합니다.  
Unity를 열지 않고 VSCode 등 텍스트 에디터에서 바로 수정할 수 있습니다.  
선택한 플레이어 캐릭터에 따라 다른 대사가 재생되며, 없으면 `default` 대사로 폴백됩니다.

---

## 파일 위치

```
Assets/
  Resources/
    Dialogues/
      boss_cirno.json   ← 치르노 입장 대사
      boss_rumia.json   ← 루미아 입장 대사
      (보스 추가 시 여기에 파일 추가)
```

> **주의**: 반드시 `Assets/Resources/Dialogues/` 폴더 안에 넣어야 합니다.  
> 다른 위치에 두면 런타임에 로드되지 않습니다.

---

## JSON 파일 형식

```json
{
  "sections": [
    {
      "character": "default",
      "lines": [
        {
          "speaker": "치르노",
          "side": "Right",
          "sprite": "cirno",
          "text": "⑨가 상대해줄게!"
        }
      ]
    },
    {
      "character": "reisen",
      "lines": [
        { "speaker": "레이센", "side": "Left",  "sprite": "reisen", "text": "여기가 마물의 호수..." },
        { "speaker": "치르노", "side": "Right", "sprite": "cirno",  "text": "토끼가 왔네! 얼려버릴게~" },
        { "speaker": "레이센", "side": "Left",  "sprite": "reisen", "text": "...준비됐어." }
      ]
    }
  ]
}
```

### 필드 설명

| 필드 | 설명 | 예시 |
|------|------|------|
| `character` | 플레이어 캐릭터 키 또는 `"default"` | `"reisen"`, `"reimu"`, `"default"` |
| `speaker` | 이름박스에 표시될 이름 | `"치르노"`, `"레이센"` |
| `side` | 스탠딩 위치 (`Left` = 플레이어, `Right` = 보스) | `"Left"`, `"Right"` |
| `sprite` | 스탠딩 이미지 키 (CharacterSpriteRegistry에 등록된 값) | `"reisen"`, `"cirno"` |
| `text` | 대사 본문 | `"얼려버릴게~"` |

### 캐릭터 키 목록

| 키 | 캐릭터 |
|----|--------|
| `reisen` | 우동게 레이센 |
| `reimu`  | 하쿠레이 레이무 |
| `marisa` | 키리사메 마리사 |
| `sakuya` | 이자요이 사쿠야 |
| `youmu`  | 콘파쿠 요우무 |
| `sanae`  | 코치야 사나에 |
| `default` | 위 중 없는 경우 폴백 |

---

## 대사 추가/수정 방법

### 기존 보스 대사 수정

1. `Assets/Resources/Dialogues/boss_cirno.json` 열기 (VSCode 권장)
2. 원하는 `character` 섹션의 `lines` 배열 수정
3. 저장 → Unity에서 자동 감지 (Play 전에 저장만 하면 됨)

### 새 캐릭터 대사 추가

기존 JSON 파일에 섹션 하나 추가:

```json
{
  "character": "marisa",
  "lines": [
    { "speaker": "마리사",  "side": "Left",  "sprite": "marisa", "text": "이거 뭔가 얼어붙을 것 같은데~" },
    { "speaker": "치르노",  "side": "Right", "sprite": "cirno",  "text": "마법사잖아! 조심해야지!" }
  ]
}
```

### 새 보스 대사 추가

1. `Assets/Resources/Dialogues/boss_rumia.json` 생성 (boss_cirno.json 복사 후 수정)
2. Unity에서 **BossRegistry** ScriptableObject 열기
3. 해당 보스 `BossEntry`의 **Dialogue Key** 필드에 파일명 입력: `boss_rumia`

---

## Unity 초기 설정 (최초 1회)

### 1단계 — CharacterSpriteRegistry 에셋 생성

```
Project창 우클릭 → Create → Game → Character Sprite Registry
```

생성된 에셋을 열고 캐릭터별 스프라이트 등록:

| Key | Sprite |
|-----|--------|
| `reisen` | 레이센 스탠딩 PNG 드래그 |
| `reimu`  | 레이무 스탠딩 PNG 드래그 |
| `cirno`  | 치르노 스탠딩 PNG 드래그 |
| `rumia`  | 루미아 스탠딩 PNG 드래그 |

> 새 캐릭터 스프라이트가 생기면 여기에만 추가하면 됩니다.

### 2단계 — DialogueSystem에 Registry 연결

```
Hierarchy에서 DialogueSystem 오브젝트 선택
  → Inspector → Sprite Registry 슬롯
  → 위에서 만든 CharacterSpriteRegistry 에셋 드래그
```

### 3단계 — BossRegistry에 dialogueKey 입력

```
BossRegistry ScriptableObject 열기
  → storyBosses → BossEntry (스테이지 1)
  → Dialogue Key 필드에 입력: boss_cirno
```

> 파일명만 입력하세요. `.json` 확장자는 붙이지 않습니다.

---

## 문제 해결

| 증상 | 원인 | 해결 |
|------|------|------|
| 대사가 재생되지 않음 | JSON 파일 경로가 잘못됨 | `Resources/Dialogues/` 안에 파일 있는지 확인 |
| 스프라이트가 표시 안 됨 | Registry 연결 누락 | DialogueSystem Inspector에서 Registry 연결 확인 |
| 캐릭터별 대사 안 나옴 | character 키 오타 | 캐릭터 키 목록 표 참고 (소문자) |
| Console에 경고 로그 | `[DialogueParser]` 태그 확인 | 파일명 또는 Registry 키 오타 |

---

## 관련 스크립트

| 파일 | 역할 |
|------|------|
| `Assets/Scripts/Story/DialogueParser.cs` | JSON 파싱 로직 |
| `Assets/Scripts/Story/CharacterSpriteRegistry.cs` | 스프라이트 키 매핑 |
| `Assets/Scripts/Story/DialogueSystem.cs` | 대화 UI 표시 |
| `Assets/Scripts/Enemy/Boss.cs` | 대화 키 주입 및 재생 트리거 |
| `Assets/Scripts/Enemy/BossRegistry.cs` | 보스별 dialogueKey 보관 |
