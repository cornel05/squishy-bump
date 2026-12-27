# 6 Systems, physics and balance

> IN THIS CHAPTER  All numbers and formulas that run the game, with worked examples.

## 6.1 Design quantities and initial balance values

These starting values are stored in the BalanceProfile and ClassProfile assets and are tuned through playtests. Every change is recorded in the change log with its reason.

| System | Quantity | Initial value | Purpose |
|---|---|---|---|
| Simulation | Fixed physics step | 60 Hz (Δt = 1/60 s) | Stable, reproducible collisions |
| Simulation | Game gravity g | 20 m/s² | Snappy jumps (about 2g) |
| Weight class | Mass m (Heavy / Normal / Light) | 15 / 10 / 7 kg | Core trade-off of the fighter weight classes |
| Weight class | Radius r | 0.60 / 0.50 / 0.45 m | Readable silhouette |
| Weight class | Max speed v_max | 4.5 / 6.0 / 7.5 m/s | Light escapes, Heavy anchors |
| Weight class | Traction factor c | 0.8 / 1.0 / 1.2 | Acceleration differences |
| Weight class | Fighters per class | 2 / 2 / 2 (Bear, Pig / Cat, Penguin / Chick, Frog) | Every class is on the floor in single-player |
| Presentation | Per-map fighter scale | L2 0.75× · other levels 1.0× | Fits six fighters on the small L2 disc; there the model and the collider shrink together (r 0.45 / 0.375 / 0.34 m), mass is unchanged |
| Movement | Floor friction μ | 0.6 | a_max = c·μ·g = 9.6 / 12 / 14.4 m/s² |
| Movement | Ice friction μ_ice (Frost Ring) | 0.3 | a_max = 4.8 / 6.0 / 7.2 m/s²; slides twice as far |
| Movement | Air control | 30% of a_max | Limited mid-air correction |
| Jump | Apex height / launch speed | 1.2 m / 6.93 m/s | Air time 0.69 s; dodge low hits |
| Dash | Distance / speed / cooldown | Light 2.2–4.5 m at 11.4–14 m/s, 2.0 s · Normal 3.2 m at 10 m/s, 2.5 s · Heavy none | Light holds up to 0.6 s to charge; Normal launches at once |
| Dash | Dash impact | Light ×1.08 up to 150 N·s at full charge · Normal ×1.10, next consecutive Dash ×1.4 within 4 s | Light trades standing still for one big hit; Normal rewards chained hits. Plain pushes: ×1.22 / ×1.05 / ×1.23 (Light / Normal / Heavy); Heavy adds 5% per hit on the same target, up to 30% |
| Collision | Restitution e (fighter-fighter) | 1.0 | Lively, elastic bumps |
| Collision | Hit threshold | 30 N·s | Ignore light touches |
| Stun | Input lock after a ≥ 30 N·s hit | clamp(0.10 + 0.014·Δv, 0.15, 0.38) s | Scales with actual velocity shock Δv = j_i / m_i |
| Match | Time limit (L2–L5) / Overdrive / tie rule | 150 s / Overdrive 105 s / closest to centre (0, 0) | Escalating climax; rewards fighting for the centre |
| Match | Floor drops: L1 rings (3 m) / L2–L5 bands (R/4) | L1 45 / 75 / 105 / 135 s; L2–L5 60 / 90 / 120 s; 3 s warning | End-phase pressure, readable in steps; L2–L5 keep the inner quarter |
| Match | Kill plane | y = −5 m | Unambiguous elimination |
| Rank rule | Lives / respawn delay / invulnerability | 3 / 2.0 s / 1.5 s | Everyone keeps playing until time is up (L1: until the third drop) |
| Rank rule | Last-touch window / points per ring-out | 3.0 s / +1 | Credits the pusher, not the hazard |
| Network | Input / snapshot rate / interpolation buffer | 60 Hz / 30 Hz / 100 ms | Section 10.4 |

## 6.2 Movement and traction

A fighter is a PhysX rigidbody with a sphere collider against the static arena, but its horizontal motion is controlled by the team's PlayerMotor. Each tick it moves the horizontal velocity toward a target velocity, limited by the traction the floor can provide:

> v_target = v_surface + v_max · u        a_max = c · μ · g

