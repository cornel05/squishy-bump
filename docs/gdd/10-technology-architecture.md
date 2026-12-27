# 10 Technology and architecture

> IN THIS CHAPTER  Engine choice, component ownership, network authority and performance targets.

## 10.1 Form, view, platform and device

| Template field | Specification |
|---|---|
| Technical Form | Real-time 3D, cute low-poly art with flat colours and soft lighting; physics-driven characters. |
| View | Third-person follow camera per player: distance about 10 m, pitch 45 degrees by default (15–70 with the mouse), zoom with the wheel; closer on L2. The camera never rolls with the fighter. Eliminated players switch to a spectator camera. |
| Platform | Windows 10 or 11 x64 downloadable executable. |
| Language | C# on Unity 6 LTS. In-game text in English ; the Vietnamese option belongs to the full scope. |
| Device | One PC per player with keyboard and mouse. Gamepad support is a stretch goal. Multiplayer needs the PCs on one LAN or hotspot, or Internet access for the relay. |

## 10.2 Engine and implementation rationale

The project uses Unity 6 LTS (6000.x; the exact patch is pinned when the project is created and recorded in the README) with the Universal Render Pipeline. Unity Personal is free for the team, and every package listed below is free at course scale.

| Package | Use in Squishy Bump |
|---|---|
| Netcode for GameObjects 2.x | Session roles (host, client), RPCs, network objects and the custom snapshot channel. |
| Unity Transport 2.x | UDP transport for LAN (direct IP, default port 7777) and relay connections; its network simulator is used for adverse-condition tests. |
| Multiplayer Services (Sessions + Relay) | Full scope: Internet play through a short join code, without port forwarding. Cut from Assignment 02 (D36). |
| Input System | Rebindable actions for move, jump, dash, camera and menus. |
| Cinemachine 3 | Follow, orbit and spectator cameras, impulse-based screen shake. |
| Multiplayer Play Mode | Up to four players on one machine during development; final tests use separate PCs. |

Unity was chosen because it combines a mature 3D physics engine (PhysX), first-party networking with relay support, large learning resources for a team without prior game experience, and a direct Windows build pipeline. Physics that matters for grading (fighter collisions, knockback, weight-class effects, hazard forces) is written by the team on top of PhysX, as described in Section 6.

A02 supports LAN play over UDP 7777; Unity Relay belongs to the full scope (D36). Joined clients use 100 ms snapshot interpolation for every fighter, including their own (D35). The host decides Survival LAN knockouts and replays under D38 (Sections 3.5–3.6).

## 10.3 Components and data ownership

*FIGURE 9  Component architecture and network authority*

| Component | Responsibility | Authoritative data |
|---|---|---|
| SessionManager (ISessionService) | Host, join (LAN or relay), 3D lobby slots, fighter picks, ready state, version check, disconnects | Session members, chosen fighters and phase (host) |
| MatchDirector | Match state machine: Intro, Countdown, Playing, Result, with the time limit; lives and respawns under the Rank rule | Match clock, alive list, lives, elimination order (host) |
| PlayerMotor | Traction-limited movement, jump, class-based Dash, air control | Fighter position, velocity, dash timer, cooldown (host) |
| FighterProfileApplier | Applies the chosen fighter's weight-class profile (mass, radius, top speed, traction) at spawn; fixed for the session | Fighter and class per player (host) |
| CollisionResolver | Custom sphere-sphere detection, Newtonian impulse, class push and Dash factors, positional correction | Velocity-based stun timer (host) |
| Hazards (RingDrop, ArenaCrumble, MovingGround, PusherBlocks, Cannons, IceTiles) | Schedules and simulates floor drops, cannons, tiles, the turntable, obstacle ring, pusher blocks and 105 s Arena Overdrive | Hazard states, seeded schedule (host) |
| BotBrain, DangerMap, GridPathfinder | FSM, utility targeting, danger map and grid A* (Appendix A) | Bot input commands (host) |
| ScoreService | Placements, Rank ring-out points with last-touch credit, Golden Centre Ring tie rules, session ranking, local best records | Session score table (host) |
| LocalPlayerInput | Reads local input and sends sequenced commands | Local only |
| SnapshotBuffer, MatchClientView | Buffers 30 Hz snapshots and interpolates remote and joined-client fighters over a 100 ms buffer (D35; local prediction deferred to P1) | Presentation only |
| RollVisual, CameraRig, EffectsDirector | Upright movement yaw, jelly squash-and-stretch, fighter scale 0.75× on L2, charge smoke, camera follow and shake | Presentation only |
| UI, AudioDirector | HUD, menus, results and sound (Chapters 11 and 12) | Local settings |

