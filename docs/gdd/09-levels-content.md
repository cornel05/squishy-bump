# 9 Levels and content

> IN THIS CHAPTER  Scaled layouts, spawns, pacing, tutorial and validation of the five arenas.

## 9.1 Overview and spatial organisation

Each level is a separate arena used for one ring-out match. Players choose positions and paths to approach opponents, avoid danger and stay on the floor.

Single Player and Multiplayer use the same layouts. Single Player has one human and five bots; Multiplayer has two to six humans. Both use the Survival or Rank session rule defined in Section 3.5, and levels are always played in order from L1; this chapter focuses on the space and challenge of each arena. The five arenas introduce and then combine the mechanics one by one.

| Level | Design role | Key challenge |
|---|---|---|
| L1 Training Ring | Learn controls, collisions and watching the floor | Four-ring sand island in a garden pool whose rings flood one after another, H01 (Section 7.1) |
| L2 Moving Ground | Adjust position while the floor moves | Spinning circus music-box turntable H02, counter-rotating obstacle ring H07 and pusher blocks H03 (Section 7.2) · fighter scale 0.75× |
| L3 Cannon Court | Watch opponents and environmental danger at once | Toy fishing-game board with four toy fish that blow wind H04 and shoot fire H05 (Section 7.3) |
| L4 Frost Ring | Control slides and leave floor that is about to vanish | Rink of 61 cracking hex ice tiles H06 and a snow village inside a glass snow globe (Section 7.4) |
| L5 Chaos Core | Combine every skill introduced so far | LEGO brick castle courtyard combining cracking brick tiles H06 with four air and fire cannons (Section 7.5) |

### Layout principles

The floor must leave enough room to observe, change direction and choose an escape. The six spawn points must be separate, on valid floor and never inside an active hazard when the match starts. Each spawn's distance to the centre, the edge and the hazards is compared to detect positional advantage. Symmetric layouts are the starting point; fairness is then measured through the tests in Section 9.6.

The centre is where fighters compete for position, while areas near the edge raise the risk of being pushed off. Danger changes with opponent positions, hazard activity and the floor drops (Section 7.1). Store decoration and cannon bases are placed so that they never block movement, create pinch points or hide a warning. From every spawn, the camera must let the player read the floor, the edge and nearby hazards, even when many fighters stand close together.

### Map conventions

The maps are top-down plans with x horizontal, z vertical and the main floor at y = 0. Points 1–6 mark the six spawns. Spawning must account for the collider radius of the fighter's weight class (Section 6.1) so that fighters never overlap the floor or each other. Every map uses a 1 m grid, a 5 m scale bar and a shared legend: play-mat or wooden floor, the L1 ring bands, turntable, the L2 obstacle ring and its boxes, the H03 pusher lanes with their docks, light-blue ice tiles, a red tile with cracks as an example warning, amber cannon cones and fireball landing spots. Anything outside the floor is a fall zone.

Direction markers must be distinguishable from imminent-danger signals, which combine red flashing with a shape and a sound. Danger areas on the maps only illustrate placement; tile selection, cannon targets and random schedules follow Section 10.5.

## 9.2 Detailed arena design

All arenas share the movement, collision and ring-out rules. A fighter that falls off is out of the match under Survival, or loses one of its three lives and respawns under Rank (Section 3.6). The H01 drops end L1; on L2–L5 they leave a small centre and the 150 s time limit ends the match (Sections 3.6 and 7.1). No arena grants bonus points for standing in an area or taking a particular route.

### 9.2.1 L1 Training Ring

Design goal. A wide, simple space where newcomers learn controls, collisions and the distance to the edge, then learn to watch the floor itself. Until the first ring drops at 45 s, pressure comes mainly from other fighters, so players feel how direction and position matter.

Layout and spawns. A sand island of radius 12 m lies in a rectangular 43.6 × 54 m garden pool, with no wall to stop fighters falling. Its four concentric 3 m rings (Vong1–Vong4.glb) end at radii 12, 9, 6 and 3 m; each ring is one H01 flood. The six spawns sit on a circle of radius 6 m, 60° apart, on the inner edge of the second band, so the first flood never removes a spawn. H01 drives the foam line, the wave front, the water level and the colliders of each ring (Section 7.1). The pool is set directly into a lawn, with ten decorative floats that drift on the water and never touch the fighters. The grass reaches the foot of the grey pool rim; loungers, parasols and planters stand along a wooden fence, and low grass tufts grow near the planters. A sky with clouds and a sun meets the far lawn at the horizon. Everything outside the island is visual only.

