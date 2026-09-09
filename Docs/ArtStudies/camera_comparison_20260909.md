# Camera 6 / 5.5 comparison — temporary Play preview

Same CombatValidationScene, player position (0,-3), player prefab scale 2, floor tile world size 0.32, lighting, props and movement. Only orthographic camera size changes between captures. Static screenshots were taken with Time.timeScale=0; time scale was restored to 1 before user handoff.

- `../Artifacts/camera_compare_60_20260909.png`
- `../Artifacts/camera_compare_55_20260909.png`

Small rock v02 was loaded from Docs into a temporary runtime Texture2D/Sprite: Point filtering, 50 PPU, scale 1, bottom-center pivot, bounds 0.48×0.32. Positioned at (0.8,-3.27), matching the player's approximate foot baseline. Uses the player's material/sorting layer for this preview. It is VISUAL ONLY: no collider and no CoverObstacle component. Existing cover objects and boss mechanics were not changed.

Handoff: Play mode at camera 5.5, boss-free workshop; Main Camera selected in Inspector. User can change Camera Size between 6 and 5.5, use F2 to summon Rumia, and check incoming-bullet visibility and room-edge readability. No autonomous combat test was performed. At 5.5, the outer border is noticeably cropped; camera choice is not yet approved.

No scene or prefab save. Stop Play to discard temporary floor/camera/rock changes. Disk SHA-256 stayed unchanged for CombatValidationScene and Player.prefab. No source asset importer settings were modified. The rock remains a Docs PNG, not a permanently imported or integrated cover prefab.