All tunable numbers live in ScriptableObject assets: BalanceProfile (Section 6.1), ClassProfile ×3, FruitDefinition ×6 (code class name retained for compatibility; stores the class, colour and 3D .glb model of the six animal fighters Bear/Pig/Cat/Penguin/Chick/Frog), LevelDefinition ×5 (arena, hazards, time limits and per-map visual fighter scale) and BotProfile ×5 (Appendix A). Code reads these assets instead of hard-coding values, so a playtest change is a data change recorded in the change log.

## 10.4 Host authority and message design

The host is the single source of truth. It runs the physics for every fighter, every hazard and every bot at a fixed 60 Hz step. Clients send input; they never send positions or results. This prevents desynchronised collisions and cheating, and it matches Netcode for GameObjects, where networked rigidbodies are simulated by the server and are kinematic on clients.

| Message | Direction | Content, rate and validation |
|---|---|---|
| Input command | Client to host | Sequence number, move vector (clamped to length 1), jump and dash buttons, camera yaw. 60 Hz, unreliable; each packet repeats the last three commands to survive loss. |
| World snapshot | Host to all | Host tick, and for each fighter: position, velocity, lives, flags (isDashing, isStunned, invulnerable), dash cooldown, charge, marked target, last processed input. 30 Hz, unreliable. 255 bytes for six fighters per snapshot. |
| Hazard event | Host to all | Floor-drop warning, tile warning, cannon aim and fire, turntable reversal, pusher departure, Overdrive start (105 s) and Golden Centre Ring (140 s), with the host tick at which they take effect. Reliable. |
| Match event | Host to all | Countdown, ring-out (fighter, credited fighter, tick), respawn, elimination (fighter, rank, tick), match result, score table. Reliable and idempotent by event ID. |
| Lobby state | Host to all | Slots, names, chosen fighters, ready flags, rule, session length, room capacity (2–6), Private/Public mode, password and build version. Reliable. |

Local feel and interpolation (D35). On the host peer, the local player runs directly in the 60 Hz host simulation with zero network latency. On joined LAN clients, client-side prediction and reconciliation (SB-22) were deferred from Assignment 02 (D35) to keep networking reliable within schedule: joined clients send 60 Hz input commands and view both their own fighter and remote fighters through the same 100 ms snapshot interpolation buffer (keeping LAN motion smooth at low ping, though quick braking near edges feels slightly delayed compared to host). Full client-side movement prediction with replay reconciliation (0.3 m smooth correction, 1.5 m snap) remains specified for the post-A02 / P1 milestone.

Bandwidth. A snapshot of six fighters is 255 bytes (9 plus 41 per fighter). At 30 Hz this is about 7.7 KB/s per client, or about 38 KB/s of host upload for five clients, which is small for LAN and relay.

The L1 host sends the drift positions of the ten decorative floats in SB.Floats at 30 Hz, unreliable (D127). Clients follow those positions and animate bobbing locally. The bandwidth estimate above covers fighter snapshots only.

Disconnects. A client that disconnects during a match is eliminated at that tick and keeps its placement and Rank points; its fighter becomes free again. It can rejoin the lobby between matches. If the host leaves, the session ends and clients return to the main menu with a message; host migration is out of scope.

In LAN Survival, a dropout forfeits the active slot under Section 3.5.

## 10.5 Randomness, timing and saves

Every random decision (tile selection, cannon targets, bot rosters, bot fighter picks, bot aim noise, respawn point choice) uses a pseudo-random generator seeded by the host at match start. The same seed reproduces the same hazard schedule, which makes bugs reproducible and keeps a Survival retry fair. Hazard timing is measured in host ticks, never in client wall-clock time, so network delay cannot change when a ring drops or a tile falls.

Local saves (JSON in the user data folder) store settings, key bindings, the last chosen fighter, the best Survival run and the best Rank score. Match state is never saved: a match is short and restarts cleanly.

## 10.6 Performance and test environment

| Target | Value |
|---|---|
| Reference PC | Windows 11, 32 GB RAM, NVIDIA GeForce RTX 4050 Laptop GPU (6 GB), Intel Core i7-12700H CPU. |
| Frame rate | 60 FPS median at 1920×1080; 95th-percentile frame time at most 25 ms |
| Physics | Fixed step 60 Hz; at most 6 fighters, 61 ice tiles on L4 or a 12-ring grid (up to 469 cells) on L5, 4 cannons and 4 projectiles active |
| Network gate | A full 6-player session on separate PCs over one LAN; adverse test at 100 ms RTT and 2% packet loss with the Unity Transport simulator |
| Relay gate · full scope (T16) | A 4-player session through a join code between two different networks |