*FIGURE 4  Training Ring layout*

Movement and choices. The open centre lets players approach from any direction. Near the edge they must weigh the chance to push an opponent off against the room they need to brake after their own dash, and from 42 s they must also leave the band that is about to drop. The ring drops pull everyone toward the centre, so the match tightens without any extra rule.

Pacing and feedback. The Single Player tutorial happens before the real match (Section 9.3). After GO, all six fighters play under the same conditions. A contrasting edge, the flashing line of the next band, impact effects and the fall transition must show players why they fell.

Specific tests. Observe whether players tell jump from dash, read the edge and the ring warnings, and choose a curved route. Record position and input before the first fall and whether fighters were on a dropping band. Under Rank, check that every respawn point lies on the remaining floor. The training toy and the tutorial's Penguin appear only in the lessons and never count toward the six fighters of the match.

### 9.2.2 L2 Moving Ground

Design goal. Introduce how a moving floor affects holding position. Players fight on two rings that turn against each other: the turntable in the middle and an outer ring whose obstacle boxes push careless fighters off. They can step between the rings, must watch two pusher blocks that race straight across both rings, and must keep their balance when the rings reverse.

Layout and spawns. A round floor of radius 6.5 m set as a circus music box with a copper ring on a walnut table (L2.glb); wind-up tumbler cat and mouse toys stand in as the moving obstacles. The central turntable (radius 4 m) and counter-rotating outer ring (4 to 6.5 m) carry three obstacle boxes at radius 5.25 m; two east–west pusher lanes cross at z = +1.2 and −1.2 m with off-floor docks. The six spawns lie on the outer ring at radius 5.25 m, at least 2 m from every box and more than 0.3 m from both lanes at the start. Fighters are scaled to 0.75× on L2, model and collider together, and get a 1.5 s spawn shield after GO and after each respawn (D110).

*FIGURE 5  Moving Ground layout*

Movement and paths. The turntable H02, the obstacle ring H07 and the pusher blocks H03 use the parameters of Section 7.2: the turntable spins at 20°/s and reverses every 15 s with a 2 s ramp, and the outer ring always turns the other way at 15°/s. The two pusher blocks run at 3 m/s along lanes 2.4 m apart, waiting at their docks for at least 2 s and until no H07 box is about to cross their lane, so a block and a box never meet. The outer band drops at 60 s and takes the boxes with it; the blocks stay docked from then on, and the fight moves onto the turntable, which keeps turning while its rim drops at 90 and 120 s.

Choices and feedback. The turntable opens new approach angles but makes holding position and braking harder, and each reversal throws fighters near its rim outward; a Heavy fighter rides a reversal best, a Light fighter is thrown furthest. On the outer ring a box passes any point every 8 s; players jump them, or cross onto the turntable, where the opposite rotation makes the step itself a small risk. The two pusher blocks cross every few seconds in opposite directions; players jump them or step out of the lane, and the centre of the turntable, where both lanes pass, is never a safe place to wait. The disc visibly slows and stops before it turns back; an amber dock light and a bell come 1 s before a block departs. In the current build the floor arrows and lane paint are switched off.

Specific tests. Run full movement cycles (including Overdrive at 105 s) with all three weight classes and all bot tiers. Measure the outward slide at each reversal and every box and block contact (impulse, re-hit lockout), and check that a block never departs into an H07 box. A valid standing position must never be eliminated by mistake. Stuck bots are checked against AI-6 in Appendix A.7.

### 9.2.3 L3 Cannon Court

Design goal. Make players watch both opponents and environmental danger. The floor stays flat to focus on two challenges: a directional gust and a radial blast.

Layout and spawns. A round floor of radius 12 m built on a toy fishing-game board over blue interlocking foam tiles (Map3.glb), with water below and plush sea toys around it (purple octopus, orange fish, yellow starfish, sandcastles and toy fishing rods). The six spawns sit on a circle of radius 7.3 m. Four toy fish hold the cannon mouths just outside the rim at 0°, 90°, 180° and 270°, aimed at the centre; the fish at 0° and 180° also shoot fire. Decorative props have colliders disabled so they never block movement.

