# 12 Art and audio

> IN THIS CHAPTER  The current look and sound of Squishy Bump: characters, Creative palette, level targets, hazard readability, UX/UI screens and audio.

All 3D character models, the STAR CATCHER claw-machine lobby, all five L1–L5 maps and the UX/UI / Console screens shown in this chapter are final Creative team assets integrated in Unity (SB-75–SB-78); all earlier concept art has been removed. Full provenance is listed in Appendix C.

## 12.1 Visual direction

Squishy Bump presents a bright, playful toy-store world after closing time: six plump, glossy squishy animals with distinctive headgear (leaf sprout, strawberry beret, witch hat, nightcap, duckling hat, frog hood) gather inside the pastel-purple STAR CATCHER claw machine and compete across five themed toy-set arenas (garden pool, circus music box, ocean fishing board, Christmas snow village and LEGO brick castle). Arena play surfaces keep strong figure-ground contrast so fighters and telegraphs remain the clearest elements on screen; there is no blood or weapon, only jelly squash, speed trails and impact rings.

*FIGURE 11  Key art v1.6 (bg_start.png): Creative's six squishy animal fighters (Bear, Pig, Cat, Chick, Frog, Penguin) on display stands.*

## 12.2 Characters and weight classes

Every fighter is a plump squishy animal toy (SB-76) with a distinct head accessory readable at third-person camera distance, pairing silhouette with colour. Weight class is shown by physical size from Section 6.1 (Heavy r = 0.60 m = 1.2× Normal; Light r = 0.45 m = 0.9× Normal), floating class cards in the lobby (card_heavy/normal/light.png) and 3D-rendered UI avatars (avatar_0–5.png) on the HUD. Fighters move upright facing their direction of travel with jelly squash-and-stretch instead of rolling. Fighters keep this size on every level except L2, where model and collider are both scaled to 0.75×.

| Fighter | Class | Colour | Silhouette cue & asset files |
|---|---|---|---|
| Bear | Heavy | #B19659 | Round brown bear, cream belly, tiny green sprout on top · Bear.glb / avatar_0.png |
| Pig | Heavy | #F9B8BE | Plump pink pig, snout, strawberry beret with leaf & small daisy · Pig.glb / avatar_1.png |
| Cat | Normal | #AA77D6 | Lavender cat wearing a purple witch hat with gold buckle · Cat.glb / avatar_2.png |
| Penguin | Normal | #A4BFF2 | Sky-blue penguin wearing a dark-blue nightcap with white pom-pom · Penguin.glb / avatar_3.png |
| Chick | Light | #EABD71 | Small pale-yellow chick topped with a tiny yellow duckling hat · Chick.glb / avatar_4.png |
| Frog | Light | #87E57A | Small mint-green frog in a big-eyed frog hood, cheeky tongue out · Frog.glb / avatar_5.png |

*FIGURE 12  Six 2D UI avatars rendered from Creative's 3D models (avatar_0.png–avatar_5.png): Bear, Pig, Cat, Penguin, Chick, Frog.*

*FIGURE 13  The three weight-class cards above the lobby pads in the current build: Heavy 15 kg, Normal 10 kg, Light 7 kg, with their Dash speeds.*

*FIGURE 14  The six fighters lined up in the lobby at their true weight-class size: Bear, Pig (Heavy), Cat, Penguin (Normal), Chick, Frog (Light).*

## 12.3 Palette, type and style guide

| Role | Hex | Rule |
|---|---|---|
| Fighter colours | Six hues | #B19659 (Bear) #F9B8BE (Pig) #AA77D6 (Cat) #A4BFF2 (Penguin) #EABD71 (Chick) #87E57A (Frog); used for name tags and scoreboard dots |
| Primary UI (Creative) | #410E9E · #FD5FB0 · #3ED5D0 | Three core UX/UI kit colours (deep purple outlines/frames, pink star/badge accents, cyan-mint button fills and sliders) |
| STAR CATCHER Lobby | Pastel purple · cyan-mint | STAR CATCHER claw machine (Lobby.glb) and Console UI (console_lobby, console_rooms, card_heavy/normal/light) |
| L1 ring bands | #CDB4DB #A8E6CF #FFE8D6 #BDE0FE | Ring colours of the first mock-up; in the current build all four rings are sand, and only the flood line is amber or red |
| Ice | #BDE0FE | Ice tiles and air gusts only |
| Warning | #FFB703 | Reserved for telegraphs; never decoration |
| Danger | #E63946 | Reserved for imminent impact (flashing 2 Hz) |
| Ink | #1F2340 | Text and outlines |

