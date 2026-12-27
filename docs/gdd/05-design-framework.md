# 5 Design framework

> IN THIS CHAPTER  The rules we design by, the shared vocabulary and the numbered game flow.

## 5.1 Design pillars

Readable in one second. Every threat has a telegraph (glow, floor cone, blinking tile, flashing ring or edge) of at least 1.0 s. The three weight classes differ in size and silhouette, and every fighter has its own colour, so players can read an opponent's class at a glance.

Physics is the only weapon. No health, no attacks, no damage numbers. Mass, velocity and position decide everything, so the maths in Section 6 is the actual rule set.

One new idea per level. Each level adds exactly one mechanic, and Level 5 combines them. Difficulty also rises through bot skill (Section 6.6).

Fair for every seat. The host simulates everything, hazards use seeded schedules, and hazard selection does not favour any player.

Out of scope for the minimum product: power-up pickups, character abilities, in-match class switching, ragdolls, local split-screen, host migration, ranked matchmaking, mobile builds and monetisation.

## 5.2 Glossary

| Term | Definition |
|---|---|
| Level | One arena with its own layout and mechanic (L1 to L5). Changing level changes content. |
| Match | One play of a level, from countdown until one fighter remains. A match has no internal rounds; under Rank a fighter may respawn inside the same match. |
| Run / Session | The ordered list of levels from L1 played in one sitting. Single-player calls it a run; multiplayer calls it a session. |
| Fighter / animal | Any of the six squishy animal characters, human- or bot-controlled. Physically a sphere. |
| Ring-out | Elimination by leaving the arena (Section 3.6). |
| Placement | Rank in a match by elimination order. Used by Survival knockout and by the result podium. |
| Weight class | Heavy, Normal or Light physical profile set by the chosen fighter and fixed for the session (Section 6.4). |
| Lives / respawn | Rank only: three lives per match; a fall costs one life and the fighter respawns after 2 s until the time limit (on L1 until the third ring drop). |
| Arena Overdrive | Late-match escalation active from 105 to 150 s on L2–L5 that speeds up the hazards still active and culminates in the Golden Centre Ring during the final 10 s (Section 7.5). |
| Hit | A received impulse of at least 30 N·s from a fighter or a hazard. |
| Hazard | An arena element that acts on fighters by itself (H01 to H07). |
| Telegraph | The visible and audible warning before a hazard acts. |
| Survival | Session rule with one life per match: only the last fighter advances (Single) or the lowest-placed players are knocked out after each match (Multiplayer). |
| Rank | Session rule with three lives per match, respawns and ring-out points credited to the last toucher; points accumulate over the session. |
| Time limit | 150 s per match on L2–L5, with floor drops at 60, 90 and 120 s, Arena Overdrive from 105 s and a Golden Centre Ring in the last 10 s; survivors at the limit are ranked by proximity to centre (0, 0). L1 ends with its last ring drop at 135 s. |

## 5.3 Game flow and object register

*FIGURE 2  Game flow with numbered stages*

F01–F09 are the session stages. F05 contains the player control loop (Section 3.4). F08 covers Survival retries. O01–O12 are in the object register below. Section 4.2 defines the active fighter properties and records the retired PF05 ID.

| ID | Stage | Transition |
|---|---|---|
| F01 | Main menu | F02 |
| F02 | Choose Single Player or LAN | Single → F03c. LAN → F02b. |
| F02b | Create or join LAN room | F03b after starting or joining the room. |
| F03a | Match Setup in the lobby | Select the rule and, for LAN, session length. Stay in F03b. |
| F03b | STAR CATCHER lobby | Overview on first entry. Pick fighters and ready. Start → F04. |
| F03c | Single Player opening and tutorial | Play or skip the opening. Complete or skip the tutorial when required → F03b. |
| F04 | Arena introduction and countdown | F05. |
| F05 | Match play | Eligible Rank respawn → F05r. Eliminated → F06. Confirmed result → F07. |
| F05r | Rank respawn | Resume F05 when spawned. |
| F06 | Spectate | F07 when the result is confirmed. |
| F07 | Match result | Next level → F04. Survival retry → F08. Completed session → F09. |
| F08 | Replay the same arena | F04 with the eligible roster and same seed. |
| F09 | Session result and Single Player ending | NEXT returns to F03b. For LAN, the host advances and clients follow. |

Object register

| Object | Properties and permitted actions | Feedback and governing section |
|---|---|---|
| O01 Fighter | PF01–PF04 and PF06–PF08. Move upright and jump. Light and Normal can dash. Fighter and weight class stay fixed after selection. | Upright facing, jelly squash, fighter colour; Chapter 4 |
| O02 Bot | A fighter driven by BotBrain with a BotProfile D1–D5. | Same visuals as players plus a tier badge; Appendix A |
| O03 Arena floor | Static collider with a floor material μ; L1 is split into four floodable rings, L2–L5 into outer bands a quarter of the radius wide that drop. | Edge outline, ring bands; Section 9 and H01 |
| O04b Obstacle ring | Kinematic outer ring counter-rotating to O04, carrying three box colliders. | Always visible as a tumbler toy, whoosh; H07 |
| O04 Turntable | Kinematic disc, ω and direction schedule. | Disc slows, stops, then turns back over 2 s; H02 |
| O05 Pusher block | Kinematic box on a straight lane, speed, dock wait and lane-clear check. | Amber dock light and bell; H03 |
| O06 Air cannon | Sweep, telegraph, cone gust. | Glow and floor cone; H04 |
| O07 Fire cannon | Aim, ballistic fireball, blast, burning patch. | Landing marker; H05 |
| O08 Ice tile | Friction μ = 0.3 on L4, 0.6 on L5. States: solid, cracking, fallen, respawning. | Frost sheen, crack lines and shake; H06 |
| O09 Bounds and kill plane | Elimination test, respawn point selection. | Edge outline, fall sound |
| O10 Match director | Phase, clock, alive list, lives. | Countdown, timer, lives, floor-drop warning, Overdrive cue (105 s), Golden Centre Ring & last-10-seconds warning |
| O11 Score service | Placements, Rank points, last-touch credit, ties. | Result screen; Section 3.6 |
| O12 Network session | Host, join, 3D lobby slots, fighter picks, version. | Lobby and errors; Section 10.4 |