*FIGURE 6  Cannon Court layout*

Hazard operation. Four fish take turns, one shot every 4 s, fire and wind alternating (Section 7.3). Before a gust the fish glows and a narrow 9° half-angle cone crosses the whole board; before a blast the landing spot is marked, and the landing marker and the later burning patch must look different.

Choices and feedback. Players can leave the cone to avoid a gust; a Heavy fighter is pushed less and can sometimes hold its ground. Before a blast they must find a way out of the radius; Light fighters move away fastest but still fly far if hit. Every gust passes through the centre and is strongest near the mouth it comes from, so neither the centre nor the rim is a permanently safe area. The outer bands drop at 60, 90 and 120 s, and the fish stop at 90 s. Every shot, including the first of the match, is clearly telegraphed.

Specific tests. Check the warnings from all six spawns and when fighters hide part of the floor. Check the 10–16 m targeting range of H05 and its fallback to a point on the sweep line when no fighter is in range (Section 7.3).

### 9.2.4 L4 Frost Ring

Design goal. Combine slippery ice with the risk of losing floor. Players must leave braking room, read tiles that are about to break and keep an escape route while chasing.

Layout and spawns. A recessed ice rink and a Christmas snow village (map 4.glb) sit inside a glass snow globe on a wooden base. The floor consists of 61 hexagonal ice tiles (cuc bang 2.glb), 2 m flat-to-flat, arranged as a centre tile plus four rings (1 + 6 + 12 + 18 + 24) with an outer radius of about 9 m (Section 7.4). The six spawns sit on a circle of radius 6 m, 60° apart. Light snow falls inside the globe; the glass is slightly hazy, with snow settled around its lower edge. Decorative water lies under the ice and stays within the globe. Around the globe, a winter display has a wooden table, gift boxes, blue-grey walls, windows and string lights. A Christmas tree stands outside the globe (made 16% wider in D79), its top about 10% of the room height below the ceiling; pine garlands with baubles run along the walls and a wreath hangs on the window. This scenery is visual only.

*FIGURE 7  Frost Ring layout*

Hazard operation. Ice friction is 0.3 against 0.6 on the standard floor (Sections 6.1–6.2). The H06 rules of Section 7.4 apply: a group of tiles is chosen every 3 s (2 tiles in 0–30 s, 3 in 30–60 s, 4 after 60 s; accelerating to every 2.2 s during Overdrive from 105 s); a chosen tile shows white cracks, flashes red and shakes for 1.5 s before falling, and returns after 10 s with a 1 s fade-in. At least 37 of the 61 tiles (28 in Overdrive) stay solid, scaled down after the outer bands drop at 60, 90 and 120 s, and the largest solid region stays connected on the 6-neighbour tile graph.

Choices and feedback. Players can brake early, change direction or go around a cracked tile. Ice must look clearly different from standard floor, but its shine must never hide the cracks and the red warning. A respawning tile must look different from one that can already be stood on.

Specific tests. Measure slide distances by weight class and direction. Check that players read tile states and escape routes, and check bot behaviour on ice against Appendix A.4–A.5.

### 9.2.5 L5 Chaos Core

Design goal. Combine the challenges of L3 and L4: cannons around the rim over a wide floor of vanishing brick tiles. Players must choose position and escape routes while several dangers act at once.

Layout and spawns. Following Section 7.5, the arena is the courtyard of a colourful LEGO-style brick castle (L5.glb) with yellow, orange and blue battlements, a red drawbridge, a toy knight and corner towers. Its checkerboard floor of square bricks is about 21 m in radius with an uneven rim (about 14 to 20 m), and friction is the normal 0.6. The six spawns sit on a circle of radius 7.2 m, each inside a tile. Four toy cannons stand 1.2 m outside the rim: air in the west and north, fire in the east and south. The cannons are Peashooter models, 3 m tall (D106).

*FIGURE 8  Chaos Core layout*

Movement and choices. The floor grips normally, but a gust or a blast can arrive while the player is already leaving a cracking tile. Every gust crosses the centre, so standing there is the most exposed spot; the wide edge is calmer until the outer bands drop. Light fighters escape a marker fastest, Heavy fighters slide least in a gust.

