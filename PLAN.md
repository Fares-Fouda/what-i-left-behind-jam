# What I Left Behind - Unity 2D Jam Plan
Theme: "Take Your Time" (No time-freeze/rewind; player paces themselves to cooperate with a 4-second delayed ghost).
Style: Dark fantasy puzzle-platformer inspired by Fireboy & Watergirl (build greybox skeleton first; apply pixel-art sprite sheets later).
Rules for AI: Only create/edit C# scripts in `Assets/Scripts/`. Never modify `.unity` scene files directly. Always print step-by-step Inspector wiring instructions.

## Milestone 1: Crisp 2D Player Movement [DONE]
- `PlayerController2D.cs`: Left/right movement, variable-height jump, ground check, snappy fall gravity.

## Milestone 2: No-Collision 4-Second Trailing Ghost
- `GhostTrail.cs`: Records player's `(Vector2 position, bool flipX)` every `FixedUpdate` into a `Queue`.
- Keeps Ghost hidden for `4.0f` seconds, then enables it and replays recorded frames.
- Ghost uses `Is Trigger = true` + Kinematic `Rigidbody2D` so there is ZERO physical collision with the Player or walls, while still triggering switches and levers.

## Milestone 3: Fireboy & Watergirl World Mechanics (Skeleton)
- `Activatable.cs` (base class or interface): Shared active state (`IsActive`) for plates and levers.
- `PressurePlate.cs`: Active while at least one `"Player"` or `"Ghost"` collider is inside its trigger.
- `Lever.cs`: Toggles `IsActive` when touched by `"Player"` or `"Ghost"` (with short cooldown to prevent double-flipping).
- `MovingPlatform.cs`: Moves smoothly between Waypoint A and Waypoint B while its linked `Activatable` (e.g., Lever) is active; carries the Player smoothly.
- `ExitDoor.cs`: Takes a list of `Activatable` switches/levers; opens when ALL of them are active simultaneously and loads the next scene when the Player enters.
- `LevelReset.cs`: Pressing `R` reloads the current scene cleanly.

## Milestone 4: Art Pass, Levels & Polish
- Slice `IDLE.png`, `RUN.png`, `IDLE_Ghost.png`, and `RUN_Ghost.png` sprite sheets and wire Animator states (`isRunning`).
- Build 5-7 dark fantasy levels, Main Menu, and Win screen.