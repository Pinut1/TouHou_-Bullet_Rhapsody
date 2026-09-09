# 작은 바위 v02 — 투명 픽셀 원본

- 원본 PNG: `small_rock_v02.png` — 24×16, RGBA, 불투명 7색.
- 비교 PNG: `small_rock_v02_reisen_comparison.png` — 우동게 원본 Reisen_0와 같은 픽셀 배율, 밑선 정렬, 8배 최근접 확대. 녹색 바탕은 비교 이미지에만 존재한다. Unity 촬영본이 아니다.
- 재현 소스: `build_small_rock_v02.ps1`. 기본 실행은 기존 결과를 덮어쓰지 않는다. 결과를 검토한 뒤 의도적으로 다시 만들 때만 `-Rebuild`를 사용한다.

사용자가 승인한 v01 형태를 기준으로 실루엣을 24×16 격자에 정리하고 고정 팔레트로 양자화했다. 체크무늬는 복사하지 않고 실루엣 밖을 alpha=0으로 새로 작성했다. 이번 작업은 사용자가 승인한 결정적 픽셀 편집이며 이미지 생성/API 호출은 하지 않았다.

## 고정 크기 기준

우동게: Reisen_0 16×27픽셀, PPU 100, 프리팹 배율 2 → 0.32×0.54유닛, 원본 1픽셀당 0.02유닛. 캐릭터/프리팹/원본 이미지는 변경하지 않았다. 다른 애니메이션 프레임의 투명 영역과 가시 실루엣은 달라질 수 있다.

바위: 24×16픽셀 → 목표 0.48×0.32유닛. 우동게보다 폭 1.5배, 높이 약 0.59배. 기존 임시 엄폐물 콜라이더를 그대로 사용하면 너무 크므로 추후 배치 시 밑동 기준으로 별도 조정해야 한다.

## Unity 적용 시 설정 (아직 적용하지 않음)

- Texture Type: Sprite (2D and UI), Sprite Mode: Single.
- PPU: 50, Transform scale: (1,1,1). 이 조합으로 우동게와 픽셀 밀도가 일치한다.
- Filter Mode: Point, Compression: None, Generate Mip Maps: Off.
- NPOT Scale: None, Wrap Mode: Clamp, Alpha Source: Input Texture Alpha.
- Pivot: Bottom Center (0.5,0), Mesh Type: Full Rect.
- 씬 배치/콜라이더/엄폐물 연동은 아직 하지 않았다. 기존 씬과 플레이어 설정은 유지했다.

## 검사

디스크에 저장된 PNG를 다시 열어 검증: 24×16, Format32bppArgb, 투명 픽셀 98개, 불투명 픽셀 286개, 반투명 픽셀 0개, 불투명 색 7개. 확대 비교 이미지와 원본을 육안 확인했다. 실제 Unity 조명/배경/탄막 위 가독성 검사는 다음 단계다.
