# Appendix C Asset and AI-generation ledger

> IN THIS CHAPTER  Every asset with its generator, licence and AI declaration.

## C.1 Current asset ledger

The table lists the main assets in the current GDD. The per-file ledger includes the final audio mix, original source, licence and processing. See [docs/asset-ledger.csv](../asset-ledger.csv) for the full record.

| ID | Asset | Generator | Licence and declaration |
|---|---|---|---|
| SB76-CH | Six 3D animal fighters: Bear.glb, Cat.glb, Chick.glb, Frog.glb, Penguin.glb, Pig.glb (Assets/_Project/Art/Characters/) | Blender / glTF (Creative team, SB-76) | Internal team asset (approved); fully replaces earlier concept |
| SB76-AV | Six UI fighter avatars: avatar_0.png … avatar_5.png (Assets/_Project/Art/UI/Resources/UI/) | Rendered from SB-76 3D character models | Internal team asset (approved); used in HUD, Lobby and Results |
| SB76-LOB | STAR CATCHER 3D claw-machine lobby: Assets/_Project/Art/Lobby/Lobby.glb | Blender / glTF (Creative team, SB-76) | Internal team asset (approved); no Sketchfab sources |
| SB75-UI | Core UX/UI kit (Logo, Start Screen bg_start.png, Settings, Pause, Round Score, WINNER Podium, HUD hearts/timer/board/weight, medals) | Creative team UX/UI kit (SB-75) | Internal team asset (approved); palette #410E9E, #FD5FB0, #3ED5D0 |
| SB77-UI | Lobby UI kit: console_lobby.png, console_rooms.png, lobby_row.png, card_heavy.png, card_normal.png, card_light.png (Assets/_Project/Art/UI/Resources/UI/) | Creative team UX/UI kit (SB-77) | Internal team asset (approved); used for Lobby Console, Find Server and class stat cards |
| SB78-L1 | L1 Training Ring: Map1Demo.glb; round floats PhaoTron1.glb, PhaoTron2.glb, PhaoTron3.glb; unicorn floats PhaoUnicorn1.glb, PhaoUnicorn2.glb, PhaoUnicorn3.glb; four island rings Vong1.glb, Vong2.glb, Vong3.glb, Vong4.glb (Assets/_Project/Art/Levels/L1/) | Blender / glTF (Creative team, SB-78) | Internal team asset (approved) |
| SB78-L2 | L2 Moving Ground: Assets/_Project/Art/Levels/L2/L2.glb | Blender / glTF (Creative team, SB-78) | Internal team asset (approved); fighter scale 0.75× |
| SB78-L3 | L3 Cannon Court: Assets/_Project/Art/Levels/L3/Map3.glb | Blender / glTF (Creative team, SB-78) | Internal team asset (approved) |
| SB78-L4 | L4 Frost Ring: Assets/_Project/Art/Levels/L4/map 4.glb and ice tile cuc bang 2.glb | Blender / glTF (Creative team, SB-78) | Internal team asset (approved) |
| SB78-L5 | L5 Chaos Core: Assets/_Project/Art/Levels/L5/L5.glb | Blender / glTF (Creative team, SB-78) | Internal team asset (approved) |
| A06 | Top-down physics layouts ×5 (L1–L5) | SVG (Python); L2–L5 redrawn with Python / matplotlib for v1.7 | Procedural; dimensions from Chapters 6–7 |
| A11 | Screen flow diagram | Python / matplotlib (regenerated for v1.7) | Procedural |
| A14 | Final audio mix: 7 BGM, 13 UI, 20 gameplay/hazard one-shots and 6 ambience loops | Sound; Qvantor / Chisper; motionbykrit; Snowchip SFX; Freesound creators | Original AI-generated BGM; CC0 and free-for-commercial-game SFX. See docs/asset-ledger.csv. |
| F1–F4 | Core loop, game flow, difficulty curve and architecture figures | Python / matplotlib (regenerated for v1.7) | Procedural |
| FONT | Fonts: Sleeping (Creative Drive) and Baloo 2 / Fredoka | Creative UX/UI pack & Google Fonts | Sleeping (Creative pack) · Baloo 2 / Fredoka (SIL OFL 1.1) |