> v ← v + clampLength(v_target − v, a_max · Δt)

u is the camera-relative input vector (length at most 1) and v_surface is the velocity of the floor under the fighter (zero on static floors, non-zero on the turntable and the obstacle ring; Section 7). The same rule brakes the fighter when there is no input and slows it after a hit, so a launched fighter slides a distance s = Δv² / (2·a_max). On the standard floor a Normal fighter reaches full speed in 6.0 / 12 = 0.5 s; Heavy needs 0.47 s and Light 0.52 s, so the classes feel equally responsive while their top speeds differ.

The jump sets the vertical velocity to √(2·g·h) = √(2 × 20 × 1.2) = 6.93 m/s, giving an air time of 2 × 6.93 / 20 = 0.69 s. A Dash moves the fighter a fixed distance at a fixed speed in a locked direction; the cooldown starts at launch. A Normal fighter covers 3.2 m at 10 m/s as soon as Shift is pressed. A Light fighter stands still while Shift is held (up to 0.6 s) and covers 2.2 m at 11.4 m/s for a tap, up to 4.5 m at 14 m/s when fully charged. A Dash ends after its distance, on stun, or when blocked for two ticks, and transitions to the class’s exit behaviour. On a normal finish, Light follows movement input at up to 45% of running speed. Normal brakes progressively from its exit velocity over 0.24 s, adding about 1.2 m at base dash speed on standard ground. Heavy fighters have no Dash. A press is buffered for 0.1 s. L1 and L3 scale move speed by 1.3 and impulses and dash speed by 1.15; L2 scales impulses and dash speed by 0.8.

Ice. On the ice tiles of L4 μ drops from 0.6 to 0.3, so a_max halves. Reaching full speed takes 0.94 / 1.0 / 1.04 s (Heavy / Normal / Light) instead of about 0.5 s, braking takes twice as long, and every slide distance doubles. No extra code is needed: the same traction rule reads the friction of the floor under the fighter.

The character visual (RollVisual) is a child of the spherical physics body. Replacing the earlier rolling-sphere prototype (D39), the six animal fighters stay upright and rotate smoothly to face their horizontal movement direction instead of rolling head-over-heels, while the parent collider and camera never roll. A jelly squash-and-stretch (scale 1.15 × 0.85 for 0.12 s) plays on take-offs, landings and hits. The squash is visual only. Weight-class sizing (r = 0.60 / 0.50 / 0.45 m) is used at full scale on every level except L2, where both the model and the collider are scaled to 0.75× so that six fighters fit the small disc.

<a id="63-collisions-and-wobble-knockback"></a>

## 6.3 Collisions and Newtonian knockback

Fighter-to-fighter contacts are not left to PhysX: fighters are on a layer that ignores other fighters, and the CollisionResolver tests the 15 possible pairs of six fighters each tick. For a pair A, B with centres p_A, p_B, contact exists when |p_B − p_A| < r_A + r_B. With the unit normal n = (p_B − p_A) / |p_B − p_A| and relative velocity v_rel = v_B − v_A, the fighters are approaching when v_rel · n < 0, and the impulse is:

> j = −(1 + e) (v_rel · n) / (1/m_A + 1/m_B)

> v_A ← v_A − (j_A / m_A) n     v_B ← v_B + (j_B / m_B) n     j_A = j·k_B·ρ_A     j_B = j·k_A·ρ_B

with e = 1.0. k is the impact factor of the fighter that hits. For a plain push, k is the class push factor (Light 1.22, Normal 1.05, Heavy 1.23); a Heavy fighter adds 5% for each earlier hit on the same target within 4 s, up to 30%. For a Dash, k = 1.10 for Normal, and 1.10 × 1.4 when its next consecutive Dash hits the same fighter within 4 s (that fighter shows an orange draining ring). A Light Dash rises from k = 1.08 for a tap to a fixed 150 N·s at full charge. ρ is the recoil a dashing fighter keeps when it hits a fighter that is not dashing: 0.7 for Normal, 1 down to 0.55 for Light as the charge grows; otherwise 1, so when two fighters dash into each other both take the full hit. The level scales these impulses (×1.15 on L1 and L3, ×0.8 on L2), and L4 also scales Dash hits by 0.65; the full-charge value is never raised above 150 N·s. Overlap is then removed by moving each fighter along n in proportion to its inverse mass, correcting 80% of the penetration beyond a 0.01 m slop to avoid jitter. A received impulse j_i of at least 30 N·s counts as a hit and stuns the receiver for t_stun = clamp(0.10 + 0.014·Δv, 0.15, 0.38) s, where Δv = j_i / m_i is the actual velocity shock.

