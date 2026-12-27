# 3 How to play

> IN THIS CHAPTER  A match from the player's seat: loop, controls, modes, rules and onboarding.

## 3.1 Playing a match

You are Cat, a Normal-class fighter, and you land on the Cannon Court fishing board with five other squishy animals. The countdown ends and everyone rushes to the centre. You dash into Chick, a Light fighter, and it slides almost five metres toward the edge. Then a toy fish on the rim glows and a cone appears on the floor. Bear beside you, a Heavy fighter, is pushed back far less by the gust, but you step out of the cone just in time while Chick flies off the court.

At 60, 90 and 120 seconds the outer floor drops away; the fish fall silent at 90 and only the small centre of the board is left. At 105 seconds Arena Overdrive is announced. With ten seconds left, the clock turns red and a Golden Centre Ring pulses in the middle of the board. Two fighters are left: you and Bear. You cannot out-push a Heavy fighter head-on, so you bait Bear into charging you near the rim, sidestep at the last moment, and watch it slide past you into the void. You are the last one standing. Had the clock run out first, the fighter closest to the centre would have won. Under the Rank rule the same play scores a point if you touched Bear within 3 s, and a fallen fighter respawns until its three lives are gone or time is up.

## 3.2 Play outline

| Template prompt | Player experience and governing section |
|---|---|
| Opening the game application | Start screen: Single Player, Create Server, Find Server, Settings, Credit, Exit Game; the rule and session length are chosen at the desk console inside the walkable 3D lobby (Sections 5.3 and 11). |
| Game options | Mouse sensitivity, camera distance, master, music and effects volume, screen shake on or off; saved JSON key-binding overrides supported (in-game rebind UI screen is P1, D37). |
| Story synopsis | After closing time, six squishy animals in a toy store come alive and compete across five play areas of the store for the Golden Squish trophy on the top shelf (Section 8). Opening and ending cutscenes frame single-player runs. |
| Modes | Single Player or Multiplayer, each with the Survival or Rank session rule (Section 3.5). |
| Game elements | Move, jump, class-based Dash, Newtonian bump, fighter weight classes, Arena Overdrive, lives and respawn (Rank), living-arena hazards (Sections 3.3, 6, 7). |
| Game levels | Five arenas played in order, each adding one mechanic: Training Ring, Moving Ground, Cannon Court, Frost Ring, Chaos Core (Sections 9 and 7). |
| Player controls | Keyboard and mouse (Section 3.4). |
| Winning | Survival: be the last fighter on the floor. Rank: score the most ring-out points over the session (Section 3.6). |
| Losing | Survival: falling off eliminates the fighter for that match. Rank: each fall costs one of three lives; with no lives left the fighter is out of the match (Section 3.6). |
| End | The ending cutscene in single-player, then the WINNER page with the podium and a return to the 3D lobby. |
| Why is all this fun | Instant readability, zero-clutter HUD, squishy physical comedy, Arena Overdrive climaxes and class match-ups against a moving arena (Section 2.1). |

## 3.3 Core loop

Read the arena, take a position that suits your weight class, then move, jump, dash or dodge to bump rivals into hazards or off the edge. Pure Newtonian impulses and hazard forces govern every collision, while the shrinking floor, and Arena Overdrive from 105 s, raise the pressure until a ring-out decides the fight. In Survival the last fighter standing wins the match; in Rank every ring-out scores a point for the last fighter that touched the victim, and the victim respawns while it has lives left. A fighter that is out spectates (or retries the level in Survival single-player) and returns to the loop in the next match.

*FIGURE 1  Core loop*

## 3.4 Player controls, actions and feedback

| Input | Action | Feedback and limit |
|---|---|---|
| WASD | Move (camera-relative) | The fighter moves upright facing its travel direction with a soft squelch; acceleration depends on weight class and floor (Section 6.2). |
| Mouse | Orbit camera | Sensitivity adjustable; pitch clamped between 15 and 60 degrees. |
| Space | Jump | Only when grounded; 1.2 m apex; squash on take-off and landing puff. |
| Shift or left mouse | Dash | In the move direction (or facing if idle). Light: hold Shift up to 0.6 s to charge, release to launch (2.2–4.5 m), 2.0 s cooldown. Normal: press for an instant 3.2 m Dash, 2.5 s cooldown. Heavy: no Dash. Trail, whoosh and a HUD cooldown ring. |
| Tab | Scoreboard | Hold to view placements and points; the game keeps running. |
| Esc | Menu | Pauses only in single-player. In multiplayer it opens an overlay while the match continues. |

Player feedback for a bump: hit-stop of 40 ms on the host-confirmed hit, jelly squash and stretch on both fighters, a squish sound whose pitch rises with impulse, a screen shake proportional to the received impulse, impact ring particles and stars over a stunned victim. There are no overhead damage counters. A charging Light fighter stands still and puffs grey smoke behind it, so opponents can see the Dash coming; an orange draining ring under a fighter shows that the Normal attacker's next consecutive Dash on it hits harder (Section 6.3). A fighter can never attack directly: every effect comes from movement, mass and the arena. The weight class is fixed, so the controls stay at six responsive inputs.

Light charge smoke is visual only (D142). It starts with the charge, thickens at full charge, and stops on release or cancellation. A remote client uses the Light fighter’s last movement direction for the smoke.

## 3.5 Modes and session structure

