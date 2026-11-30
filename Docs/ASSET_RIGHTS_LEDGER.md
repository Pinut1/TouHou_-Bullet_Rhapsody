# 에셋 권리·출처 대장 — 초안

> 작성 기준: 2026-07-14. `Assets` 아래 이미지·음원·폰트를 자동 열거하고 보수적으로 분류했다.
> 이 표는 법률 판단이 아니라 공개 빌드 차단 목록이다. 출처와 허가 증빙이 확인되지 않은 에셋은 기본적으로 공개 사용을 보류한다.

## 판정 규칙

- 다른 게임 OST·동방 테마로 보이는 음원은 명시적 허가 전까지 공개 빌드 사용 **아니오**.
- 프롬프트형 파일명·AI 업스케일 흔적이 있는 이미지는 생성 도구와 약관을 확인할 때까지 **보류**.
- 출처가 기록되지 않은 이미지·타일·폰트는 라이선스를 확인할 때까지 **보류**.
- Unity/TextMesh Pro 번들 리소스는 개별 파일 대신 패키지 라이선스로 관리한다.
- 동방 2차 창작물 표시와 타인의 2차 창작물 무단 재사용 금지는 [공식 가이드라인](https://touhou-project.news/guideline/)을 기준으로 재확인한다.

## 패키지 단위 항목

| 경로 | 종류 | 용도 | 출처·제작자 | 라이선스·허가 | AI 생성 여부 | 공개 빌드 사용 가능 | 조치 | 비고 |
|---|---|---|---|---|---|---|---|---|
| `Assets/TextMesh Pro/**` | 패키지 번들 폰트·스프라이트 | UI 텍스트 | Unity TextMesh Pro 패키지 | 패키지 라이선스에 따름 | 아니오 | 조건부 | 설치 패키지 버전·라이선스 보관 | 개별 파일 행에서 제외 |

## 프로젝트 미디어 전체 목록

- 자동 열거 수: **87개** (TextMesh Pro 번들 제외)
- 상태값은 출처 확인 시 갱신한다.

| 경로 | 종류 | 용도 | 출처·제작자 | 라이선스·허가 | AI 생성 여부 | 공개 빌드 사용 가능 | 조치 | 비고 |
|---|---|---|---|---|---|---|---|---|
| `Assets/Font/경기천년제목_Bold.ttf` | 폰트 | UI·대사 텍스트 | 미확인 | 배포·임베딩 조건 미확인 | 아니오 | 보류 | 공식 배포처와 라이선스 보관 |  |
| `Assets/Heart.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Background/Bamboo_Forest.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Button/Close.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Button/close_12612610.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Button/skip_button.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character_Img/Reisen/Reisen_Clear.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character_Img/Reisen/Reisen_Game_Over.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character_Img/rumia_Defeat.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character_Img/rumia_Spell_Card.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Cirno/Cirno_Doya.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Cirno/Cirno_Normal.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Erin/masterpiece, best quality, highres, 1girl, yagokoro eirin, touhou, grey eyes, lo s-1416216828.png` | 이미지 | 캐릭터·초상화·애니메이션 | AI 생성 또는 AI 가공 추정 | 생성 도구·모델·약관 미확인 | 예(추정) | 보류 | 생성 도구·날짜·입력 에셋 권리 기록 | 추정 분류 — 사용자 확인 필요 |
| `Assets/Image/Character/Erin/masterpiece, best quality, highres, 1girl, yagokoro eirin, touhou, grey eyes, lo s-902225133.png` | 이미지 | 캐릭터·초상화·애니메이션 | AI 생성 또는 AI 가공 추정 | 생성 도구·모델·약관 미확인 | 예(추정) | 보류 | 생성 도구·날짜·입력 에셋 권리 기록 | 추정 분류 — 사용자 확인 필요 |
| `Assets/Image/Character/Kaguya/masterpiece, best quality, highres, 1girl, houraisan kaguya, touhou, long black  s-171414035.png` | 이미지 | 캐릭터·초상화·애니메이션 | AI 생성 또는 AI 가공 추정 | 생성 도구·모델·약관 미확인 | 예(추정) | 보류 | 생성 도구·날짜·입력 에셋 권리 기록 | 추정 분류 — 사용자 확인 필요 |
| `Assets/Image/Character/Kaguya/masterpiece, best quality, highres, 1girl, houraisan kaguya, touhou, long black  s-2999725828.png` | 이미지 | 캐릭터·초상화·애니메이션 | AI 생성 또는 AI 가공 추정 | 생성 도구·모델·약관 미확인 | 예(추정) | 보류 | 생성 도구·날짜·입력 에셋 권리 기록 | 추정 분류 — 사용자 확인 필요 |
| `Assets/Image/Character/Kaguya/masterpiece, best quality, highres, 1girl, houraisan kaguya, touhou, long black  s-3100918348.png` | 이미지 | 캐릭터·초상화·애니메이션 | AI 생성 또는 AI 가공 추정 | 생성 도구·모델·약관 미확인 | 예(추정) | 보류 | 생성 도구·날짜·입력 에셋 권리 기록 | 추정 분류 — 사용자 확인 필요 |
| `Assets/Image/Character/Marisa/Marisa_PortraitImage.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Mystia/Mysia_Welcome_bg.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Mystia/Mystia_Angry_bg.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Mystia/Mystia_singing_bg.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Mystia/Mystia_Thx_bg.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Reimu/Reimu_PortraitImage.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Reisen/Reien_embrass.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Reisen/Reisen_Normal 1.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Reisen/Reisen_Shooting.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Rumia/masterpiece, best quality, highres, 1girl, rumia, touhou, red eyes, short blonde s-3470087444.png` | 이미지 | 캐릭터·초상화·애니메이션 | AI 생성 또는 AI 가공 추정 | 생성 도구·모델·약관 미확인 | 예(추정) | 보류 | 생성 도구·날짜·입력 에셋 권리 기록 | 추정 분류 — 사용자 확인 필요 |
| `Assets/Image/Character/Rumia/Rumia_Curios.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Rumia/Rumia_Normal.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Character/Rumia/rumia3_nobg.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/LoadingScreen/Marisa_loading_Screen.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/LoadingScreen/Reimu_loading_Screen.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/LoadingScreen/Sakuya_loading_Screen.png` | 이미지 | 로딩 화면 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/LoadingScreen/Udongein_loading_Screen.png` | 이미지 | 로딩 화면 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/LoadingScreen/Youmu_loading_Screen.png` | 이미지 | 로딩 화면 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/MainMenu/Background/Main_Menu 1.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/MainMenu/Background/Main_Menu.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/MainMenu/Background/upscalemedia-transformed.png` | 이미지 | 배경·타일·환경 | AI 생성 또는 AI 가공 추정 | 생성 도구·모델·약관 미확인 | 예(추정) | 보류 | 생성 도구·날짜·입력 에셋 권리 기록 | 추정 분류 — 사용자 확인 필요 |
| `Assets/Image/MainMenu/Buttons/ExitButton.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/MainMenu/Buttons/StartButton.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Sold_out_bg.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Text/ibyeon_haegyeol.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Image/Text/mansinchangi.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/loading_screen_reisen_1774510767911.png` | 이미지 | 캐릭터·초상화·애니메이션 | AI 생성 또는 AI 가공 추정 | 생성 도구·모델·약관 미확인 | 예(추정) | 보류 | 생성 도구·날짜·입력 에셋 권리 기록 | 추정 분류 — 사용자 확인 필요 |
| `Assets/Prefabs/bulletNew1.png` | 이미지 | 탄환·무기 효과 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sound/Mist_Lak_Shorts.mp3` | 음원 | BGM/결과 연출 추정 | 제3자 음원 추정 | 명시적 사용 허가 필요 | 아니오/미상 | 아니오 | 허가 증빙 확보 또는 교체 | 공개 빌드 차단 기본값 |
| `Assets/Sound/Moonlit Danmaku Waltz.mp3` | 음원 | BGM/결과 연출 추정 | 제3자 음원 추정 | 명시적 사용 허가 필요 | 아니오/미상 | 아니오 | 허가 증빙 확보 또는 교체 | 공개 빌드 차단 기본값 |
| `Assets/Sound/Rumia's Theme_ Apparitions Stalk the Night  .mp3` | 음원 | BGM/결과 연출 추정 | 제3자 음원 추정 | 명시적 사용 허가 필요 | 아니오/미상 | 아니오 | 허가 증빙 확보 또는 교체 | 공개 빌드 차단 기본값 |
| `Assets/Sound/Stage1,2_A Soul as Red as a Ground Cherry.mp3` | 음원 | BGM/결과 연출 추정 | 제3자 음원 추정 | 명시적 사용 허가 필요 | 아니오/미상 | 아니오 | 허가 증빙 확보 또는 교체 | 공개 빌드 차단 기본값 |
| `Assets/Sound/Touhou Lost Branch of Legend OST 37 - Perfect Incident Resolution.mp3` | 음원 | BGM/결과 연출 추정 | 제3자 음원 추정 | 명시적 사용 허가 필요 | 아니오/미상 | 아니오 | 허가 증빙 확보 또는 교체 | 공개 빌드 차단 기본값 |
| `Assets/Sound/Touhou_ Lost Branch of Legend OST 24 - Vs Cirno.mp3` | 음원 | BGM/결과 연출 추정 | 제3자 음원 추정 | 명시적 사용 허가 필요 | 아니오/미상 | 아니오 | 허가 증빙 확보 또는 교체 | 공개 빌드 차단 기본값 |
| `Assets/Sound/Touhou_ Lost Branch of Legend OST 35 - Failure.mp3` | 음원 | BGM/결과 연출 추정 | 제3자 음원 추정 | 명시적 사용 허가 필요 | 아니오/미상 | 아니오 | 허가 증빙 확보 또는 교체 | 공개 빌드 차단 기본값 |
| `Assets/Sprite/Asset_VoltaicNeedle.png` | 이미지 | 탄환·무기 효과 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/bulletNew5.png` | 이미지 | 탄환·무기 효과 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Character/Eientei/Yagokoro Eirin NPC.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Character/Player_Hitbox.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Character/WeaponUI_OutLine.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Cirno Break.mp3` | 음원 | 효과음/보스 연출 추정 | 제3자 음원 추정 | 명시적 사용 허가 필요 | 아니오/미상 | 아니오 | 허가 증빙 확보 또는 교체 | 공개 빌드 차단 기본값 |
| `Assets/Sprite/doors_lever_chest_animation.png` | 이미지 | 기타 그래픽 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Enemy/Boss/Cirno.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Enemy/Boss/Cirno_Spell_Card.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Enemy/Boss/Cirno_Standing.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Enemy/Boss/Rumia/Rumia_Sprite.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Enemy/Boss/Rumia/rumia2_Down.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Enemy/Nomal/Enemy_02.png` | 이미지 | 기타 그래픽 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Floor/atlas_floor-16x16.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Floor/atlas_walls_high-16x32.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Floor/atlas_walls_low-16x16.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Floor/stage_portal_bg.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Floor/upgrade_station_bg.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Forest_Gate-.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Item/Armor.png` | 이미지 | 기타 그래픽 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Item/Empty_Heart.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Item/Health.png` | 이미지 | 기타 그래픽 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Item/Lamprey_bg.png` | 이미지 | 기타 그래픽 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Key and Coin.png` | 이미지 | 기타 그래픽 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Mystia_Lolalei.png` | 이미지 | 기타 그래픽 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Normal_Enemy_02.png` | 이미지 | 기타 그래픽 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/Reisen.png` | 이미지 | 캐릭터·초상화·애니메이션 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/tileset.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/UI/04.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/UI/IceField.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/UI/Scarlet_Devil_Mansion.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/UI/Warning_Sign.png` | 이미지 | UI | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/WeaponSprite.png` | 이미지 | 기타 그래픽 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Sprite/WeaponSprite_New.png` | 이미지 | 기타 그래픽 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |
| `Assets/Tiles/Fairy_Forest/Tiles.png` | 이미지 | 배경·타일·환경 | 미확인 | 미확인 | 미상 | 보류 | 출처·라이선스 확인 |  |

## 후속 확인 순서

1. 음원 파일의 원 제작자·구매처·허가 링크를 확인하고, 증빙이 없으면 공개 빌드에서 제거한다.
2. AI 생성 추정 이미지는 사용한 생성 도구, 생성 날짜, 입력 이미지와 모델 약관을 기록한다.
3. 폰트와 타일셋은 공식 배포 페이지 및 게임 재배포 허용 문구를 보관한다.
4. 확인된 에셋만 공개 빌드 사용 가능을 `예`로 변경하고 크레딧 문구를 함께 기록한다.