Worked example: a Normal fighter (10 kg) dashing at 10 m/s hits a stationary target at level scale 1 (k = 1.10). The last column is the same hit on Frost Ring (μ_ice = 0.3, Dash hits ×0.65). Slide distances use the target's own braking a_max.

| Target class | j (N·s) | j × k (N·s) | Δv | Stun | Floor slide | Ice slide (L4) |
|---|---|---|---|---|---|---|
| Heavy (15 kg) | 120.0 | 132.0 | 8.8 m/s | 0.22 s | 4.0 m | 3.4 m |
| Normal (10 kg) | 100.0 | 110.0 | 11.0 m/s | 0.25 s | 5.0 m | 4.3 m |
| Light (7 kg) | 82.4 | 90.6 | 12.9 m/s | 0.28 s | 5.8 m | 4.9 m |

The Training Ring starts with a 12 m radius, so one Normal Dash from the centre never rings out a target: even with the L1 scale of 1.15 a Light fighter slides about 10.2 m. The two stronger hits can do it. A second consecutive Normal Dash (×1.4) sends a Normal target 9.9 m at level scale 1, and a fully charged Light Dash (150 N·s) sends Heavy, Normal and Light fighters 5.2, 9.4 and 15.9 m; both need a visible set-up, the orange ring or 0.6 s of standing still in smoke. As the floor shrinks, ordinary hits become enough. On L4 one Normal Dash moves a fighter less than 5 m, but a full charge doubles its slide on ice to 10.4, 18.8 and 31.9 m and throws any class off the 9 m floor. A Normal attacker also recoils by 10.3, 7.4 and 7.0 m/s against Heavy, Normal and Light, so dashing straight into a Heavy fighter stops the attacker.

## 6.4 Weight-class trade-offs

| Property | Heavy (Bear, Pig) | Normal (Cat, Penguin) | Light (Chick, Frog) |
|---|---|---|---|
| Best use | Holding the edge, taking a cannon gust, staying on the turntable, blocking a charge | General fighting; flexible on every level | Escaping dropping rings, tiles, blasts and pusher lanes, chasing |
| Weakness | Slow; no Dash | No clear edge in any situation | Flies far when hit |
| Dash | None; push ×1.23, up to +30% on one target | Instant, 3.2 m; next one ×1.4 | Charged, 2.2–4.5 m; up to 150 N·s |
| Air gust at the centre of L3 (167 N·s, no braking) | 11.1 m/s | 16.7 m/s | 23.8 m/s |
| Slide on ice after the dash hit in Section 6.3 | 3.4 m | 4.3 m | 4.9 m |
| Visual cue | Largest silhouette (r 0.60 m), deep squelch | Medium silhouette (r 0.50 m), mid squelch | Smallest silhouette (r 0.45 m), high squeak |

On ice, braking room matters more than weight: an ordinary Dash moves nobody off from the centre of Frost Ring, but a fully charged Light Dash throws any class off. This is the identity of Level 4. The counter is to watch for the smoke and hit the Light fighter during its 0.6 s charge, because a stun cancels it.

The class is chosen once in the lobby and kept for the whole session, so the trade-off is a commitment rather than a reaction. Each class has a level where it shines: Heavy on Moving Ground and Cannon Court, Light on Frost Ring and among the falling tiles, Normal everywhere. Two fighters share each class, so up to two players can pick their preferred class in a six-player lobby.

## 6.5 Hazard forces and ballistics

Air gust (H04). Inside a cone of half-angle 9° that crosses the whole arena (L = arena diameter), a fighter at distance d from the rim receives a continuous pushing force for t_g = 0.6 s:

> F(d) = F₀ · (1 − d / L)        F₀ = 555 N        J = F · t_g

Fire blast (H05). The fireball is launched at θ = 45° toward the target point at horizontal distance d and height difference Δh. The launch speed and flight time are:

