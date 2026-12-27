# 7. Living Arena hazards

> **In this chapter:** Seven autonomous hazards: parameters, telegraphs, physics and counter-play.

Every hazard is simulated by the host, scheduled from the match seed and announced to clients by a reliable event carrying the host tick at which it acts. Each hazard has a telegraph of at least 1.0 s. Hazards affect bots and humans identically.

| ID | Hazard | Levels | Summary |
|---|---|---|---|
| H01 | Ring drop | L1 | The outermost 3 m ring drops at 45, 75, 105 and 135 s |
| H02 | Turntable | L2 | Central disc rotates and reverses |
| H03 | Pusher blocks | L2 | Two blocks run back and forth across the arena and push fighters off |
| H04 | Air cannon | L3, L5 | Sweeping cone gust |
| H05 | Fire cannon | L3, L5 | Lobbed fireball, blast, burning patch |
| H06 | Cracking ice tiles | L4, L5 | Slippery ice tiles crack, fall and respawn |
| H07 | Obstacle ring | L2 | Outer ring turns against the turntable; its boxes push fighters off |

## 7.1 H01 Nước tràn Training Ring

Đảo có bán kính 12 m và chia thành bốn vành đồng tâm rộng 3 m. Ở giây 45, 75, 105 và 135, nước tràn từ mép ngoài vào giữa và phủ lần lượt từng vành. Viền bọt mỏng xuất hiện ở mép ngoài khoảng 0,25 giây trước mỗi đợt. Đúng mốc H01, collider tắt và viền sóng bắt đầu quét vào trong khoảng 1,2 giây. Nước phủ dần phía sau viền sóng. Mực nước cuối trận chỉ dâng lên sau khi sóng đã quét hết đĩa giữa. Sàn giữ nguyên vị trí. Khi mép sóng chạm một chướng ngại, nó chìm xuống rồi khuất. Khi mép sóng chạm cây dừa, thân và tán xoay cùng nhau quanh gốc theo hướng ngả riêng của từng cây rồi chìm trong khoảng 2,4 giây (D112). Khi vành ngập hết, phần hình ảnh còn lại của vành cũng được ẩn. Khi đợt tràn bắt đầu, host tắt collider của sàn và vật thể trên vành đó, khiến nhân vật còn đứng ở đó rơi xuống. Bán kính chơi giảm theo các mốc 12 → 9 → 6 → 3 → 0 m. Mép mesh cát và lớp nước tràn dùng cùng đường biên với collider. Mặt nước nền ở cao độ −0,025 m, sát mặt cát +0,02 m. Viền bọt nhấp nhô dọc mép cát khi nước yên. Shader URP riêng cho L1 chuyển nước xanh ngọc ở vùng nông sát cát sang xanh đậm ở xa. Các dải gợn tiến vào bờ và tan thành mảng bọt theo mép phần cát còn khô. Mực nước L1 dâng theo các đợt H01 (SB-83). Đợt cuối nâng mặt nước qua mặt sàn đảo.

Cảnh báo bắt đầu trước 3 giây. Mép trong của vành chuyển vàng hổ phách, rồi nháy đỏ 2 Hz trong giây cuối. Rank ngừng hồi sinh sau đợt thứ ba ở giây 105. Sau đợt cuối, trận kết thúc khoảng giây 136. Các màn còn lại có giới hạn 150 giây (mục 3.6).

## 7.2 H02 Turntable, H07 obstacle ring and H03 pusher blocks (Moving Ground)

| Parameter | H02 Turntable (centre ring) | H07 Obstacle ring | H03 Pusher blocks |
|---|---|---|---|
| Geometry | Disc radius 4 m at the arena centre | Ring from radius 4 to 6.5 m around the turntable; three boxes 1.2 (along the ring) × 1.0 × 0.8 m at radius 5.9 m, 120° apart; the inner lane (4–5.4 m) has no boxes | Two blocks 1.5 (along the lane) × 1.0 × 0.8 m on two straight east–west lanes at z = +1.2 and −1.2 m, from a dock at x = −9.5 m to a dock at x = +9.5 m, crossing both rings; docks are off the floor |
| Motion | ω = 20°/s (0.35 rad/s); edge speed 1.4 m/s | ω_o = 15°/s opposite to H02; boxes at 1.5 m/s, outer edge 1.7 m/s | 3.0 m/s with a 0.3 s ease at each end; one pass ≈ 6.3 s; block A starts west, block B east, so they run in opposite directions |
| Change | Reverses every 15 s with a 2 s linear ramp | Reverses together with H02, so the two rings always turn in opposite directions | Waits at least 2 s at a dock, then departs only if the host predicts that no H07 box will cross its lane during the pass; first departure at 5 s |
| Telegraph | Arrow decals turn amber 2 s before reversal; ramp sound | Boxes always visible with an amber stripe on the leading face; whoosh within 2 m, that is 1.3 s ahead | Lanes painted with amber stripes at all times; dock light turns amber 1.0 s before departure, with a toy horn |
| Physics | Kinematic body; v_surface = ω × r_c | Kinematic ring, v_surface = ω_o × r_c; box impulse J_b (Section 6.5), +1 Wobble; jump to clear | Kinematic box; impulse J_b along the lane (Section 6.5), +1 Wobble; jump to clear |

