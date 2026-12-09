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
- `Assets/Sprites/UI/`: Flood-fill cleaned `BG_MainMenu.png`, `Logo_Title.png`, `Btn_Play.png`, `Btn_HowToPlay.png`, `Btn_Settings.png`, threshold-cleaned `Logo_ExoticBox.png`, plus ornate 9-sliced `Panel_StoneFrame.png`, `Btn_BlankStone.png`, `Timer_Frame.png`, `Star_Filled.png`, and `Star_Empty.png`.
- `GameSessionStats.cs` & `StarRatingRules.cs`: Tracks per-level timer, restarts, and Soul Flame collectibles (`PlayerPrefs` `Stars_<id>`, `BestTime_<id>`, and `BestFlames_<id>`).
  - **3 Stars:** All Soul Flames collected AND `0` restarts AND `ElapsedTime <= parTimeSeconds` (`00:06` Level 1, `00:08` Level 2, `00:17` Level 3, `00:16` Level 4).
  - **2 Stars:** At least 2 of the 3 goals met (or all Soul Flames collected on clear).
  - **1 Star:** Awarded on reaching the Exit Door.
- `LevelUIController.cs` & `Assets/Prefabs/LevelUICanvas.prefab`: Top-left Soul Flame HUD (`0 / 3`), top-center `MM:SS` timer plaque + restarts readout, and `STAGE CLEAR!` Win Screen overlay (`NEXT LEVEL`, `REPLAY`, `LEVEL SELECT` left-to-right).
- `MainMenu.unity` (`MainMenuController.cs`, `MainMenuModals.cs`) & `LevelSelect.unity` (`LevelSelectController.cs`): Full menu flow with How To Play, Audio Volume / Reset Stars Settings, bottom-right Exotic Box developer logo modal (`Developed by: Fares Fouda, Mohamed Waleed`), bottom-left Credits modal (Inspector-editable `TextArea` fields), and 4-card Level Selector (Levels 1–4 playable).
- Build Settings order: `[0] MainMenu`, `[1] LevelSelect`, `[2] Level1`, `[3] Level2`, `[4] Level3`, `[5] Level4`.

## Milestone 6: Soul Flames, Spectral Gate, Cursed Void Hazard & Death Polish [DONE]
- `Prop_SoulFlame.png` (`32x36`) + `SoulFlame.cs` + `Assets/Prefabs/SoulFlame.prefab`: Bobbing, pulsing, shimmering collectible grabbed by either Player or 4s Echo Ghost (`OnTriggerEnter2D`), spawning 8 cyan pixel spark particles; `3` Soul Flames placed in `Level1.unity` and `Level2.unity`, `5` in `Level3.unity`.
- `Prop_SpectralWall.png` (`64x64` dark enchanted bricks with cyan mortar) + `Assets/Prefabs/SpectralGate.prefab`: Gate barrier unlocked permanently when required plates activate.
- `Hazard_CursedVoid.png` (`64x24`) + `HazardZone.cs` + `Assets/Prefabs/Hazard_CursedVoid.prefab`: Lethal void pool spanning `Level2.unity`'s bottom chasm floor; freezes Player at the surface (`TriggerDeath`), plays `Knight_Death.anim` (`PlayerAnimator`), and reloads after `0.55f` seconds while ignoring `Ghost`.

