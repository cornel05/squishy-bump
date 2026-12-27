# Appendix B Cutscene script and triggers

> IN THIS CHAPTER  Opening and ending cutscenes, play-area cards and their triggers.

This appendix implements the storytelling plan of Chapter 8: the Squishy Cup night in the Squishy Corner toy store. World, character and title names remain proposals until the team approves them; durations are production estimates.

## B.1 Presentation

The story is told through two short cutscenes, arena cards and environmental details, reusing existing characters, settings and animation; still images, transitions and simple poses can be combined. Cutscenes are subtitled and skippable. Voice-over is optional; the content stays clear with sound off.

## B.2 Opening cutscene: the store after closing

When: before the first match of a Single Player run. Expected length: 10–12 s.

| Beat | Image and action | Sound / on-screen text |
|---|---|---|
| 1. Closing time | The shutters roll down and the lights dim. The camera glides past shelves of toys to the STAR CATCHER claw machine, where the six squishy animals blink awake and hop out of the prize chute one by one | Music-box melody, a soft click of the shutter. Text: "Squishy Cup night" |
| 2. In front of the trophy | The Golden Squish shines on the counter beside a hand-drawn map of the five play areas. The group squeezes in for a photo; one touch makes them fall one after another, and the last one rolls a full turn and bounces up | Soft squishes and funny bounces |
| 3. To positions | The squishies look at each other, pop back into shape and hurry to the Training Ring pool island. The wall clock chimes; the title appears | "Six squishies, five play areas. Who will stay on top to the end?" |

The opening shows friendly competition and the group's lovable clumsiness. It names no main character and does not hint at a winner.

## B.3 Play-area introduction cards

Cards appear before the countdown and briefly set the mood and main challenge. Levels are always played in order, but each card still stands on its own because a Multiplayer session may start fresh at L1 with new players. Cards show for 2–3 s with the icon of the main mechanic; controls and live warnings are shown by the interface.

| Code | Level | Introduction line | Image |
|---|---|---|---|
| B02 | Training Ring | "Every Cup starts on the play mat. Watch the rings!" | Four-ring sand island in the garden pool with floats and the flood icon |
| B03 | Moving Ground | "Two rings, two directions. Hop over the blocks!" | Circus music-box turntable, obstacle ring and pusher lanes |
| B04 | Cannon Court | "The toy soldiers have loaded their cannons!" | Toy fishing board with four fish spitting wind and fire, and warning zones |
| B05 | Frost Ring | "Careful in the freezer: the ice is cracking." | Christmas snow-village frozen pond with one hex tile starting to crack |
| B06 | Chaos Core | "The top shelf is waiting. The Golden Squish is right there!" | LEGO brick castle courtyard with cannons and cracking brick tiles beside the trophy |

## B.4 Ending cutscene: laughing around the Golden Squish

When: after a completed Single Player run. Expected length: 6–8 s.

| Beat | Image and action | Sound / on-screen text |
|---|---|---|
| 1. Cup result | The result appears on the counter. A winner, if any, stands in the place of honour with friends gathered around | Result music and congratulations matching the real result |
| 2. A shared moment | The winner lifts the trophy while the others edge into the frame. Without a single winner, the trophy stands among the group | Cheers, applause or short expressive sounds |
| 3. The familiar fall | A squishy accidentally bumps a neighbour. The group tumbles into a heap as in the opening, then bounces up laughing as morning light reaches the window, and they hop back into the STAR CATCHER machine | Bounce, shop bell. Text: "See you next Squishy Cup!" |

The ending respects the contest result while friendship continues after the match. The line "Five play areas completed" is used only when the run data confirms all five levels were cleared.

## B.5 Results presentation by mode

| Case | Presentation |
|---|---|
| Single: match won | Short celebration; the match result shows before the next choice |
| Single: out of the match | The fighter falls onto the plush pile and bounces, unharmed. Message: "One fall, one more lesson!" |
| Single: run completed | Ending scene of B.4; congratulations reflect the run actually completed |
| Survival / Rank results | Result board and podium under the selected rule; Rank shows points and lives left; short celebration animation |
| Shared rank | Tied fighters are honoured equally; no single winner is invented |
| Early exit or lost session | A suitable message; no festival-complete scene |

The plush pile catches every falling squishy. Under Survival it appears only after elimination or on the result screen; under Rank it is also the respawn moment, when a fighter with lives left springs back onto the floor after 2 s.

## B.6 Triggers

| Code | Content | Trigger |
|---|---|---|
| B01 | Opening cutscene | A new Single Player run starts, before the tutorial and fighter selection |
| B02–B06 | Play-area cards | The level has loaded, before the countdown |
| B07 | Ring-drop, Overdrive or Golden Centre Ring warning | L1: warnings at 42, 72, 102 and 132 s; L2–L5: floor warnings at 57, 87 and 117 s, Arena Overdrive banner at 105 s and Golden Centre Ring / red clock at 140 s |
| B08 | Single Player match feedback | The match result is confirmed |
| B09 | Single Player ending cutscene | The run is confirmed complete under Section 3.5 |
| B10 | Multiplayer summary | The session ends and the host confirms final standings. Scores appear in Rank only. |

Each event plays once at its moment. In Multiplayer, introductions and summaries follow the shared session flow and never pause one player mid-match.

## B.7 Skipping and transitions

Watching or skipping the opening leads to the tutorial if the player has not finished or skipped it. Otherwise the opening leads directly to the lobby. The tutorial also ends at the lobby. Skipping the ending leads to the result screen or the next choice. Cutscenes never change points, ranks or completion, and do not count on the match clock. See Sections 3.7 and 9.3.
