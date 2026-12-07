\# What I Left Behind - Unity 2D Jam Plan

Theme: "Take Your Time" (No time-freeze/rewind; player paces themselves to cooperate with a 4-second delayed shadow).

Rules for AI: Only create/edit C# scripts in `Assets/Scripts/`. Never modify `.unity` scene files directly. After writing scripts, list exact Inspector setup steps.



\## Milestone 1: Crisp 2D Player Movement

\- `PlayerController2D.cs`: Left/right movement, variable-height jump, ground check via overlap circle, snappy fall gravity.

\- Simple square sprite with Rigidbody2D (Freeze Rotation Z) and BoxCollider2D.



\## Milestone 2: 4-Second Trailing Ghost (FIFO Queue)

\- `GhostTrail.cs`: Records player's `(Vector2 position, bool flipX)` every `FixedUpdate` into a `Queue`.

\- Spawns/moves a semi-transparent Ghost sprite once 4.0 seconds of frames have buffered.

\- Ghost has a trigger collider (for switches) plus a one-way platform collider on its head so the player can jump onto their past self.



\## Milestone 3: Heist Mechanics (Switches, Doors, Lasers)

\- `PressurePlate.cs`: Detects Player OR Ghost tag on trigger; opens linked `VaultDoor.cs` while pressed.

\- `LaserHazard.cs`: Resets current scene immediately on contact with the Player (does not kill the Ghost).



\## Milestone 4: Game Loop \& Polish

\- `LevelExit.cs`: Loads next scene when Player reaches the exit.

\- `GameManager.cs`: `R` key quick-restart, simple Main Menu scene, and Win screen.

