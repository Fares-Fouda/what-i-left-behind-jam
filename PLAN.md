# What I Left Behind - Unity 2D Jam Plan
Theme: "Take Your Time" (No time-freeze/rewind; player paces themselves to cooperate with a 4-second delayed ghost).
Style: Dark fantasy puzzle-platformer inspired by Fireboy & Watergirl.
Rules for AI: Only create/edit C# scripts in `Assets/Scripts/`. Drive scene, sprite, prefab, and build configuration via Unity CLI / Pipeline tools without hand-editing `.unity` YAML files directly.

## Milestone 1: Crisp 2D Player Movement [DONE]
- `PlayerController2D.cs`: Left/right movement (`UnityEngine.InputSystem`), variable-height jump, `OverlapCircle` ground check, snappy fall gravity, `Animator` parameter updates (`isRunning`, `isGrounded`, `yVelocity`), and `SetControlsEnabled(bool)` freeze for Win Screen.

## Milestone 2: No-Collision 4-Second Trailing Ghost [DONE]
- `GhostTrail.cs`: Records player's `(Vector2 position, bool flipX, bool isRunning, bool isGrounded, float yVelocity)` every `FixedUpdate` into a `Queue`.
- Keeps Ghost disabled/hidden for `4.0f` seconds, then enables it and replays recorded frames; clears `TrailRenderer` on spawn/`ResetGhost()`.

## Milestone 3: Fireboy & Watergirl World Mechanics [DONE]
- `Activatable.cs`, `PressurePlate.cs`, `Lever.cs`, `MovingPlatform.cs`, `SwitchControlledObject.cs`, `ExitDoor.cs`, `LevelReset.cs`.

## Milestone 4: Lush Mossy Ruin Art, Level 1 Tutorial & Level 2 [DONE]
- `Assets/Sprites/DarkKnight/`, `Assets/Sprites/Environment/`, `Assets/Prefabs/`.
- `Level1.unity` (Flat Dual-Plate Tutorial) and `Level2.unity` (Lever & Moving Platform).

## Milestone 5: Custom UI, MainMenu, Level Selector, Timer HUD & Star Rating [DONE]
- `Assets/Sprites/UI/`: Flood-fill cleaned `BG_MainMenu.png`, `Logo_Title.png`, `Btn_Play.png`, `Btn_HowToPlay.png`, `Btn_Settings.png`, plus ornate 9-sliced `Panel_StoneFrame.png`, `Btn_BlankStone.png`, `Timer_Frame.png`, `Star_Filled.png`, and `Star_Empty.png`.
- `GameSessionStats.cs` & `StarRatingRules.cs`: Tracks per-level timer, restarts, and Soul Flame collectibles (`PlayerPrefs` `Stars_<id>`, `BestTime_<id>`, and `BestFlames_<id>`).
  - **3 Stars:** All Soul Flames collected AND `0` restarts AND `ElapsedTime <= parTimeSeconds` (`00:20` Level 1, `00:40` Level 2).
  - **2 Stars:** At least 2 of the 3 goals met (or all Soul Flames collected on clear).
  - **1 Star:** Awarded on reaching the Exit Door.
- `LevelUIController.cs` & `Assets/Prefabs/LevelUICanvas.prefab`: Top-left Soul Flame HUD (`0 / 3`), top-center `MM:SS` timer plaque + restarts readout, and `STAGE CLEAR!` Win Screen overlay (`NEXT LEVEL`, `REPLAY`, `LEVEL SELECT` left-to-right).
- `MainMenu.unity` (`MainMenuController.cs`) & `LevelSelect.unity` (`LevelSelectController.cs`): Full menu flow with How To Play, Audio Volume / Reset Stars Settings, and 4-card Level Selector (Levels 1–3 playable, Level 4 locked preview).
- Build Settings order: `[0] MainMenu`, `[1] LevelSelect`, `[2] Level1`, `[3] Level2`, `[4] Level3`.

