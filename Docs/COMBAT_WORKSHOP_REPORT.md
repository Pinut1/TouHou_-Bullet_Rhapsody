# Combat validation workshop — 2026-09-08

## Usage

- Open `Tools > Combat Validation > Open Combat Scene`, then enter Play.
- The scene starts as a bright, boss-free room. Move around to compare player/background scale.
- Use the right-side workshop panel to select a registered boss and summon it. F2 collapses/reopens the panel.
- Dialogue skip defaults on and skips entrance/defeat conversations only; natural entrance and spell presentations remain.
- Reset cancels the encounter without awarding a kill, removes its portal/projectiles, replaces the player with a fresh run, and restores room lighting. It also works after player death.
- Actual boss defeat still follows the existing single-portal → LoadingScene → validation safe-room route. Returning from the safe room now starts an idle workshop; summon explicitly for the next fight.
- Existing F1 HUD diagnostics remain available. This is development tooling, not final player-facing UI.

## Implementation and review

`CombatValidationFlow` owns manual spawning, stale-event guards, reset, and the IMGUI panel. `Boss` exposes validation-only dialogue skipping and encounter cancellation using the existing derived-boss cleanup hooks. HUD message clearing and pointer guards prevent workshop clicks from firing or starting bullet time.

The Sol worker stalled during source replacement. Astra stopped the exact worker and directly recovered/completed the implementation under the user's review/correction authorization. The original script GUID and scene references are intact; no scene-binding repair was necessary.

Scene/prefab/build-settings hashes match the task-start baseline: StageScene, EternalScene, DebugScene, both validation scenes, production Player prefab, EditorBuildSettings, EditorSettings, and CombatValidationSceneBuilder. Existing unrelated dirty changes were preserved. No commit, push, save-slot write, or art asset replacement was performed.

## Verification

Unity compiled the runtime changes and resolved the existing scene's flow component. **5/5 runtime tests passed, 0 failures**, recorded in `Docs/Artifacts/combat_workshop_20260908.xml`:

- Actual Rumia damage/death → portal → LoadingScene → safe room → restart, repeated three times with snapshot assertions.
- Cirno and Daiyousei common damage/death completion.
- Dialogue/spell cancellation pause ownership.
- Player death and scene-based restart.
- Workshop idle startup, duplicate guards, all three registered bosses, reset during combat/spell, lighting restoration, fresh player, and in-place game-over reset.

MCP's first test job did not update its final status after domain reload. The suite was rerun through Unity's TestRunner API with an opt-in, reload-safe `CombatValidationTestReport` callback and exported XML. This turn did not rerun the entire prior 26-test suite.

Game-view capture `Docs/Artifacts/combat_workshop_idle_20260908.png` confirms the idle player, absent boss HP bar, and readable Korean workshop controls without overlapping the player HUD. The room's existing benchmark palette is still very dark even without Rumia's lighting mechanic; background palette/camera scale are a separate remaining visual task. Real mouse click-through was code-reviewed, not OS-input-tested. The preview was stopped and its temporary run-in-background setting restored.
