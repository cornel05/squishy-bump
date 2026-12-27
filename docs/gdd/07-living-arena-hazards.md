# 7 Living Arena hazards

> IN THIS CHAPTER  Seven autonomous hazards: parameters, telegraphs, physics and counter-play.

Every hazard is simulated by the host, scheduled from the match seed and announced to clients by a reliable event carrying the host tick at which it acts. Each hazard has a telegraph of at least 1.0 s. Hazards affect bots and humans identically.

| ID | Hazard | Levels | Summary |
|---|---|---|---|
| H01 | Floor drop | L1–L5 | L1: a 3 m ring floods at 45, 75, 105 and 135 s; L2–L5: an outer band of R/4 drops at 60, 90 and 120 s |
| H02 | Turntable | L2 | Central disc rotates and reverses |
| H03 | Pusher blocks | L2 | Two blocks run back and forth across the arena and push fighters off |
| H04 | Air cannon | L3, L5 | Cone gust across the whole arena |
| H05 | Fire cannon | L3, L5 | Lobbed fireball, blast, burning patch |
| H06 | Cracking tiles | L4, L5 | Tiles crack, fall and return; slippery ice on L4, normal brick on L5 |
| H07 | Obstacle ring | L2 | Outer ring turns against the turntable; its boxes push fighters off |

<a id="71-h01-nước-tràn-training-ring"></a>

## 7.1 H01 Ring drop (Training Ring)

The Training Ring floor is a circular sand island of radius 12 m in a garden pool, split into four concentric rings of 3 m width (Vong1–Vong4). At 45, 75, 105 and 135 s water floods the outermost remaining ring, so the playable radius goes 12 → 9 → 6 → 3 → 0 m. Each flood is announced 3 s ahead: the line on the band's inner edge flashes amber, then red at 2 Hz in the last 1.0 s, with a rising creak; a thin foam line also appears at the outer edge about 0.25 s before the flood. At the mark the host turns off the colliders of the ring and of the objects on it, so a fighter still standing there falls. A wave front then sweeps inward in about 1.2 s and water covers the sand behind it, while the sand itself stays in place. Obstacles sink out of sight as the wave reaches them; each palm tips around its base in its own direction, trunk and crown together, and sinks in about 2.4 s (D112). Once a ring is fully flooded, the rest of its art is hidden. The water level rises with the H01 floods (SB-83), and the last flood lifts it above the island floor after the wave has swept the centre disc. Because the third flood (105 s) leaves only a 3 m disc, respawns under Rank stop from that moment. The fourth flood removes the last disc, so the match ends by about 136 s. On L2–L5 the same hazard drops the outermost band, a quarter of the arena radius wide, at 60, 90 and 120 s with the same 3 s warning (D122, D130, D133). The inner quarter never drops: radius 1.6 m on L2, 3.0 m on L3, 2.25 m on L4 (seven tiles) and 5.3 m on L5. Respawns under Rank stay open there until the 150 s limit, at the least threatened point left (Section 3.6).

## 7.2 H02 Turntable, H07 obstacle ring and H03 pusher blocks (Moving Ground)

| Parameter | H02 Turntable (centre ring) | H07 Obstacle ring | H03 Pusher blocks |
|---|---|---|---|
| Geometry | Disc radius 4 m at the arena centre | Ring from radius 4 to 6.5 m around the turntable; three boxes 1.2 (along the ring) × 1.0 × 0.8 m at radius 5.25 m, the middle of the ring, 120° apart | Two blocks 1.5 (along the lane) × 1.0 × 0.8 m on two straight east–west lanes at z = +1.2 and −1.2 m, from a dock at x = −9.5 m to a dock at x = +9.5 m, crossing both rings; docks are off the floor |
| Motion | ω = 20°/s (0.35 rad/s); edge 1.4 m/s (Overdrive: 26°/s) | ω_o = 15°/s opposite to H02; boxes 1.4 m/s | 3.0 m/s with 0.3 s ease; block A starts west, block B east |
| Change | Reverses every 15 s (Overdrive: 11 s) with a 2 s linear ramp | Reverses together with H02, so the two rings always turn in opposite directions; the boxes fall with the outer band at 60 s | Waits at least 2 s at a dock, then departs only if the host predicts that no H07 box will cross its lane during the pass; first departure at 5 s; no pass starts unless it can finish before 60 s, and the blocks then stay docked |
| Telegraph | The disc visibly slows, stops and turns the other way over a 2 s ramp. The current build shows no arrow and plays no sound for it | Boxes always visible as wooden tumbler toys; whoosh within 2 m, that is about 1.4 s ahead | An amber dock light comes on above the box rim 1.0 s before departure, with a bell. The lanes are not painted in the current build |
| Physics | Kinematic body; v_surface = ω × r_c | Kinematic ring, v_surface = ω_o × r_c; box impulse J_b = 48 N·s (Section 6.5); jump to clear | Kinematic box; impulse J_b = 48 N·s along the lane (Section 6.5); jump to clear |