Operation and feedback. Each fire cannon shoots every 4 s and a gust comes every 4 s, until all cannons stop at 90 s; tile waves come every 3.5 s (2.5 s in Overdrive), choosing 2 tiles and 3 after 45 s (Section 7.5). When several warnings overlap, the cone, the blast ring, the Golden Centre Ring and the cracks must each stay recognisable, and a new warning must never hide one that is still active. The minimum share of solid tiles and the connectivity rule are the same as on L4.

Specific tests. Check that players read cracks and cannon cones at once and find an escape when danger zones overlap. Bot paths are checked against Appendix A.4 and in real motion.

## 9.3 Tutorial and first match

The tutorial takes place on the Training Ring in the first Single Player run, after the opening cutscene and before fighter selection (Section 3.7). It uses its own practice fighters, separate from the match roster. Each prompt advances once the action is performed; experienced players can skip. Tutorial time is separate from match time and triggers neither ring drops nor scoring.

| Step | Tutorial situation | Expected feedback | Completion |
|---|---|---|---|
| Move | Move upright to a marker on the floor | The fighter faces and moves in the input direction; the marker lights up when reached | Marker reached |
| Jump | Jump in an open area | The fighter bounces up with landing feedback | One jump and landing |
| Push | Bump a training toy near the edge with Cat | The toy is pushed off and falls | Toy pushed out |
| Light dash | Hold Shift to charge, then release into a stationary Penguin with Chick. | Dash status shown during the lesson. Charge smoke behind Chick lets opponents see the dash coming. A miss resets the attempt. | Hit Penguin and finish the dash |
| Normal dash | Press Shift with Cat to dash immediately into a stationary Penguin. The prompt explains Normal’s ×1.4 follow-up and Heavy’s stacking pushes. | Dash status shown; a miss resets the attempt | Hit Penguin and finish the dash |

The practice markers, toy and Penguin are tutorial props. A fall restarts the current lesson, without rank or score. The tutorial panel names the current class and shows dash status only in dash lessons. D108 applies the L1 collision, movement-speed and dash-hit multipliers while keeping the class’s fixed dash distance. Finishing or skipping saves that choice and opens fighter selection. Use -level 1 -tutorial to repeat the tutorial without changing the existing save flag. Section 6.6 lists the D1 setup for the first match.

In the first match, players are meant to try approaching opponents, watch the collision feedback and discover how much the distance to the edge matters. They choose their own paths; no fixed sequence of actions is required. In Multiplayer, the 3D lobby has a controls board players can walk up to and shows the selected rule; the match starts when two to six players have each picked a fighter and are ready. Before L2–L5, an arena card briefly states the main challenge. Tutorials never pause a single player during a Multiplayer match, and text, icons and warnings stay readable with sound off and never cover the floor.

## 9.4 Progression and challenge pacing

The five arenas teach the challenges step by step: L1 focuses on controls, collisions and watching the floor as rings drop (the floor also shrinks on every later level), L2 adds turning, reversing floors and pushing obstacles, L3 asks players to read cannon direction and timing, L4 tests slide control and reading breaking tiles, and L5 combines cannons with breaking tiles. Levels are always played in this order; a shorter Multiplayer session simply stops at Lk, so every session starts with the tutorial-friendly L1.

| Level | Environmental pressure | Bot tiers (Single) | Target median match |
|---|---|---|---|
| L1 | Wide sand island; the outer ring floods at 45, 75, 105 and 135 s | D1 | 60 s |
| L2 | Rings reverse every 15 s; boxes and pusher blocks until 60 s; bands drop at 60, 90, 120 s | D1–D2 | 70 s |
| L3 | One shot every 4 s, fire and wind in turn, until 90 s; bands drop at 60, 90, 120 s | D1–D3 | 75 s |
| L4 | Tile waves every 3 s; 2, then 3, then 4 tiles; bands drop at 60, 90, 120 s | D2–D4 | 75 s |
| L5 | Cannons every 4 s until 90 s; tile waves every 3.5 s, more tiles after 45 s; bands drop at 60, 90, 120 s | D3–D5 | 85 s |

Bot tiers and target durations come from Section 6.6 and hazard parameters from Sections 7.2–7.5; they are starting values to verify, not measured results. Bot tiers apply only to Single Player; Multiplayer always has two to six humans and no bots.