> v₀ = √( g·d² / (2·cos²θ · (d·tanθ − Δh)) )        t = d / (v₀ · cosθ)

On a flat arena (Δh = 0) this reduces to v₀ = √(g·d); for d = 12 m, v₀ = 15.5 m/s and t = 1.10 s. The fireball is then integrated by the same fixed-step gravity. On impact it applies the same radial impulse to every fighter within R_b = 2.5 m, directed outward with a 30% upward component, and leaves a 2.5 m burning patch for 3 s that triggers a hot-foot hop every 0.5 s (vertical impulse v_y = 3.2 m/s, random horizontal nudge 1.5 m/s):

> J = 135 N·s for d ≤ R_b

Surface motion (H02, H07). On the turntable, v_surface = ω × r_c, where r_c is the fighter's offset from the arena centre; the outer ring uses its own ω_o, opposite to the turntable. The traction rule of Section 6.2 carries fighters with the floor; no fictitious centrifugal force is simulated.

Obstacle boxes (H07) and pusher blocks (H03). Each H07 box is a kinematic collider fixed to the outer ring at radius 5.25 m and moving at |ω_o|·5.25 ≈ 1.4 m/s; each H03 block is a kinematic collider moving along a straight lane at 3.0 m/s; boxes and blocks both leave play when the outer band drops at 60 s. A fighter that touches either receives a clean impulse along the obstacle's direction of travel t̂ plus, for H07, an outward component along the radial direction r̂; repeated contact within 0.5 s is ignored. Both are 0.8 m tall, so a jump (apex 1.2 m) clears them:

> J_b = 48 N·s · normalize(t̂ + 0.5 r̂)  (H03: r̂ term = 0)        Δv = 3.2 / 4.8 / 6.9 m/s        slide = 0.5 / 1.0 / 1.6 m

## 6.6 Progression, scoring and difficulty curve

Progression changes the arena and the opponents, never the player's statistics. Difficulty rises along two axes: one new hazard type per level, and bot skill (Appendix A). The bot roster for level N always contains one bot at tier D_N; the other four are drawn uniformly from tiers max(1, N − 2) to N.

| Level | Arena | New mechanic | Bot tiers | Mean tier | Target median match |
|---|---|---|---|---|---|
| L1 | Training Ring | Movement, bumping and ring drops (tutorial) | D1 | 1.0 | 60 s |
| L2 | Moving Ground | Reversing turntable, counter-rotating obstacle ring and crossing pusher blocks | D1–D2 | 1.6 | 70 s |
| L3 | Cannon Court | Fish cannons for wind and fire around the rim | D1–D3 | 2.2 | 75 s |
| L4 | Frost Ring | Ice floor with cracking tiles | D2–D4 | 3.2 | 75 s |
| L5 | Chaos Core | Falling brick tiles with four cannons | D3–D5 | 4.2 | 85 s |

Mean tier = (N + 4 × mean of the drawn range) / 5; for example L4 gives (4 + 4 × 3) / 5 = 3.2. The floor shrinks on every level: L1 ends with its ring drops (H01), while L2–L5 drop their outer bands at 60, 90 and 120 s, enter Arena Overdrive at 105 s and end at the 150 s time limit with the Golden Centre Ring decider, so late-match pressure always drives fighters into active combat.

*FIGURE 3  Difficulty curve: bot tier by level*

Economy. There is no currency and no pickup in the minimum product. The only tactical resources are the Dash cooldown (Light 2.0 s, Normal 2.5 s), positioning relative to edges, hazards and the Golden Centre Ring, and, under Rank, the three lives per match. Rank points are the session currency: one point per credited ring-out, so a fighter that plays aggressively near the edge earns more but risks more lives.

## 6.7 AI module summary

Bots use a finite-state machine (Countdown, Roam, Chase, Charge, Evade, Recover, Eliminated), utility scoring to choose a target, a danger map built from hazard telegraphs, and A* pathfinding on a 1 m grid whose cost rises with danger. Five profiles D1 to D5 change reaction delay, aim noise, prediction, edge margin, hazard awareness and how well the bot plays to its own and its target's weight class. Bots send the same input commands as human players to the same PlayerMotor, so they obey identical physics. Appendix A gives the full contract.
