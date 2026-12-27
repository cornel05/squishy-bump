# 4 The fighter

> IN THIS CHAPTER  Every state a fighter has, how it changes and how the player sees it.

## 4.1 Fighter definition

Every player controls one squishy animal. All fighters share the same rules; the only statistical difference is the weight class, which comes from the fighter chosen in the lobby and stays fixed for the session. Colour and fighter silhouette identify the player. There is no health and no weapon. A fighter's only actions are moving, jumping and dashing, and its only way to be defeated is a ring-out (or, under Rank, running out of lives).

## 4.2 Fighter properties

| Property ID | State and changing action | Effect and player feedback |
|---|---|---|
| PF01 Movement | Horizontal velocity under the traction rule; v_max by weight class | Upright facing with smooth yaw and squelch pitch following speed |
| PF02 Weight class | Heavy, Normal or Light; set by the fighter picked in the lobby; never changes during the session | Mass, radius, top speed and traction; silhouette size; class badge on the HUD and in the lobby |
| PF03 Dash | Light: ready, charging (up to 0.6 s), dashing, cooling (2.0 s). Normal: ready, dashing, cooling (2.5 s). Heavy: none | Dash distance and speed depend on class and charge (Section 6.1). The hit is class-specific. Visuals include Light charge smoke, trail and whoosh. |
| PF04 Jump | Grounded or airborne | Apex 1.2 m; 30% air control; landing puff |
| PF05 Wobble (retired) | Removed by the Newtonian redesign. | See PF06 for velocity-scaled stun. |
| PF06 Stun | clamp(0.10 + 0.014·Δv, 0.15, 0.38) s after a ≥ 30 N·s hit (Δv = j_i / m_i) | Input ignored (buffered for 0.1 s); stars over the head |
| PF07 Activity and lives | Alive, Respawning (Rank, 2 s, then 1.5 s invulnerable), Eliminated (spectating) or Disconnected; lives 3 → 0 under Rank | Fall splash, lives hearts on the HUD, blinking outline while invulnerable; spectator camera cycles alive fighters |
| PF08 Placement and points | Match placement follows elimination order and the time-limit tiebreak in Section 3.6. Rank awards +1 per credited ring-out and keeps a session total. | Rank score pop, results, Tab scoreboard and podium. Survival shows placement and elimination status. |

## 4.3 Rewards

| Reward | Acquisition and feedback |
|---|---|
| Match win | Last fighter standing; crown pop, slow-motion final ring-out, victory jingle. |
| Ring-out points (Rank) | Every credited ring-out; +1 pop above the pusher and the score on the WINNER page. |
| Level clear (Survival) | Advance to the next arena; retry count shown. |
| Session podium and ending | Single-player ending cutscene, then the WINNER page with the top three fighters in 3D, back to the lobby. |
| Personal records | Best Survival run and best Rank score saved locally. |

There are no pickups, power-ups, currency or unlockable statistics in the minimum product. Rewards are status and feedback only, so every match starts equal.

## 4.4 Action priorities

Within one tick the host processes a fighter's input in this order: jump, dash, then movement. A dash (Light and Normal only) is allowed in the air once per airtime and is rejected during stun or respawn; a Light fighter that is stunned or jumps while charging loses the charge. Inputs arriving during stun are buffered for at most 0.1 s; inputs during the 2 s respawn wait are discarded. The host validates every cooldown, so a client cannot dash faster by sending more commands.

PART III · DESIGN
