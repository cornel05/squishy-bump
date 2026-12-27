# 11 Interface

> IN THIS CHAPTER  Screen flow, HUD, menus, the 3D lobby and accessibility.

Drafted by Đình Duy from the mockups in Section 12.6, for review by Minh Nhật.

## 11.1 Screen flow

The interface follows the session flow of Section 5.3. From the main menu the player chooses Single Player or Create Server / Find Server (LAN Multiplayer). Players enter the walkable 3D lobby inside the STAR CATCHER claw machine to pick one of six animal fighters beneath floating class stat cards (card_heavy / card_normal / card_light), choose the rule and session length at the Lobby Console (console_lobby.png) or browse LAN rooms via Find Server (console_rooms.png + lobby_row.png). Every match goes through a 6 s flyover, a 2.5 s arena card (a click skips both), countdown, HUD and match result, and the final match leads to the WINNER page.

When entering the lobby from the menu, an overview of STAR CATCHER shows PRESS ANY KEY TO PLAY. Pressing a key or clicking starts the camera move. The lobby UI and controls return on release. Returning from results does not replay the overview (SB-104).

| Screen | Content | Exit |
|---|---|---|
| Main menu | Single Player, Create Server, Find Server, Settings, Credit, Exit Game | 3D lobby, Find Server, Settings, Credit |
| Multiplayer: Create / Find Server | Create Server opens a LAN room in the 3D lobby; Find Server opens console_rooms.png listing LAN rooms (lobby_row.png), with direct IP entry and optional room password | 3D lobby |
| Rule select (lobby console) | Desk console, not a separate screen; keeps the last saved choice, Survival at first. Survival (one life, last fighter standing) and Rank (three lives, points per ring-out) | Stays in the 3D lobby |
| 3D lobby (STAR CATCHER) | Walkable interior of the STAR CATCHER claw machine (Lobby.glb). Six floor pads with floating class cards (card_heavy, card_normal, card_light): step onto a pad to pick that animal (taken fighters are locked). Match Setup opens the Lobby Console (console_lobby.png) with Match Setup / Map tabs, Survival/Rank rule, length L1–Lk, capacity 2–6, Private/Public mode and password. A 5 s countdown starts once players are ready | Arena card |
| Arena card and countdown | Arena name and one-line challenge (Appendix B.3); 3-2-1-GO | Match (HUD) |
| Match result | Full-screen page with ranks (SCORE only in Rank) and the buttons Retry, Next or Continue | Next level, retry (Survival Single); after the last level, the ending cutscene (Single), then the WINNER page |
| WINNER page | Top three fighters as 3D models; SCORE only in Rank; on LAN only the host presses NEXT | 3D lobby |

*FIGURE 10  Screen flow*

## 11.2 HUD

The HUD keeps the centre of the screen free for the arena. Information sits in the four corners, and the only element allowed near the centre is a hazard banner, which never covers the floor around the player's fighter.

| Element | Position | Content and update rule |
|---|---|---|
| Lives or fighters left | Top left | Rank: the player's life hearts and the 2 s respawn countdown. Survival: fighters remaining / total, updated on each confirmed elimination |
| Match clock | Top centre | Time left out of 150 s (L1: time to the next ring drop); pulses amber at Overdrive (105 s) and turns red in the last 10 s alongside the Golden Centre Ring |
| Scoreboard | Top right | Ranked list in fighter colours with "(YOU)"; Rank: points and lives; Survival: OUT for fighters that fell; Tab opens the full scoreboard |
| Hazard banner | Below the clock | Short text such as "Flood in 3 s!", "Ring falls in 3 s!", "OVERDRIVE!" and "10 seconds left!"; at most one at a time |
| Fighter and class panel | Bottom left | 3D-rendered fighter avatar (avatar_0–5.png) and name with the class badge (for example Heavy · 15 kg); Rank session points are on the standings board at the top right |
| Dash | Bottom left, inside the fighter panel | Ring: yellow while a Light fighter charges, white on cooldown (2.0 s Light, 2.5 s Normal), green when ready; hidden for Heavy |
| Key hints | Bottom right | Not in the current build; the tutorial teaches the jump and dash keys (Section 9.3) |

Players who are out of the match switch to the spectator camera, which follows a surviving fighter and cycles with the left and right keys. A small "Spectating" label and the remaining fighters stay on screen. Under Rank, a fighter waiting to respawn keeps its own camera and sees the 2 s countdown instead.

## 11.3 Menus, lobby and results

The interface uses Creative's handheld-console UX/UI kit (SB-75, SB-77) built on deep purple (#410E9E), pink accent (#FD5FB0) and cyan-mint (#3ED5D0) with chunky rounded outlines and buttons. Inside the STAR CATCHER 3D lobby, the host interacts with Match Setup to open console_lobby.png (rule, session length L1–Lk, capacity 2–6, Private/Public toggle and password), while joining clients browse LAN rooms via console_rooms.png (with lobby_row.png entries). Each character stand floats its class stat card (card_heavy.png, card_normal.png, card_light.png) showing weight, max speed, dash and grip. Esc opens Settings or Leave, and connection errors are specific: wrong version, wrong password, room full, host unreachable or host left.

The Esc menu pauses only in Single Player. In Multiplayer it opens an overlay with Settings and Leave while the match continues. Results screens show the outcome first and wait at least 3 s before the continue buttons appear, so nobody skips them by accident.

## 11.4 Accessibility and comfort

- Every warning pairs colour with a shape and a sound; the game is playable with sound off or in greyscale (test LD10).

- Fighters differ in shape and colour, and weight classes in size and badge, not only colour.

- Action bindings support saved JSON overrides (with an in-game key rebinding UI screen planned for P1, D37); mouse sensitivity and camera distance are adjustable.

- Screen shake can be turned off; flashing stays at 2 Hz or below.

- Every cutscene line is subtitled.

- The interface is in English; a Vietnamese interface sharing the same layout belongs to the full scope.

## 11.5 Input and feedback reference

Key bindings and action feedback are specified in Section 3.4 and the action priorities in Section 4.4. The interface reflects every host-confirmed event within one snapshot (about 33 ms): ring-outs, respawns, eliminations, cooldowns, warnings and results.