## Milestone 7: Level 3 ("The Weight of Time") — Pushable Blocks, Floor Spikes & Crumbling Stone [DONE]
- `Prop_PushableBlock.png` (`32x32`) + `PushableBlock.cs` + `Assets/Prefabs/PushableBlock.prefab`: Dynamic stone rune cube (`Mass = 2`, `LinearDamping = 5`, `GravityScale = 3`, `FreezeRotation`, `Continuous`, `0.05` low-friction `PhysicsMaterial2D`), recognized alongside `Player` and `Ghost` by `PressurePlate.cs`.
- `Hazard_Spikes.png` (`32x16` tileable) + `Assets/Prefabs/Hazard_Spikes.prefab`: Tiled dark-iron spike beds driven by `HazardZone.cs`.
- `Terrain_CrumblingStone.png` (`32x32` tileable crimson-cracked stone) + `CrumblingPlatform.cs` + `Assets/Prefabs/CrumblingPlatform.prefab`: Fractured stone platform (`timeBeforeBreak = 0.85f`, `respawnDelay = 3.0f`, `Ground` layer) that shakes horizontally, pulses crimson (`#FF4D4D`), spawns falling pixel debris, disables collision/visuals when stood on by `"Player"` (ignoring `"Ghost"`), and respawns automatically.
- `Assets/Scenes/Level3.unity`: Three-tier dungeon room (`parTimeSeconds = 17f`, `5` Soul Flames):
  1. **Upper Tier:** Pushable Block onto `Plate_UpperBlock` to unlock `Gate_Upper`, crumbling step (`CrumblingPlatform_1`) with `"CRUMBLING STONE — KEEP MOVING!"` hint badge to high right ledge (`SoulFlame_1`).
  2. **Middle Tier:** Raised `MidDeck` (`y = -1.35`, bottom `-1.85` for `3.35` units overhead clearance above bottom pillar) with two crumbling ruins steps (`CrumblingPlatform_2`, `CrumblingPlatform_3`) over `Hazard_Spikes` beds, middle-left alcove (`SoulFlame_2`), and lower-left drop step (`SoulFlame_3`).
  3. **Bottom Tier:** Corner `SoulFlame_4`, `Plate_BottomA`, compact `1.5`-unit bottom spike beds (`Spikes_Bot_1`, `Spikes_Bot_2`) bridged by central pillar (`SoulFlame_5`), and `Plate_BottomB` before `ExitDoor` (4s Echo dual-plate finale).
- Unlocked **Level 3** card in `LevelSelect.unity` (`Par: 00:17`, build index `4`).

## Milestone 8: Level 4 ("Echoes in Reverse") — Time Reversal Rift & Finale [DONE]
- `VFX_TimeReversalZone.png` (`32x64` tileable violet/cyan portal with double `<<` chevrons) + `TimeReversalZone.cs` + `Assets/Prefabs/TimeReversalZone.prefab`: Player-only trigger (`cooldown = 0.6f`) that warps the Player directly to the active Ghost's position, zeroes velocity, spawns `PhantomStepVFX` bursts at both departure and arrival points, and plays an audio chime.
- `Assets/Scenes/Level4.unity`: Three-part finale (`parTimeSeconds = 16f`, `5` Soul Flames):
  1. **Upper-Left Start & Moving Crossing:** `UpperLeftStart` (`SoulFlame_1`), continuous `MovingPlatform_Left` over `Hazard_Spikes` (`SoulFlame_2`), leading to `UpperMidAnchor_Left/Right` before `SpectralGate_Mid` (`stayOpenOnceUnlocked = false`).
  2. **Lower Chamber & Time Reversal Anchor Puzzle:** `PushableBlock_1` onto `Plate_Chamber` to hold `SpectralGate_Mid` open (`SoulFlame_3`), plus `TimeReversalZone_1` (`"RIFT WARPS YOU TO YOUR ECHO"`) to warp back up to the Ghost's position on the upper ledge.
  3. **Upper-Right Finale:** Two `CrumblingPlatform` steps over `Hazard_Spikes` (`SoulFlame_4`), leading to `UpperRightFinale` (`SoulFlame_5`, `Plate_FinalA`, `Plate_FinalB`, `ExitDoor` with `stayOpenOnceUnlocked = true`).
- Added `Level4.unity` at Build Settings index `5`, unlocked **Level 4** card in `LevelSelect.unity` (`"Echoes in Reverse"`, `Par: 00:16`), and verified Level 3's `NEXT LEVEL` advances to Level 4.


## Milestone 9: Downward Pogo Ability & Level 5 ("Abyssal Leap") [DONE]
- **Pogo ability** (`PlayerController2D.cs`, `[SerializeField] public bool pogoUnlocked = false`): off on `Player.prefab` and in `Level1`–`Level4`, enabled only on the `Player` in `Level5.unity`.
  - While airborne, **Down (`S` / `DownArrow`) + Attack (`Left Mouse`, `J`, `K`, `Z`, `X`)** performs a downward slash (`0.22s` cooldown) that spawns `VFX_DownSlash` under the boots (`sortingOrder = 6`, `0.16s` fade).
  - `Physics2D.OverlapBoxAll` (`1.25 x 0.95` below the soles) looks for spikes (collider name contains `"Spike"` or tag `"Hazard"`). A hit launches the knight (`pogoBounceForce = 14.3`, about 1.1x jump), starts `pogoInvulnTimer = 0.16s`, plays `AudioManager.Instance.PlayPogo()` and bursts `PhantomStepVFX` sparks at the contact point.
  - `HazardZone.cs` ignores the Player while `IsPogoInvulnerable`, so a successful pogo never triggers `TriggerDeath()`. It now checks on both `OnTriggerEnter2D` and `OnTriggerStay2D`.
  - `GhostTrail.cs` records `PogoCount` changes per frame, so the 4s Echo flashes `VFX_DownSlash` beneath its feet when it replays a spike bounce.
