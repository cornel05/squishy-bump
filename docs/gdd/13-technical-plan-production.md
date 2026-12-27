# 13 Technical plan and production

> IN THIS CHAPTER  Engine, components, asset list, MVP and full scope, milestones and roles.

## 13.1 Engine and rationale

Squishy Bump is developed with Unity 6, C# and the Universal Render Pipeline (URP). The engine suits spherical characters, stylised toy environments and challenges built on motion, collision and push forces. Simple materials (a glossy jelly shader for the fighters) and moderate lighting keep the production volume under control.

| Choice | Role and reason |
|---|---|
| Unity 6 | Scenes, physics, animation, interface and test tools in one environment |
| C# | Character control, match rules, hazards, AI and interface |
| URP | Fits the low-poly art direction and scales display quality |
| Netcode for GameObjects, Unity Transport | State synchronisation between machines; Multiplayer over LAN |
| Multiplayer Services / Relay | Internet connection added once the LAN flow is stable |

## 13.2 Architecture and main components

Systems are organised by responsibility so that the team can build, integrate and test them independently. Single Player and Multiplayer share the movement, weight-class, collision and hazard logic, which keeps gameplay consistent. The component list, data ownership and message design are specified in Sections 10.3–10.4.

| Component | Main responsibility |
|---|---|
| SessionManager (ISessionService) | Session, Single Player or Multiplayer, participants, chosen fighters, rule and session length |
| MatchDirector | Preparation, countdown, play and result states; tracks remaining fighters, lives and respawns, confirms eliminations and ends the match |
| LocalPlayerInput / PlayerMotor | Receives commands and performs upright movement, jump and class-based Dash |
| FighterProfileApplier | Applies the Heavy / Normal / Light profile of the chosen fighter at spawn; fixed for the session |
| CollisionResolver | Collisions, push forces and physical interaction with opponents and the environment |
| Hazards (RingDrop, ArenaCrumble, MovingGround, PusherBlocks, Cannons, IceTiles) | Controls floor drops, turntable, obstacle ring, pusher blocks, cannons, vanishing tiles and 105 s Arena Overdrive; warnings synchronised with impact |
| BotBrain / Sensors | Observe opponents, edges and hazards to drive the five Single Player bots through the same character controls |
| ScoreService | Match and session standings for Survival and Rank. Points and last-touch scoring apply to Rank. |
| CameraRig / RollVisual | Camera and upright facing, jelly squash-and-stretch and expressions of the fighters |
| UI / AudioDirector / LobbyWorld | Menus, the walkable 3D lobby (fighter pads, host console, info board), HUD, results and sound feedback |

Multiplayer authority. The host runs physics, collisions, hazards, lives, eliminations and results. Clients send input and use confirmed state for visuals, HUD and sound. The host confirms placements in both rules and scores in Rank. Fighter, class, hazard and arena profiles are ScriptableObjects. Sections 3.5–3.6 define scoring, end conditions and ties. A six-PC LAN run is a validation target (T06).

## 13.3 Asset list

Assets are produced by the team with AI image tools and procedural code, then adjusted to one cute toy style, a bright palette and clear readability in play. Every asset and its generator is declared in Appendix C; the current visual targets are in Chapter 12.

| Asset group | Content | Requirement |
|---|---|---|
| Characters | Six 3D animal .glb models (Bear, Pig, Cat, Penguin, Chick, Frog), six 2D avatars (avatar_0–5.png), upright squash rig, 0.75× on L2 | Six animals distinguishable by headgear, silhouette and colour; class readable by size and lobby cards; clear move/jump/dash feedback |
| Environment | Five Creative 3D arenas (L1 pool island, L2 circus music box, L3 fishing board, L4 snow village + ice tiles, L5 brick castle) and STAR CATCHER lobby (Lobby.glb) | Matches physics layouts; never hides edges or warnings |
| UI | Main menu, Find Server console (console_rooms + lobby_row), Lobby Console (console_lobby), class cards (card_heavy/normal/light), HUD and WINNER podium | Readable; 3D avatars, class stat cards and life hearts clear at a glance |
| VFX | Impact, dash, Overdrive tint, Golden Centre Ring, ring drops, cannons, warnings, breaking floor, falls and respawn | Synchronised with impact; warnings use red flashing plus a clear shape |
| SFX | Footsteps/squelch, squish impact, dash, cannons, Overdrive cue, ring and floor warnings, last-10-seconds tick, breaking floor, falls, respawn, win/lose and UI | Clear feedback paired with visual signals |
| Music | Menu, match and result music | Playful; never masks warning sounds |
| Story content | Opening and ending scenes and play-area cards | Follows the approved script; reuses existing characters and environments |

