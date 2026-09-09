# 바위·그루터기 배치 — 2026-09-09

`CombatValidationScene`의 기존 엄폐물 3개를 새 아트로 교체하고 Unity Editor API로 저장했다. 위치와 CoverObstacle 객체 및 Flow의 covers 배열 참조를 유지했다.

| 객체 | 아트 | 위치 | 충돌체 크기 |
|---|---|---|---|
| MossyStone_Left | small_rock_v02 | (-4.35,-1.25) | 0.4×0.14 |
| ForestStump_Right | stump_v01 | (4.45,-1.4) | 0.4×0.18 |
| RootStone_UpperLeft | small_rock_v02 | (-4.9,3.25) | 0.4×0.14 |

최종 PNG 위치는 `Assets/Sprite/Environment/Forest/`. PPU 50, Point, 무압축, mipmap 없음, Full Rect. 원본 PNG는 Docs/ArtStudies에 보존한다. 프리팹 기준 우동게의 원본 픽셀당 0.02유닛을 유지하며 소품 Transform scale은 1이다. 바위와 그루터기 모두 폭 0.48유닛. 스프라이트 가시 밑동을 콜라이더 하단에 맞췄다.

`Tools > Combat Validation > Forest Reference Room > Apply Approved Cover Sprites Only`는 저장된 대상 씬에서 엄폐물 그림/충돌 크기/페이드 범위만 재적용한다. 사전 검사를 거치고 Undo를 지원한다. 기존 RootedCover_Placeholder 자식 그림은 교체했으며 Git 커밋은 하지 않았다. 원래 지형 조각 이미지는 삭제하지 않았다. 소품 재생성 시에도 새 아트가 유지되도록 기존 전체 방 빌더 역시 갱신했다.

이번 적용에서는 카메라 6, 기존 바닥 Grid, 주변부 장식, 외벽, 플레이어를 변경하지 않았다. 선택했던 타일 0.32는 별도 미적용 상태이며 이 작업에서 전체 방 Apply를 실행하지 않았다. 카메라 5.5도 이전 임시 비교값이지 저장된 확정값이 아니다.

검증: `Docs/Artifacts/approved_covers_20260909.xml`, 2/2 통과. 에셋/크기/밑동/Flow 참조 검사 1개와 실제 이동체·플레이어 탄·풀링된 일반/관통/반사/복합 적탄 차단·페이드·보스 소환/초기화 복원 통합 검사 1개. 기존 전체 10/26개 묶음을 재실행한 것은 아니다. 옛 큰 엄폐물 크기를 가정했던 테스트를 새 크기에 맞춰 조정했다.

Player.prefab SHA-256 `7C40C786EDD32FE8FDE1E635A67FF66E553D61E8587F6F993B5D663D6872AD3B`, 원본 Rule Tile SHA-256 `F88B721C868DA0D0C2C3C98DCD328BDF6E8A6DBAE8AE20C724815B9B2717FF8C` 유지 확인.
