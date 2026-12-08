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
- `MainMenu.unity` (`MainMenuController.cs`) & `LevelSelect.unity` (`LevelSelectController.cs`): Full menu flow with How To Play, Audio Volume / Reset Stars Settings, and 4-card Level Selector (Levels 1–2 playable, Levels 3–4 locked previews).
- Build Settings order: `[0] MainMenu`, `[1] LevelSelect`, `[2] Level1`, `[3] Level2`.

## Milestone 6: Soul Flames, Spectral Gate, Cursed Void Hazard & Death Polish [DONE]
- `Prop_SoulFlame.png` (`32x36`) + `SoulFlame.cs` + `Assets/Prefabs/SoulFlame.prefab`: Bobbing, pulsing, shimmering collectible grabbed by either Player or 4s Echo Ghost (`OnTriggerEnter2D`), spawning 8 cyan pixel spark particles; `3` Soul Flames placed in both `Level1.unity` and `Level2.unity`.
- `Prop_SpectralWall.png` (`64x64` dark enchanted bricks with cyan mortar) + `Assets/Prefabs/SpectralGate.prefab`: Gate barrier in `Level1.unity` unlocked by holding Plate A & Plate B simultaneously.
- `Hazard_CursedVoid.png` (`64x24`) + `HazardZone.cs` + `Assets/Prefabs/Hazard_CursedVoid.prefab`: Lethal void pool spanning `Level2.unity`'s bottom chasm floor; freezes Player at the surface (`TriggerDeath`), plays `Knight_Death.anim` (`PlayerAnimator`), and reloads after `0.55f` seconds while ignoring `Ghost`.

## Milestone 7: Levels 3–4 & Final Polish
- Build Levels 3–4 using saved Prefabs (`TerrainPlatform`, `PressurePlate`, `Lever`, `MovingPlatform`, `SpectralGate`, `Hazard_CursedVoid`, `SoulFlame`, `ExitDoor`, `LevelUICanvas`) and unlock them in `LevelSelect.unity`.
