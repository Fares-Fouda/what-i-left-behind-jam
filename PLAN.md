# What I Left Behind - Unity 2D Jam Plan
Theme: "Take Your Time" (No time-freeze/rewind; player paces themselves to cooperate with a 4-second delayed ghost).
Style: Dark fantasy puzzle-platformer inspired by Fireboy & Watergirl (build greybox skeleton first; apply pixel-art sprite sheets later).
Rules for AI: Only create/edit C# scripts in `Assets/Scripts/`. Never modify `.unity` scene files directly. Always print step-by-step Inspector wiring instructions.

## Milestone 1: Crisp 2D Player Movement [DONE]
- `PlayerController2D.cs`: Left/right movement (`UnityEngine.InputSystem`), variable-height jump, `OverlapCircle` ground check, snappy fall gravity.

## Milestone 2: No-Collision 4-Second Trailing Ghost [DONE]
- `GhostTrail.cs`: Records player's `(Vector2 position, bool flipX)` every `FixedUpdate` into a `Queue`.
- Keeps Ghost disabled/hidden for `4.0f` seconds, then enables it and replays recorded frames; provides `ResetGhost()`.
- Ghost uses `Is Trigger = true` + Kinematic `Rigidbody2D` so there is ZERO physical collision with the Player or walls, while still triggering switches and levers.

## Milestone 3: Fireboy & Watergirl World Mechanics (Skeleton) [DONE]
- `Activatable.cs`: Abstract `MonoBehaviour` base class with `IsActive`, automatic `SpriteRenderer` color feedback (`inactiveColor` / `activeColor`), and shared switch-condition evaluation (`AreRequirementsMet`).
- `PressurePlate.cs`: Inherits from `Activatable`; tracks `"Player"` and `"Ghost"` colliders in a `HashSet<Collider2D>` via `OnTriggerEnter2D`/`Exit2D`.
- `Lever.cs`: Inherits from `Activatable`; toggles `IsActive` when touched by `"Player"` or `"Ghost"` with a `0.5f` cooldown and optional `oneShot` lock.
- `MovingPlatform.cs`: Moves continuously between `pointA` and `pointB` in `FixedUpdate` via `Vector2.MoveTowards` when its `requiredSwitches` condition is met; carries `"Player"` `Rigidbody2D` by frame delta when standing on top (ignores `"Ghost"`).
- `ExitDoor.cs`: Opens (`IsOpen = true`, color feedback) when its `requiredSwitches` condition is met and loads the next Build Settings scene (or reloads and logs `"Level Complete!"` when last).
- `SwitchControlledObject.cs`: Generic reusable controller that toggles a target GameObject active/inactive based on `requiredSwitches` and `requireAll`.
- `LevelReset.cs`: Reloads the active scene when `R` is pressed (`UnityEngine.InputSystem`) or when the Player falls below `fallDeathY`.

## Milestone 4: Art Pass, Levels & Polish
- Slice `IDLE.png`, `RUN.png`, `IDLE_Ghost.png`, and `RUN_Ghost.png` sprite sheets and wire Animator states (`isRunning`).
- Build 5-7 dark fantasy levels, Main Menu, and Win screen.