Terminology follows Section 5.2: a level is one arena; a match is one play of a level; a run or session is the ordered sequence of levels, always starting at L1. Single Player always plays L1 to L5; in Multiplayer the host chooses the length L1 to Lk (k = 1 to 5).

| Rule | Survival · Single | Survival · Multiplayer | Rank · Single or Multiplayer |
|---|---|---|---|
| Players | 1 human + 5 bots | 2–6 humans | 1 human + 5 bots, or 2–6 humans |
| Level order | Always L1 to L5 | L1 to Lk, k chosen by the host (1–5) | Single: L1 to L5; Multiplayer: L1 to Lk |
| In a match | One life; advance only as the sole last fighter, otherwise retry the same level | One life; after the match the lowest-placed players are knocked out of the session (formula below) | Three lives; respawn 2 s after a fall until the time limit (L1: until the third ring drop); always continue to the next level |
| Points | Not used | Not used; final rank follows knockout order | +1 per ring-out for the last toucher within 3 s; points accumulate over the session |
| Session end | After clearing Lk: victory cutscene | Final standings and a podium when there is a champion. Eligible-player disconnects can end the session early (Section 3.5). | After the last level: ending cutscene (Single), then final ranking and podium |

> n_out = ⌈ (N − 1) / L_left ⌉

Multiplayer Survival knockout. Compute n_out from the eligible roster before forfeits, with L_left including the level just played. Dropouts forfeit their place and rank below connected players. Before the final level they count toward n_out, and the host caps additional knockouts to keep at least two connected contestants. With no dropouts, six players over five levels lose one per match, and six over two levels lose three, then two. At the final level all but the sole first-place fighter are knocked out. A tie crossing the cutoff, including a tie for first in the final, replays the same level with the remaining roster, fighters and seed (D38). If only one eligible player remains connected, the session ends early with that player as champion. If none remains connected, the session ends without a champion. Knocked-out players spectate the rest of the session, and the final ranking follows knockout order.

Bots exist only in single-player and take the five fighters the player did not choose, so every class is always on the floor. In Survival the bot roster and the hazard seed are kept for retries, so a retry tests the player's skill rather than luck. Retries are unlimited; the run summary shows how many were used.

## 3.6 Winning, losing and edge cases

- Ring-out. A fighter falls out when its centre drops below the kill plane (y = −5 m) or leaves the arena bounds. In Survival this eliminates it from the match. In Rank it loses one life and, if lives remain and respawns are still open (until the time limit; on L1 until the third ring drop at 105 s), it respawns after 2 s with 1.5 s of invulnerability at a valid respawn point (see the rules below); its dash cooldown resets.

- Elimination and placement. A fighter with no lives left (one life in Survival) is out of the match. Elimination order decides placement: the first fighter out takes the last rank. The match ends when one fighter remains, which takes rank 1, or when the time limit is reached.

- Rank points. Each ring-out gives +1 to the last other fighter that touched the victim in the previous 3 s. A fall without a qualifying touch gives no point. Rank respawns use valid remaining floor, at least 1.5 m inside the safe boundary, away from opponents and hazards. Avoid a band due to drop within the 3 s warning. On L2–L5, if all valid candidates are threatened, respawn on time at the least threatened point with respawn invulnerability. L1 requires a point outside active hazards.

- Same-tick eliminations share the better rank and the following rank is skipped. If the last fighters fall in the same tick, they share rank 1. In Single Player Survival, a shared rank 1 triggers a retry. In LAN Survival, a tie crossing the knockout threshold or for first at the final level triggers a replay with the eligible roster, fighters and seed, subject to the disconnect exception in Section 3.5.

- Session ranking. Survival single-player reports the levels cleared and the retries used; Survival multiplayer ranks by knockout order. Rank uses total points; ties are broken by total lives remaining, then total survival time.

- Result confirmation. The host confirms a match result 0.5 s after the last elimination it detects, so falls that happen almost together are ranked identically on every PC.

- Time limit and Centre Control. Every match on L2–L5 ends at 150 s; on L1 the last ring drops at 135 s, so the floor is gone first (Section 7.1). On L2–L5 the outer floor drops at 60, 90 and 120 s (Section 7.1), Arena Overdrive starts at 105 s (Section 7.5), and in the final 10 seconds (140–150 s) a Golden Centre Ring (radius 2.5 m) pulses at the arena centre (0, 0); on L2 and L4 it is wider than the floor that is left. If two or more fighters are still alive at 150 s, they are ranked by horizontal distance to the centre (0, 0), closest first; distances within 0.05 m share the rank. In Survival single-player the player advances only as the sole first-ranked fighter (and in LAN Survival, a tie across the knockout cut or for 1st on the final level triggers a replay, D38). Under Rank, points already scored stand, and match placement follows lives left, then horizontal distance to the centre.

- No soft-lock. Because of the ring drops on L1 and the 150 s time limit on L2–L5, every match ends by 150 s even if every fighter stands still.

## 3.7 Onboarding

The first single-player run plays the opening cutscene, then five short lessons on the Training Ring, and only then opens the fighter-selection lobby. Prompts appear one at a time and advance when the action is performed: move, jump, push a training toy off the edge, then dash with a Light and a Normal fighter. The dash prompts also sum up the three weight classes. Finishing or skipping the tutorial is saved, so it is not shown again (Section 9.3 and Appendix B). The five bots join only in the real match, all at difficulty D1, where the first ring drop at 45 s teaches players to watch the floor. In multiplayer, the 3D lobby has a controls board that players can walk up to.