## Milestone 6: Soul Flames, Spectral Gate, Cursed Void Hazard & Death Polish [DONE]
- `Prop_SoulFlame.png` (`32x36`) + `SoulFlame.cs` + `Assets/Prefabs/SoulFlame.prefab`: Bobbing, pulsing, shimmering collectible grabbed by either Player or 4s Echo Ghost (`OnTriggerEnter2D`), spawning 8 cyan pixel spark particles; `3` Soul Flames placed in `Level1.unity` and `Level2.unity`, `5` in `Level3.unity`.
- `Prop_SpectralWall.png` (`64x64` dark enchanted bricks with cyan mortar) + `Assets/Prefabs/SpectralGate.prefab`: Gate barrier unlocked permanently when required plates activate.
- `Hazard_CursedVoid.png` (`64x24`) + `HazardZone.cs` + `Assets/Prefabs/Hazard_CursedVoid.prefab`: Lethal void pool spanning `Level2.unity`'s bottom chasm floor; freezes Player at the surface (`TriggerDeath`), plays `Knight_Death.anim` (`PlayerAnimator`), and reloads after `0.55f` seconds while ignoring `Ghost`.

## Milestone 7: Level 3 ("The Weight of Time") — Pushable Blocks, Floor Spikes & Crumbling Stone [DONE]
- `Prop_PushableBlock.png` (`32x32`) + `PushableBlock.cs` + `Assets/Prefabs/PushableBlock.prefab`: Dynamic stone rune cube (`Mass = 2`, `LinearDamping = 5`, `GravityScale = 3`, `FreezeRotation`, `Continuous`, `0.05` low-friction `PhysicsMaterial2D`), recognized alongside `Player` and `Ghost` by `PressurePlate.cs`.
- `Hazard_Spikes.png` (`32x16` tileable) + `Assets/Prefabs/Hazard_Spikes.prefab`: Tiled dark-iron spike beds driven by `HazardZone.cs`.
- `Terrain_CrumblingStone.png` (`32x32` tileable crimson-cracked stone) + `CrumblingPlatform.cs` + `Assets/Prefabs/CrumblingPlatform.prefab`: Fractured stone platform (`timeBeforeBreak = 0.85f`, `respawnDelay = 3.0f`, `Ground` layer) that shakes horizontally, pulses crimson (`#FF4D4D`), spawns falling pixel debris, disables collision/visuals when stood on by `"Player"` (ignoring `"Ghost"`), and respawns automatically.
- `Assets/Scenes/Level3.unity`: Three-tier dungeon room (`parTimeSeconds = 55f`, `5` Soul Flames):
  1. **Upper Tier:** Pushable Block onto `Plate_UpperBlock` to unlock `Gate_Upper`, crumbling step (`CrumblingPlatform_1`) with `"CRUMBLING STONE — KEEP MOVING!"` hint badge to high right ledge (`SoulFlame_1`).
  2. **Middle Tier:** Raised `MidDeck` (`y = -1.35`, bottom `-1.85` for `3.35` units overhead clearance above bottom pillar) with two crumbling ruins steps (`CrumblingPlatform_2`, `CrumblingPlatform_3`) over `Hazard_Spikes` beds, middle-left alcove (`SoulFlame_2`), and lower-left drop step (`SoulFlame_3`).
  3. **Bottom Tier:** Corner `SoulFlame_4`, `Plate_BottomA`, compact `1.5`-unit bottom spike beds (`Spikes_Bot_1`, `Spikes_Bot_2`) bridged by central pillar (`SoulFlame_5`), and `Plate_BottomB` before `ExitDoor` (4s Echo dual-plate finale).
- Unlocked **Level 3** card in `LevelSelect.unity` (`Par: 00:55`, build index `4`).

## Milestone 8: Level 4 & Final Polish
- Build `Level4.unity` combining all mechanics (`PushableBlock`, `MovingPlatform`, `Lever`, `SpectralGate`, `Hazard_Spikes`, `Hazard_CursedVoid`, `SoulFlame`, `4s Echo`) and unlock the final card in `LevelSelect.unity`.
