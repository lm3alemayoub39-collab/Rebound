# RE:BOUND — Netcode Multiplayer, Split-Screen & Co-op Chambers

## Networking stack

Multiplayer now uses **Unity Netcode for GameObjects 2.14** with **Unity Transport** and is tested with Unity 6's **Multiplayer Play Mode** package. No external Python server is used.

- **Create Room** starts a Netcode host on the address/port in the UI (default `127.0.0.1:7777`) and generates a 4-character room code.
- **Join Random** starts a Netcode client to that address and joins the open host room.
- **Join by Code** connects and sends the code; the host rejects a wrong code.
- Host is authoritative for rooms, ready states, puzzles, shared energy/checkpoints, revive, goal completion and the leaderboard. Clients stream their own ball state to the host at 20 Hz and receive host snapshots.
- The leaderboard is persisted by the host in `Application.persistentDataPath/rebound_netcode_ranking.json` and served to clients through Netcode messages.
- Local split-screen remains fully offline, with explicit per-player device claiming and a dedicated camera per player.

## Testing in the Editor (Multiplayer Play Mode)

1. Open **Window > Play Mode > Scenarios** (Multiplayer Play Mode is installed).
2. Create/select a scenario with the **Main Editor** plus one to three additional **Editor Instances**.
3. Press Play. The main editor clicks **MULTIPLAYER → CREATE ROOM**.
4. In each virtual player window, click **MULTIPLAYER → JOIN RANDOM** (or **JOIN** with the room code).
5. The host sees every player in the lobby, can start any unlocked chamber, and all windows load the same co-op scene.

Build test shortcut: the standalone player accepts
`-reboundHost [-reboundLevel N]` to auto-host/start a chamber and
`-reboundJoin <address> [-reboundCode CODE] -reboundName <name>` to auto-join as a client.

## Controls

| Slot | Device | Steer | Bounce | Aim |
|------|--------|-------|--------|-----|
| 1 | Keyboard | A / D | Space | Mouse |
| 2 | Gamepad 1 or arrows | Left / Right | Right Shift / South | Right stick / up |
| 3 | Gamepad 2 or IJKL | J / L | I | Right stick / up |
| 4 | Gamepad 3 or numpad | Numpad 4 / 6 | Numpad 8 | Right stick / up |

In local play the device comes from the claimed **LOCAL PLAYERS** panel, not the slot index. **Online clients always use the primary keyboard/mouse scheme (A/D, Space, mouse aim) for their own ball**, even when they are team slot 2, 3 or 4; team slots only determine colour and lobby order. `T` requests a solo skip.

## 25 Co-op Chambers

Five worlds of five chambers each: Cooperation, Synchronization, Connection, Physics and Final Trial. All 25 scenes are baked, include spawn markers, a player template, goal and puzzle devices, and have validated mechanism/portal links.

## Verification

- Unity compile: clean.
- Netcode host creation, room code, client hello, room broadcast, ready, level start broadcast, relay begin/snapshot, result submission and leaderboard fetch verified in Play Mode.
- Local split-screen: two viewports, two players, two nameplates, unique claimed inputs, private cameras, switch→bridge activation and team completion verified.
- All 25 scenes validated for missing scripts, bootstrap indices and broken links.