All six animal colours use calm pastel tones distinct from danger red (#E63946); imminent danger signals always pair 2 Hz red flashing with a shape (cross ring, cracks, floor line) for colour-blind readability. Creative's UX/UI kit (SB-74–SB-77) uses #410E9E, #FD5FB0 and #3ED5D0 together with the Sleeping display font (paired with Baloo 2 for full Vietnamese diacritic support).

*FIGURE 15  Official Creative UI colour palette (#410E9E, #FD5FB0, #3ED5D0).*

## 12.4 Level visual targets

Each level is a distinct toy-set arena built from Creative's 3D map pack (SB-78): four-ring sand island in a garden pool (L1), spinning circus music box on a walnut table (L2), ocean fishing-game board on a foam mat (L3), Christmas snow-village ice rink in a snow globe (L4) and LEGO brick castle courtyard (L5). Scaled physics top-down layouts remain in Section 9.2.

| L1 Training Ring · Sand island with drifting floats in a garden pool | L2 Moving Ground · Music box with counter-rotating rings and tumbler toys |
|---|---|
| L3 Cannon Court · Fishing board, fireball on its way to the marked spot | L4 Frost Ring · Snow-globe rink with two tiles about to fall |
| L5 Chaos Core · Checkerboard brick floor in the castle courtyard | 3D lobby · STAR CATCHER claw machine, fighter picked |

Figure note: all six images above were rendered in Unity from a running match or lobby of the 23/12/2026 build; asset file paths are listed in Appendix C.

## 12.5 Hazard readability

- Hazards telegraph at least 1 s ahead in amber #FFB703: glowing cannon, floor cone, drop or flood line, dock light of the pusher blocks (Figure 16). The one exception is the L2 turntable, whose reversal is shown only by the disc slowing down.

- Just before impact the signal switches to red #E63946 flashing at 2 Hz: breaking ice tile, dropping ring, fireball landing spot, the clock in the last 10 s.

- Amber and red are never used as decoration on an arena floor; the L1 rings are plain sand.

- Signals never rely on colour alone: each one pairs colour with a shape (cone, ring with a cross, crack lines, floor line) for colour-blind players.

*FIGURE 16  Hazards in the running game. L1: (a) flood line, red in the last second; (b) the island after the first ring went under. L2: (c) tumbler toys on the rings and in the pusher lanes; (d) the outer band falling at 60 s. L3: (e) fireball and its landing marker; (f) amber gust warning, with a burning patch; (g) the gust blowing. (h) L4: red cracked tiles and open holes. (i) L5: red bricks about to fall.*

*FIGURE 17  Combat effects: (a) smoke behind a Light fighter while its Dash charges; (b) hit burst; (c) orange ring on the target of the ×1.4 follow-up; (d) splash of a ring-out; (e) bubbles of a respawn; (f) Golden Centre Ring in the last 10 seconds.*

<a id="126-interface-visual-mockups"></a>

## 12.6 Creative UX/UI screens and icons

These screens come from the 23/12/2026 build and use Creative's UX/UI and Lobby Console kits (SB-75, SB-77): match HUD, round result, main menu, Find Server, lobby console and WINNER page, then the HUD and medal icons. Figure 18 shows the remaining screens.

*Match HUD: lives, clock, standings, dash and class frame; the orange ring marks the ×1.4 follow-up target*

*Round result in Rank: own fighter, score and the six places*

| Main menu | Find Server: LAN rooms with players, rule and password mark (sample rooms) |
|---|---|
| Lobby console at the desk: Match Setup, Map and room options (LAN host) | WINNER page with the top three in 3D |

*Life*

*Lost life*

*Timer*

*1st*

*2nd*

*3rd*

*Home*

*Next*

*FIGURE 18  Other screens: (a) lobby entrance, waiting for any key; (b) Settings; (c) arena card; (d) spectator view after the last life; (e) ending cutscene; (f) Credits.*

## 12.7 Audio direction

The approved mix gives the menu and lobby, each arena and the WINNER screen their own music. Short effects keep the toy-like sound and follow UI or gameplay events.

| Cue | Selected sound | Playback |
| --- | --- | --- |
| Collision | Light bump and strong squish | Level and pitch still follow the existing impact feedback. |
| Movement | Dash, jump, landing and steps | Local steps follow distance travelled on the ground. |
| Roster and Rank | Bubble pick, pop respawn and water drop on ring-out | Short cues are triggered by fighter selection, respawn and water contact. |
| Cannons | Fuse hiss, low blast and fast fireball pass | Separate aim and fire cues. Air release uses one short gust. The projectile pass is a one-shot. |
| Floor and ice | Low rumble, heavy drop and synthetic ice crack | Separate warning and fall. Ice slide follows the moving local fighter on ice. |
| L2 props | Box whoosh, dock bell and turntable hum | The turntable ambience plays during the match. |
| Results and Overdrive | Toy bell and toy power-up | The win cue ducks music. Overdrive has its own cue. |
| UI | 13 interface cues | Includes focus, room actions, countdown, GO and error. The countdown tick also marks the last 10 s. |
| Ambience | Room hum, water, cold wind, fire, turntable and ice slide | Scene beds follow the map. The fire loop follows the closest visible burning patch. |

| Scene | Track | Mood |
| --- | --- | --- |
| Main menu and STAR CATCHER lobby | Prize Counter Glide | Electro-funk |
| L1 · Training Ring | Floatie Shuffle | Tropical bass |
| L2 · Moving Ground | Carousel Relay | Circus breakbeat |
| L3 · Cannon Court | Tidal Traction | Liquid breakbeat |
| L4 · Frost Ring | Snow Globe Shuffle | Winter garage with sleigh-bell texture |
| L5 · Chaos Core | Plastic Crown | Future bass |
| WINNER and Single Player ending | Crown of Jelly | Celebratory future bass |

The seven original tracks were made with Sound. The loops are approximately 20 seconds. The asset ledger and Appendix C record the file, creator, licence and processing for each of the 46 runtime clips.

## 12.8 Known gaps

- Creative's 3D animal fighters (SB-76), STAR CATCHER claw-machine lobby (SB-76), UX/UI & Lobby Console kits (SB-75, SB-77) and L1–L5 environments (SB-78) have fully replaced the earlier concept art and are integrated in Unity.

- Captures in Section 12.6 come from the running game; the rooms in the Find Server image are sample entries.

- Screenshots in Chapter 12 were taken from the build of 23/12/2026. The five top-down layouts in Section 9.2 and Figures 9 and 10 were redrawn for v1.7.

- Gust and fireball flight intentionally use short cues. Windows build listening pass completed and approved on 28/12/2026.