During the MVP the team uses placeholder assets to validate gameplay, then replaces them with final versions. Integrated assets must keep fighters, edges and warnings readable even when many effects play together.

## 13.4 MVP and full scope

The MVP is the acceptance baseline for Assignment 02: complete matches from the 3D lobby to the session result on all five levels, in Single Player and in LAN Multiplayer, under both session rules. The P0 tests of Section 14.3 define its acceptance.

| Area | MVP (required) | Done when |
|---|---|---|
| Arenas | L1 Training Ring to L5 Chaos Core with hazards H01–H07, 105 s Arena Overdrive and the 150 s Golden Centre Ring limit | Valid spawns and respawns; floor, edge and warnings readable; T09, T10, T20 pass |
| Controls and fighter classes | Move upright, jump, class-based Dash; six fighters with three class profiles fixed per session | Stable inputs; correct profile and HUD badge; T03 passes |
| Physics | Custom Newtonian impulse collisions, traction, ice, cannon forces, surface motion, Overdrive and floor drops | T01–T03, T07–T10 pass |
| Single Player | One human and five bots D1–D5; Survival and Rank over L1–L5; tutorial | T04, T05, T13 pass |
| LAN Multiplayer | Two to six humans; 3D lobby with fighter pads and host console; ready and start; both rules; session length L1 to Lk | Acceptance targets are T06, T11, T12 and T18. See Section 14.3 for evidence and open runs. |
| Interface and feedback | Menus, 3D lobby, HUD, results; placeholder art and sound | Class, lives, fighters left, dash cooldown and time readable |

The historical A02 plan classified Unity Relay, the Single Player opening and ending cutscenes, and final art and audio in the full scope, with P1 acceptance. The current build implements the Single Player cutscenes (SB-71). Internet sessions via Unity Relay still belong to the full scope. Gamepad support is a stretch goal. Local split-screen, host migration, ranked matchmaking, a skin shop, in-match class switching and stat upgrades are out of scope.

## 13.5 Milestones and roles

The Assignment 02 deadline was 23:59 on 25 November 2026 (D33). The table gives the historical M0–M5 plan. Implementation and acceptance evidence is in [docs/testing.md](../testing.md). Work continued after the deadline: GDD v1.6 on 30 November 2026, v1.7 on 23 December, and final v1.8 on 27 December. See [docs/IMPLEMENTATION_PLAN_A02.md](../IMPLEMENTATION_PLAN_A02.md).

| Milestone | Date | Main output | Owners | Exit condition |
|---|---|---|---|---|
| M0 Setup | 15/11 | Repository and Unity project; shared data and interfaces | Đình Duy; Minh Nhật reviews | The project opens and compiles on both machines |
| M1 Core loop | 17/11 | Movement, collisions, ring-out and results on L1 | Đình Duy: physics, presentation. Minh Nhật: match, bots | One L1 match from countdown to result with one player and five D1 bots |
| M2 Network & rules | 19/11 | LAN play, match and session rules, disconnect handling | Đình Duy: sync. Minh Nhật: rules, sessions, disconnects | PCs on a LAN finish L1 with the same result; a disconnect does not crash the game; Rank works |
| M3 Hazards & bots | 21/11 | All five levels; hazards H01–H07; bots D1–D5 | Đình Duy: H01–H05, H07, L2, L3. Minh Nhật: H06, AI, L1, L4, L5 | T09 and T10 pass; bots D2–D5 run |
| M4 Freeze & playtest | 23/11 | Scope freeze, playtest, blocking bugs fixed first | Both | All P0 tests run and recorded; no blocking bug |
| M5 Submission | 25/11 | Windows build, README, credits, change log, test record, playtest report | Đình Duy: build, README. Minh Nhật: submission documents | The build runs by following the README |

Coordination. Đình Duy owns physics and presentation, hazards H01–H05 and H07, network sync, menus, levels L2 and L3, and the build. Minh Nhật owns AI, rules and scoring, match and session events, disconnects, hazard H06, the HUD, lobby, results and tutorial, levels L1, L4 and L5, and the submission documents. Core and App are shared, and both members review changes that cross modules. Change control. If progress slips, the team protects the match flow and LAN play first and reduces decoration, animation or full-scope items. Any reduction of committed content is agreed and logged in Appendix D. LAN and Internet results are accepted separately.

PART V · PROOF