## 7.3 H04 Air cannon and H05 fire cannon (Cannon Court)

Cannon Court uses the raised grey disc of radius 12 m. The recessed grey bowl and outer decoration are fall zones. Bốn miệng cá trên vành đỏ có thể thổi gió. Hai trong số đó dùng chung điểm gắn với họng pháo lửa cam. Pháo lửa quét trong góc giới hạn để hướng bắn đi qua vùng chơi. Tầm bắn tính thêm khoảng cách từ miệng cá tới mép đĩa. Fire shots occur at 4, 12, 20 s and gusts at 8, 16, 24 s, repeating every 8 s by type. Each gust picks one of the four fish mouths using the match seed, avoids the previous mouth and points through the disc centre. In Chaos Core one air and one fire cannon stand on opposite sides (west and east) and fire every 4.0 s. Players never control cannons.

| Parameter | H04 Air cannon | H05 Fire cannon |
|---|---|---|
| Aim | Freezes its sweep yaw when the telegraph starts | Locks the closest fighter to its sweep line within the 10–16 m targeting range. L3 adds the mouth-to-rim distance and considers fighters on the disc. Without a target, L3 aims at the midpoint of the sweep line across the disc and L5 aims 13 m along the line. |
| Telegraph | 1.0 s barrel glow and a translucent amber cone on the floor. In L3 the cone turns light blue and wind streaks travel from the fish mouth while the gust pushes | 1.0 s glow, then a landing marker while the projectile is in flight. In L3 the same red marker stays lit for 0.45 s at impact, then reveals the filled burning patch with the same radius. The projectile grows to 90% of the marker diameter |
| Effect | Cone half-angle 15°, 20 m base range in L3 plus the mouth-to-rim distance, 10 m in L5, 0.6 s gust, F₀ = 450 N in L3 and 150 N in L5; +1 Wobble if J ≥ 30 N·s | Blast and landing marker radius R_b = 4 m in L3 and 3 m in L5, fixed J = 135 N·s in L3 and J₀ = 90 N·s in L5, +2 Wobble; burning patch radius 4 m in L3 and 2 m in L5 for 3 s adds +1 Wobble per full second inside |
| Counter-play | Step out of the cone; a Heavy fighter slides least | Leave the marker; Light fighters escape fastest |

## 7.4 H06 Cracking ice tiles (Frost Ring)

Frost Ring is a frozen lake: a circular floor of 61 hexagonal ice tiles, 2 m flat-to-flat (a centre tile plus four rings: 1 + 6 + 12 + 18 + 24, outer radius about 9 m), with friction μ_ice = 0.3, so every fighter slides about twice as far as on the standard floor (Section 6.2). Ice and cracking form one idea, a frozen floor that breaks, so the level still introduces a single new concept. Every 3.0 s the host selects k tiles (k = 2 for 0–30 s, 3 for 30–60 s, 4 after 60 s). A selected tile shows spreading white cracks, blinks red and shakes for 1.5 s, then shatters and falls. It respawns after 10 s with a 1 s fade-in; its collider turns on only when no fighter overlaps it.

- Weighted choice. Selection weight w = 1 + 1.5 × (number of fighters standing on the tile), so standing still is risky for everyone equally.
- Floor floor. At least 60% of tiles (37) stay solid at all times.
- Connectivity. A tile is skipped if removing it would split the largest solid region; this is checked by a breadth-first search over the 6-neighbour hexagonal tile graph.

## 7.5 Chaos Core combination

Chaos Core kết hợp 61 ô băng H06 của Frost Ring với một pháo khí H04 và một pháo lửa H05. Mặt băng có hệ số ma sát 0,3. Khung gạch ngoài 13 × 12 bao quanh đấu trường bán kính 14,5 m. Pháo Peashooter cao 3 m đặt trên trụ sát mép bàn (mục 9.2.5, D106).

Pháo bắn cách nhau 4 giây. Cứ 3,5 giây, H06 chọn hai ô và tăng lên ba ô sau giây 45. Viền nổ, vùng gió và vết nứt phải dễ đọc khi chồng lên nhau. Luôn giữ tối thiểu 37 ô băng và áp dụng quy tắc liên thông ở mục 7.4.