The 3D characters, STAR CATCHER lobby, arenas and UI kits are from the Creative team (SB-74–SB-78). Music was generated with Sound for this project. The SFX source and terms are recorded per file in docs/asset-ledger.csv and summarised in CREDITS.md.

All superseded concept renders from v1.0–v1.3 were retired once Creative's Blender/glTF models and UX/UI kits (SB-74–SB-78) were integrated into Unity; the v1.6 update regenerated Figures 1, 2, 9 and 10 programmatically to reflect the streamlined pure-physics ruleset (six animal fighters, STAR CATCHER lobby, instant Dash and Arena Overdrive) and removed the duplicated Screen Flow figure from Section 12.6. Version 1.7 redrew Figures 4–10, corrected Figures 1 and 2, replaced every screenshot in Chapter 12 with the current build and added Figures 16–18.

Text of this GDD was drafted with the help of an AI assistant (Claude) and reviewed by the team; every member can explain the design decisions in their own chapters.

## C.2 Asset groups

The group codes below organise content; each file gets its own ID to track versions and provenance. The list defines what must be managed and does not claim that every asset is finished.

| Code | Group | Content | Used in |
|---|---|---|---|
| CH | Characters | Six 3D animal .glb models (Bear, Pig, Cat, Penguin, Chick, Frog) in three sizes and six 2D avatars (avatar_0–5.png) | Lobby, matches and results |
| AN | Animation | Upright movement facing, jelly squash, jump, land, dash, impact, fall, respawn, celebrate | Fighters and cutscenes |
| ENV | Environment | Five Creative 3D arenas (L1 pool island, L2 music box, L3 fishing board, L4 snow village, L5 brick castle) and STAR CATCHER lobby (Lobby.glb) | L1–L5, lobby, opening and ending |
| HZ | Hazards | Ring bands, turntable, obstacle ring and boxes, pusher blocks, air and fire cannons, ice tiles | Matching arenas |
| UI | Interface | Menus, Find Server (console_rooms + lobby_row), Lobby Console (console_lobby), class cards (card_heavy/normal/light), HUD and WINNER | Interface screens |
| ICO | Icons | Three class badges, lives, respawn, dash cooldown, fighters left and hazard warnings | HUD, tutorial and level cards |
| FX | Effects | Dash, impact, ring drops, cannons, burning hop sparks, Overdrive tint, Golden Centre Ring, warnings, breaking floor, falls and respawn | Action and hazard feedback |
| SFX | Sound effects | 13 UI cues and 20 gameplay/hazard one-shots, covering movement, impacts, cannons, warnings, floor breaks, falls and results | Gameplay and interface |
| AMB | Ambience | Six loops: lobby room, water, snow, fire patch, turntable and ice slide | Lobby and L1–L5 |
| MUS | Music | Seven original BGM tracks: menu/lobby, L1–L5 and WINNER | Matching states |
| NAR | Story content | Opening and ending images or animation and play-area cards | Appendix B |
| DOC | GDD illustrations | Maps, diagrams, mockups and reference images | Design chapters |

## C.3 Record fields

| Field | Content |
|---|---|
| Asset ID | Unique code, for example CH-001 or SFX-001 |
| Name and type | Model, texture, animation, sound, illustration or other |
| File and location | File name, format and path in the project |
| Version | Current version and update date |
| Origin | Creator or original source; external components if any |
| Generation method | Tool, model, prompt and seed; AI declaration |
| Team edits | Geometry, colour, material, layout or volume changes |
| Usage information | Licence, source link and attribution |
| Used in | Scene, prefab, screen or GDD chapter |
| Status | Planned, in progress, placeholder, approved or retired |

## C.4 Status conventions

| Status | Meaning |
|---|---|
| Planned | Need identified, no file yet |
| In progress | Being created or edited |
| Placeholder | Used for testing, to be replaced |
| Approved | Accepted by the team for the recorded use |
| Retired | Replaced or removed from the current version |

When an asset is replaced, its version, path and usage are updated and the old record is kept for comparison. Changes that affect the design or production scope are also logged in Appendix D.