Pacing within a match. The countdown lets players read their spawn, opponents and the layout; actions start only after GO. Early in the match there is room to approach, trade dashes and contest positions, but hazards run on their own schedule, so this phase is not guaranteed safe. L4 adds tiles at 30 and 60 s and L5 at 45 s. On L1 the climax comes from the ring drops at 45, 75, 105 and 135 s. On L2–L5 the outer bands drop at 60, 90 and 120 s, the L3 and L5 cannons stop at 90 s, Arena Overdrive speeds up the turntable and the tile waves at 105 s, the clock turns red in the last 10 s while the Golden Centre Ring lights up, and survivors at 150 s are ranked by proximity to the centre (Section 3.6), forcing a decisive final brawl rather than stalling. Under Rank, respawns stay open until the time limit (on L1 until the third ring drop at 105 s). All times are measured from GO and exclude intros, tutorials and Single Player pauses.

After a match. The game shows the result and a short pause before continuing. Single Player summarises the match against the five bots; Multiplayer applies the selected Survival or Rank rule. Advancing, retrying and ending a session follow Sections 3.5–3.6; level design adds no bonus or extra advance condition.

## 9.5 Content inventory

This list defines the content to design and how often it appears in each arena. Shared parts are reused across levels, so the number of appearances is not the number of models to build.

| ID | Content | Expected volume | Used in |
|---|---|---|---|
| LV01–LV05 | Arena layouts and configurations | 5 layouts, each with spawns and hazard settings | L1–L5 |
| CH01 | Six squishy animal fighters | Six 3D .glb models (Bear, Pig, Cat, Penguin, Chick, Frog) + six 3D-rendered 2D avatars (avatar_0–5.png), upright squash rig, 0.75× on L2 (Sections 6.1, 8.1, 12.2) | All arenas and the lobby |
| TR01 | Tutorial training toy and markers | One training toy and a marker set, tutorial only | Tutorial on L1 |
| ENV01 | Static floors, L1 four island rings, pool floats and Creative backdrops | L1 Map1Demo.glb + Vong1–4.glb + PhaoTron1–3.glb + PhaoUnicorn1–3.glb; L2 L2.glb; L3 Map3.glb | L1–L3 |
| ENV02 | Turntable H02 | One turntable | L2 |
| ENV07 | Obstacle ring H07 | One counter-rotating ring with three toy-block obstacle boxes | L2 |
| ENV03 | Pusher blocks and docks H03 | Two blocks, two lanes and two docks with amber lights | L2 |
| LOB01 | STAR CATCHER 3D lobby | Walkable STAR CATCHER claw machine (Lobby.glb) with six fighter floor pads, three floating class cards (card_heavy/normal/light.png), Match Setup console and Find Server browser | Lobby |
| ENV04 | Air cannon H04 | One nozzle type; on all four fish in L3, on the west and north mounts in L5 | L3, L5 |
| ENV05 | Fire cannon H05 | One nozzle type; on two fish in L3, on the east and south mounts in L5 | L3, L5 |
| ENV06 | L4 snow-village pond, L5 brick castle and hexagonal ice tile H06 | Environment map 4.glb (L4), L5.glb (L5) and ice-tile mesh cuc bang 2.glb (61 tiles in L4); a 12-ring brick tile grid cut to the uneven rim in L5 | L4, L5 |
| HUD01 | Arena introduction cards | Five cards in one shared layout | Before each level |
| FX01 | Effects and warning marks | Gust cone, blast spot, burning hop sparks, cracks, drop and flood lines, mark ring, charge smoke, respawn sparkle, Overdrive tint, Golden Centre Ring & last-10-seconds clock | H01–H07 |
| AUD01 | Ambient and hazard sound | Warning, cannon, breaking floor and motion sound groups | L1–L5 |

L4 and L5 share the hexagonal tile grid: hexagonal ice tiles on L4, square bricks carried by hidden cells on L5. Ice and standard floor must look clearly different and use the friction values of Sections 6.1–6.2. The detailed art and audio lists are in Chapter 12; every asset is declared with its source and generator in Appendix C.

## 9.6 Level validation

Levels are validated in three steps: a simple blockout to check space and motion, tests with all six fighters, and a recheck after art, effects and sound are added. Single Player is tested with one human and five bots; Multiplayer with six humans, under both session rules. The criteria below are targets to verify, not results already achieved. Each session records the build version, layout, parameter set, level, seed, spawns, who controlled each fighter and the machine and network conditions.

