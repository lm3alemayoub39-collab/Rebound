# RE:BOUND

![RE:BOUND cover](Assets/Screenshots/REBOUND_Cover.png)

A fast-paced 2D bounce/platform game built in **Unity 6.6**. The original single-player campaign now includes local split-screen, real online multiplayer with Unity Netcode, global rankings and a 25-chamber co-op campaign.

> **This is a personal, non-commercial project made by AyouDev (lm3alemayoub39-collab). Commercial use is not permitted — see [LICENSE](LICENSE).**

## Features

- **Single-player campaign** — 20 baked levels, four bosses, cosmetics, achievements, leaderboards and persistent progress.
- **Local split-screen** — 2, 3 or 4 players with their own camera, colour, ball skin/trail, claimed input device and nameplate.
- **Online multiplayer** — Unity Netcode for GameObjects + Unity Transport. Create Room, Join Random or Join by Code. Host-authoritative rooms, ready states, puzzle mechanisms, shared energy/checkpoints, revive, goal and ranking.
- **Co-op campaign** — 25 hand-authored chambers across 5 worlds: Cooperation, Synchronization, Connection, Physics and Final Trial. Includes Team Bridge, Double Switch, Co-op Lift, Sync Jump, Color Match, Cube Puzzle, Twin Portals, The Balance and Race Together, plus shared energy, player launch, weight plates, linked movement, sacrifice platforms and shared checkpoints.
- **Solo skip** — solo players can skip co-op-only chambers with `T` / the pause menu skip button.
- **Rankings** — host-persisted leaderboard served through Netcode.

## Opening the project

1. Open Unity **6000.6.0f1** (Unity 6.6).
2. Open the folder `D:\Rebound` as a project.
3. Press Play on the `MainMenu` scene.

No external server is required for multiplayer.

## Controls

| Slot | Device | Steer | Bounce | Aim |
|------|--------|-------|--------|-----|
| 1 | Keyboard | A / D | Space | Mouse |
| 2 | Arrows or gamepad | ← / → | Right Shift / South | Right stick / up |
| 3 | IJKL or gamepad | J / L | I | Right stick / up |
| 4 | Numpad or gamepad | Numpad 4 / 6 | Numpad 8 | Right stick / up |

In local split-screen each player claims its own device in the **LOCAL PLAYERS** panel. Online clients always drive their own ball with the primary keyboard/mouse scheme, even when they are team slot 2–4.

## Testing multiplayer in the Editor

The project includes Unity's **Multiplayer Play Mode** package. Open **Window > Play Mode > Scenarios**, select the `Rebound2P` scenario (main editor + one virtual player), then press Play. In one window click **MULTIPLAYER → CREATE ROOM**, and in the other click **JOIN RANDOM** or enter the room code.

Build test shortcuts:

- `-reboundHost [-reboundLevel N]` — auto-host and start a chamber
- `-reboundJoin <address> [-reboundCode CODE] -reboundName <name>` — auto-join as client
- `-reboundAutoComplete` — auto-complete a chamber for ranking tests

## Documentation

See [MULTIPLAYER.md](MULTIPLAYER.md) for the full networking, controls and verification notes.

## License

Personal non-commercial use only. See [LICENSE](LICENSE).
