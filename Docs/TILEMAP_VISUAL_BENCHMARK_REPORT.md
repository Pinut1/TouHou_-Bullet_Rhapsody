# 타일맵 비주얼 벤치마크 보고서

작성일: 2026-09-08  
대상: `refactor/combat-slice`의 기존 `CombatValidationScene`

## 실행 방법

1. Unity에서 `Tools > Combat Validation > Open Combat Scene`을 실행한다.
2. 씬이 저장된 깨끗한 상태인지 확인한 뒤 `Tools > Combat Validation > Visual Benchmark > Apply to Combat Scene`을 실행한다.
3. Play로 Reisen, Rumia, 탄막이 놓인 실제 전투 화면을 비교한다.
4. Play를 종료하고 `Tools > Combat Validation > Visual Benchmark > Remove from Combat Scene`을 실행한다. 필요하면 Unity Undo로 적용/제거를 되돌릴 수도 있다.

Apply/Remove는 씬을 열거나 저장하지 않는다. Apply는 현재 열린 씬이 `CombatValidationScene`이고 변경 사항이 없을 때만 동작하며, Remove는 벤치마크 루트만 제거한다. 사용자가 직접 저장하지 않는 한 디스크의 씬 파일은 바뀌지 않는다.

## 측정 결과와 진단

- Reisen 원본 스프라이트 첫 프레임은 16×27 px, 100 PPU이며 Player 루트 배율 2를 적용한 실제 렌더 크기는 약 **0.32×0.54 world unit**이다.
- Rumia 첫 프레임은 178×203 px, 100 PPU이며 프리팹 배율 0.41을 적용한 실제 렌더 크기는 약 **0.72×0.83 world unit**이다.
- StageScene의 RuleTile이 쓰는 `Assets/Tiles/Fairy_Forest/Tiles.png`는 16×16 px 셀, 16 PPU라 기본 타일 한 장이 **1×1 world unit**이다. 타일 한 변은 Reisen 높이의 약 1.85배이고, 원본 텍셀 밀도 차이는 3.125배다.
- StageScene 카메라는 orthographic size 4, 검증 씬은 7.5다. 720 px 높이에서 Reisen의 화면상 높이는 각각 약 48.6 px와 25.9 px이므로 검증 씬에서 캐릭터가 더 작아 보이는 현상은 카메라 차이도 포함한다.
- 기존 `ArenaBackground`는 0.16×0.16 world-unit 내장 UI 스프라이트를 20×12 배율로 늘려 실제 바닥이 약 3.2×1.92 world unit에 그친다. 20×12처럼 보이는 수치는 실제 월드 크기가 아니라 Transform 배율이었다.

## 벤치마크 변경

- 기존 forest atlas의 dirt/grass 계열 조각만 재사용한다. 텍스처나 importer PPU는 변경하지 않는다.
- 16 PPU 타일을 Transform 배율 0.32로 그려 시각 모티프 한 칸을 **0.32×0.32 world unit**으로 비교한다.
- 새 바닥은 벽 안쪽 **19×11 world unit**을 덮고, 저대비의 차가운 muted tint, 더 어두운 테두리, 가장자리의 희박한 모티프 12개를 사용한다. 중앙 전투 공간은 비워 둔다.
- 벤치마크는 `VisualBenchmark_Isolated` 루트 아래 SpriteRenderer만 만든다. 기존 카메라, 조명, 벽 콜라이더, 벽/바닥 Renderer 상태, 스폰 위치, 전투 데이터, HUD, Rumia 조명 로직은 건드리지 않는다.
- `CombatValidationNextScene`, StageScene, EternalScene, Player prefab, Build Settings, Project Settings에는 변경이 없다. 새 bitmap, Tile asset, prefab, 씬, 런타임 상태 전환도 없다.

## 검증과 한계

- 라이브 Unity MCP에서 canonical 경로 `C:/Users/김영욱/Documents/GitHub/TouHou_-Bullet_Rhapsody`, Unity 6000.3.6f1, 단일 instance `TouHou_-Bullet_Rhapsody@7308a4ed9445dd8a`, Play off, prefab stage closed, 활성 씬 clean 상태를 확인했다.
- 측정은 Unity `Sprite.rect`, `Sprite.bounds`, TextureImporter PPU, prefab Transform/Grid를 직접 읽어 얻었다. `Tiles.prefab` Grid는 1×1, `FairyForest.prefab` Grid는 0.5×0.5였다.
- 첫 스크립트 갱신 뒤 Console error는 0건이었다. 최종 forest/no-autosave 수정 시각은 02:49:02 UTC이고 `Library/ScriptAssemblies/Assembly-CSharp-Editor.dll`은 그 뒤인 02:49:42 UTC에 생성됐다. Editor.log에도 compile 1.293초와 domain reload 완료가 기록되어 최종 Editor assembly 컴파일은 확인했다.
- 갱신 과정에서 Unity instance가 MCP에서 연결 해제되어 메뉴 적용, 실제 Play 화면 캡처는 확인하지 못했다. 지침에 따라 반복 연결 복구나 두 번째 Unity 실행은 하지 않았다.
- `dotnet build Assembly-CSharp.csproj --no-restore`는 프로젝트 코드가 아니라 로컬의 .NET Framework 4.7.1 targeting pack 부재(`MSB3644`) 때문에 시작 단계에서 중단됐다.
- 최종 소스의 preview 메서드에는 `OpenScene`/`SaveScene` 호출이 0개이며, 공백/기본 정적 검사를 통과했다. 비주얼 전용 변경이므로 기존 26개 장시간 통합 테스트는 재실행하지 않았다.
- 비교용 기존 1280×720 전투 캡처: `Docs/Artifacts/combat_validation_fighting_720.png` (SHA-256 `126E46968C49F25F0D40879C1647F2EBABCCE05A14C0249FE13DCFDD42FE1CF9`). 최종 after 캡처는 위 MCP 연결 해제 때문에 생성하지 못했다.

## 보존 해시

작업 전후에 StageScene, EternalScene, Player prefab, 모든 기존 이미지와 해당 `.meta`, `EditorBuildSettings.asset`, 모든 ProjectSettings 파일 등 보호 대상 188개를 SHA-256으로 비교했다. 차이는 **0개**였고, 정렬된 manifest의 작업 전후 SHA-256은 모두 `4B12B5ED1E48AA24DA1799075A8DC3348B4864F2B22EC69E28A6A24D1A694F72`다.