- Assets: `Assets/Sprites/Player/VFX_DownSlash.png` (`36x18`), `Assets/Audio/SFX_Pogo.wav` (`0.16s`, registered as `sfxPogo` in `Resources/AudioManager.prefab`), `DownSlashVFX.cs`, `Assets/Prefabs/DownSlashVFX.prefab` (+ `Resources/DownSlashVFX.prefab` for the Ghost).
- `Assets/Scenes/Level5.unity` (`levelId = "Level5"`, `parTimeSeconds = 22f`, `5` Soul Flames):
  1. **Upper-Left Start & Forgiving Pogo Pit:** `StartCliff` with the `"POGO UNLOCKED"` hint, `Spikes_Pit1` with `SoulFlame_1/2` floating above it, landing on `CentralPillar`.
  2. **Spike-Pogo Chain:** stepped `Spikes_Bed1` / `Spikes_Bed2` (too wide to jump), `SoulFlame_3` high above bed 2 as a pogo reward, onto `HighLedge` (`SoulFlame_4`, `Plate_A`).
  3. **Drop-Down Echo Finale:** right-hand shaft down to the corridor under `HighLedge` with `SoulFlame_5`, `Plate_B` and `ExitDoor` (`requiredSwitches = [Plate_A, Plate_B]`, `stayOpenOnceUnlocked = true`). The Echo pogoes onto `Plate_A` while you stand on `Plate_B`.
- Build Settings: `[0] MainMenu`, `[1] LevelSelect`, `[2] Level1`, `[3] Level2`, `[4] Level3`, `[5] Level4`, `[6] Level5` (Level 4's `NEXT LEVEL` loads `Level5` via `buildIndex + 1`).
- `LevelSelect.unity`: 5 cards in a 3-over-2 grid (`Card_Level5`, `Par: 00:22`); `MainMenuController.KnownLevelIds` now includes `"Level5"` for Reset Saved Stars.

## Milestone 10: Final Stage — Level 6 ("Mastery of Time") [DONE]
- `Assets/Scenes/Level6.unity` (`levelId = "Level6"`, `levelDisplayName = "Level 6: Mastery of Time"`, `parTimeSeconds = 35f`, `pogoUnlocked = true`, `5` Soul Flames, `28 x 15.6` arena):
  1. **Upper-Left Start:** `StartLedge` (`-12.2, +2.8`) with `Lever_Start` activating `MovingPlatform_1` (`-9.4..-6.2`) over `CursedVoid_Left` (`-10.4..-5.4`, `SoulFlame_1` at `(-7.8, +3.3)`).
  2. **Center-Left Mandatory Pogo Climb:** `LowSpikeTerrace` (`+0.2` with `Spikes_Terrace`) requiring downward spike-pogo to reach `HighPogoLedge` (`+3.0`, `+2.8` higher, `SoulFlame_2`), across two `CrumblingPlatform` steps to `EchoAnchorLedge` (`+2.4`) before framed `SpectralGate_Mid` (`X = +5.0`, `GateCeilingColumn` above).
  3. **Open Drop Shaft & Lower Chamber:** Unobstructed drop (`X = 1.2..2.8`) into `LowerChamberFloor` (`-4.2..+5.6`, `Y = -6.4`) with `PushableBlock_1`, `Plate_Chamber` (holding `SpectralGate_Mid` open), `SoulFlame_3`, `TimeReversalZone_1` (`<<`), and unclipped hint badge.
  4. **Right Finale:** `TakeoffLip` (`+2.0`) across `3.1`-unit elevated `Spikes_FinalPogo` chasm (`SoulFlame_4`) requiring mid-gap spike-pogo onto `FinalExitPlatform` (`+2.6`, `SoulFlame_5`, `Echo_Plate_A`, `Echo_Plate_B`, `ExitDoor` with `stayOpenOnceUnlocked = true`).
- Build Settings (`0..8`): `MainMenu`, `LevelSelect`, `IntroCutscene`, `Level1`–`Level6`.
- `LevelSelect.unity`: 6-card `2 × 3` grid (`Card_Level6`, `"Mastery of Time"`, `Par: 00:35`).