| ID | Test situation | Criterion or data to record | Reference |
|---|---|---|---|
| LD01 | Start a match from the six spawns | No overlap, no fall or hazard before a warning; floor and nearby edge clearly visible | 9.1; T06/T09 in 14.3 |
| LD02 | A newcomer does the tutorial without extra explanation | Five steps completed; median at most 90 s | 3.7, 9.3, 14.2 |
| LD03 | Ride the reversals and meet every obstacle box and pusher block during full L2 cycles | No pinching, clipping or wrong elimination; no bot stuck over 3 s | 7.2; AI-6 in A.7 |
| LD04 | Watch the cannons from the six L3 spawns | Warnings on time and readable; record any hidden signal | 7.3; T09 in 14.3 |
| LD05 | Check every tile wave in L4 | At least 37 solid tiles normally (28 in Overdrive), scaled to the tiles left after each floor drop, and connectivity kept; effect of the whole group checked | 7.4; T10 in 14.3 |
| LD06 | Measure slides and bots leaving cracked tiles | Compare at the same weight class and speed; D3–D5 leave in at least 90% of valid cases | 6.2; AI-2 in A.7 |
| LD07 | Handle several warnings at once in L5 | A feasible route exists; warnings do not hide each other; record unclear falls | 7.5, 9.2.5 |
| LD08 | A ring drop while a fighter jumps, and the 150 s time limit while a tile respawns or a floor moves | The colliders of a flooded ring never turn back on; the limit ranks survivors identically by distance to centre (0, 0) on every PC | 7.1; T07/T08/T10/T20 in 14.3 |
| LD09 | Repeat matches rotating players through spawns | Win rate, survival time and first eliminations per spawn | 14.2 |
| LD10 | Play with sound off and in greyscale | Danger read through shape, icon and flashing; at least 4 of 5 players right first time | 11.4 |
| LD11 | Play one match on six PCs | Floor state, warnings and results consistent; a respawning tile never shown as solid | T06/T15 in 14.3 |
| LD12 | End matches in Single and Multiplayer under both rules | Points, lives, ranks, knockouts and transitions follow Sections 3.5–3.6 | 3.5–3.6; T05, T18 |
| LD13 | Rank respawns on every level, including right before an L1 drop | Valid remaining floor at least 1.5 m inside the safe boundary. Avoid bands dropping within 3 s. Outside active hazards on L1. On L2–L5, if every valid candidate is threatened, use the least threatened one with respawn invulnerability (Section 3.6). | 3.6, 7.1; T05, T20 |

LD05 tests the tile mechanic on its own, without fighters pushing the tile choice. Spawn fairness requires rotating players and recording the bot setup, seed and familiarity with the controls. The 30-match mark of Section 14.2 detects clear disadvantages but is not enough for a statistical balance claim. If a spawn is often eliminated first, review its distance to the edge, the hazard directions and escape routes before changing shared combat values.

Decisions settled in v0.5–v1.3 are logged in Appendix D (D01–D32). Decisions settled in v1.4 (D33–D41): A02 deadline confirmed 25/11/2026; client-side prediction (D35), Unity Relay (D36) and key-rebinding UI (D37) moved to P1/full scope; LAN Survival keeps ≥ 2 players before the final level and replays ties across the cut (D38); six animals, STAR CATCHER lobby, Console UI and Creative L1–L5 maps integrated (D39–D41). Decisions settled in v1.5–v1.6 (D42–D44): Wobble replaced by pure Newtonian physics (instant Dash 90 N·s / 1.30× bonus / 2.5 s cd, no charge meter), velocity-scaled stun, Arena Overdrive (105–150 s) and Golden Centre Ring tie-breaker; full technical and documentation consistency audit completed. Version 1.7 follows the build of 23/12/2026 and D45–D142 of [docs/design-changelog.md](../design-changelog.md): class-based Dash (Light charges, Normal instant, Heavy none), e = 1.0, floor drops on every level, fish cannons on L3 and a brick floor with four cannons on L5.

Final v1.8 reconciles the document with origin/main at 32acb7f and the applicable material from PR #185 (d12b2b7).

Hand-over. Each arena needs a scaled map with legend, spawn points, hazard configuration, content list, test record and open issues. Minh Nhật maintains the layouts and their presentation; Đình Duy checks them against physics, AI and networking. A level is accepted only when the build provides the test evidence.

PART IV · BUILD