## 7.3 H04 Air cannon and H05 fire cannon (Cannon Court)

Cannon Court is a round floor of radius 12 m with four toy fish just outside the rim at 0°, 90°, 180° and 270°, all aimed at the centre. The fish at 0° and 180° shoot fire; every fish can blow wind. One shot goes off every 4 s from 4 s after GO, alternating fire (4, 12, 20 s, …) and a gust (8, 16, 24 s, …). The gust comes from a seeded random fish, never the same one twice in a row. All cannons fall silent at 90 s, when the second band drops. Chaos Core has two air mounts (west, north) and two fire mounts (east, south) on 3 m toy cannons 1.2 m outside the rim; each fire cannon shoots every 4 s, gusts come every 4 s from 5.25 s out of any of the four mouths, and the cannons also stop at 90 s. Players never control cannons.

| Parameter | H04 Air cannon | H05 Fire cannon |
|---|---|---|
| Aim | Along the diameter through the centre, from the chosen mouth | Sweeps ±60° at 30°/s, turns to the fighter closest to its sweep line at 10 to 16 m (seeded tie-break) and locks that position; with no fighter in range it targets a point on its sweep line, still telegraphed |
| Telegraph | 1.0 s barrel glow and a translucent cone on the floor | 1.0 s glow, then a landing marker during the 1.0–1.3 s flight |
| Effect | Cone 9° half-angle across the whole arena, 0.6 s gust, F₀ = 555 N at the rim, fading to 0 at the far edge | Blast R_b = 2.5 m, 135 N·s anywhere inside (30% upward); burning patch 2.5 m radius for 3 s triggers a hot-foot hop every 0.5 s |
| Counter-play | Step sideways out of the narrow cone; a Heavy fighter slides least | Leave the marker; Light fighters escape fastest |

## 7.4 H06 Cracking ice tiles (Frost Ring)

Frost Ring is a frozen lake: a circular floor of 61 hexagonal ice tiles, 2 m flat-to-flat (a centre tile plus four rings: 1 + 6 + 12 + 18 + 24, outer radius about 9 m), with friction μ_ice = 0.3, so every fighter slides about twice as far as on the standard floor (Section 6.2). Ice and cracking form one idea, a frozen floor that breaks, so the level still introduces a single new concept. Every 3.0 s (2.2 s during Overdrive from 105 s) the host selects k tiles (k = 2 for 0–30 s, 3 for 30–60 s, 4 after 60 s). A selected tile shows spreading white cracks, blinks red and shakes for 1.5 s, then shatters and falls. It respawns after 10 s with a 1 s fade-in; its collider turns on only when no fighter overlaps it.

- Weighted choice. Selection weight w = 1 + 1.5 × (number of fighters standing on the tile), so standing still is risky for everyone equally.

- Minimum solid floor. At least 60% of tiles (37) stay solid during normal play, stepping down to 45% (28 tiles) during Arena Overdrive (105–150 s) while preserving full connectivity. When an outer band drops (24, then 18, then 12 tiles), both minimums scale to the tiles that are left, and cracking or fallen tiles inside return at once; the last seven tiles stay.

- Connectivity. A tile is skipped if removing it would split the largest solid region; this is checked by a breadth-first search over the 6-neighbour hexagonal tile graph.

## 7.5 Chaos Core combination

Chaos Core is the finale of the toy store: a brick-castle courtyard about 21 m in radius with an uneven rim (about 14 to 20 m), floored with a black-and-white checkerboard of square bricks (1.64 m). Hazard H06 runs on a hidden hexagonal grid: when a cell cracks, the one or two bricks on it turn red and fall together. The floor is brick, so friction is the normal 0.6, not ice (D125). Four toy cannons stand outside the rim: air in the west and north, fire in the east and south (Section 7.3). Tile waves come every 3.5 s (k = 2, rising to 3 after 45 s) and shots every few seconds, so players must read cracks and cones at the same time. There is no turntable on this level. The outer bands, 5.3 m wide, drop at 60, 90 and 120 s; the cannons stop at 90 s, and during Arena Overdrive (105–150 s on L2–L5; Section 3.6) tile waves speed up to 2.5 s on the 5.3 m floor that is left, culminating in the Golden Centre Ring during the final 10 seconds.
