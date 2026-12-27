# Design change log (A02 vs GDD v1.3)

Every deviation from GDD v1.3 made during A02 is one entry here, continuing the numbering of GDD
Appendix D (D01–D32 are in [`gdd/appendix-d-change-log.md`](gdd/appendix-d-change-log.md)).

Format, one entry per line block, newest last:

> **Dnn · dd/mm/yyyy** · what changed and why (one or two sentences) · Scope: GDD sections · Issue: #n

How to add one: run the `design-change` skill (`.agents/skills/design-change/SKILL.md`). It opens an issue
labelled `design-change` and appends the next D-number here in the same PR as the change.

---

**D33 · 14/11/2026** · Chốt hạn Assignment 02 ngày 25/11/2026, thay mốc dự kiến của
GDD 13.5; lập kế hoạch M0–M5 và chia lại phần triển khai giữa hai thành viên.
M0 setup 15/11, M1 core loop 17/11, M2 network/rules 19/11, M3 hazards/bots 21/11,
M4 freeze/playtest 23/11, M5 submission 25/11 (23:59). Phân công hệ thống theo
[`IMPLEMENTATION_PLAN_A02.md`](IMPLEMENTATION_PLAN_A02.md), mục Vai trò, và assignee trên GitHub:
Đình Duy phụ trách physics/presentation, hazard H01–H05/H07, sync, menu, L2/L3, build/README;
Minh Nhật phụ trách AI, Match/Rank/score/knockout, session/match events/disconnect, H06,
HUD/lobby/results/tutorial, L1/L4/L5 và hồ sơ nộp; Core/App làm chung.
Lý do: lịch A02 được chốt và cân lại tải triển khai. Nguồn: issue [#1](https://github.com/cornel05/squishy-bump/issues/1)
đã đóng, đủ ba tiêu chí, gồm cả hai cùng đọc và đồng ý; kế hoạch trong repo.
Mốc milestone là kế hoạch, không phải xác nhận đã đạt. · Scope: GDD 13.5, 15.3, App. D · Issue: #1

**D34 · 15/11/2026** · SB-02 and SB-03 implemented by Đình Duy during the shared M0 setup; Minh Nhật reviews.
Reason: one atomic, agent-driven repo bootstrap avoids a half-configured repo. · Scope: GDD 13.5, 15.3 · Issue: #3, #4

**D35 · 16/11/2026** · Client-side prediction and reconciliation (SB-22) cut from A02: a joined player sees their own fruit through the same 100 ms snapshot interpolation as the others. Reason: 9 days to the deadline, issue #20 was the first cut candidate, LAN latency is low. · Scope: GDD 10.4 · Issue: #81

**D36 · 16/11/2026** · Internet play through Unity Relay (SB-70, T16) cut from A02: LAN only, port 7777/UDP. Reason: 9 days left, GDD 10.2 already puts Relay after LAN, T16 is P1. · Scope: GDD 10.2, 10.6, 14.3 T16 · Issue: #82

**D37 · 16/11/2026** · Key rebinding screen (SB-72, T17) cut from A02: default keys of GDD 3.4; binding overrides are still saved and loaded (SB-51) so the screen can come later. Reason: 9 days left, T17 is P1. · Scope: GDD 3.1, 14.3 T17 · Issue: #83

## Đối chiếu issue `design-change` ngày 20/11/2026 (SB-62)

Tìm trên GitHub: `repo:cornel05/squishy-bump label:design-change`; kết quả #1, #81, #82, #83.
D34 là phân công setup được ghi sẵn tại main. Không tạo D-number mới cho việc bổ sung hồ sơ này.

| Quyết định | Issue / bằng chứng trong main | Tình trạng hồ sơ |
| --- | --- | --- |
| D33 | #1 đóng, đủ 3/3 tiêu chí; `docs/IMPLEMENTATION_PLAN_A02.md`, `docs/plan.md`, `AGENTS.md` | Khôi phục nội dung ở trên, thay chỗ giữ số trống. |
| D35 | #81; `docs/design-changelog.md`, README Known limits; `MatchClientView` dùng nội suy 100 ms | Đã áp dụng trong repo. Đình Duy đồng ý (body #81); Minh Nhật xác nhận ngày 20/11/2026 (báo qua Đình Duy). Cả hai đã đồng ý. |
| D36 | #82; manifest không có Relay; `docs/testing.md` ghi T16 cut; PR #84 đã merge | Đã ghi cắt A02. Body #82 vẫn chờ Minh Nhật xác nhận (D35, D37 đã xác nhận 20/11/2026; D36 chưa). Relay vẫn thuộc full scope GDD. |
| D37 | #83; README ghi chưa có UI đổi phím; T17 cut; PR #84 đã merge | Đã ghi cắt A02, vẫn lưu binding overrides. Minh Nhật xác nhận ngày 20/11/2026 (báo qua Đình Duy). |

Các mục chưa triển khai/kiểm chứng (L4/L5, Rank, LAN nhiều PC, playtest, tutorial, cutscene,
font Baloo 2/VI) là khoảng thiếu triển khai, không tự coi là quyết định cắt scope.
3D lobby và chiến thuật bot chưa bị cắt bởi các entry hiện có. Không ghi pass test hoặc
hoàn thành feature từ trạng thái issue/PR đơn thuần. Hồ sơ này cần đối chiếu tiếp khi main thay đổi.

**D38 · 23/11/2026** · Survival LAN giữ ít nhất hai người trước màn cuối do host chọn. Nếu đồng hạng cắt ngang ngưỡng loại, đấu lại cùng màn, roster đủ điều kiện, trái và seed. Quy tắc này áp dụng cả khi hòa hạng nhất ở màn cuối. · Scope: GDD 3.5, 3.6, 14.3 T18 · Issue: #106

**D39 · 23/11/2026** · 6 fruit fighters replaced by 6 animals (Bear, Pig, Cat, Penguin, Chick, Frog; same slots and classes) and the lobby becomes a claw machine; fighters stay upright, face movement and squash instead of rolling. GDD text update pending until the MVP works. Reason: team delivered new character and lobby art. · Scope: GDD 2, 6.2, 12 · Issue: #113

**D40 · 23/11/2026** · Lobby gets the team's console UI kit and LAN room options: capacity (2–6), private/public, password and a LAN room list. LAN only; Relay stays cut (D36). Reason: Team Creative delivered the lobby/Find Server mockups with these controls. · Scope: GDD 3.1, 3.5, 10.2, 11 · Issue: #115

**D41 · 29/11/2026** · Thân rương và thân cây cọ trên đảo L1 có collider. Khi H01 làm rụng một vành, collider của vật thể trên vành đó tắt cùng sàn. Tán lá, phao và nước vẫn là phần trang trí. · Phạm vi: GDD 7.1, 9.2.1, H01 · Nguồn: yêu cầu trực tiếp ngày 29/11/2026.

**D42 · 29/11/2026** · L1 thêm collider cho đá nhô trên đảo, căn phao theo mặt nước và thay hình ảnh rụng vành bằng nước tràn có viền bọt. Vành giữ nguyên vị trí, collider ngắt theo lịch H01 cũ và đợt cuối nhấn chìm mặt sàn. · Phạm vi: GDD 7.1, 9.2.1, H01 · Nguồn: yêu cầu trực tiếp ngày 29/11/2026.

**D43 · 29/11/2026** · H01 ẩn chướng ngại khi mép nước phủ qua và ẩn phần hình ảnh còn lại khi vành ngập hết. · Phạm vi: GDD 7.1, 9.2.1, H01 · Nguồn: góp ý trực tiếp ngày 29/11/2026.

**D44 · 29/11/2026** · Chướng ngại L1 hạ dần xuống dưới mặt nước khi mép tràn phủ qua rồi khuất. Sàn giữ nguyên vị trí và collider tắt ngay khi đợt tràn bắt đầu. · Phạm vi: GDD 7.1, 9.2.1, H01 · Nguồn: góp ý trực tiếp ngày 29/11/2026.

**D45 · 29/11/2026** · H01 báo trước bằng viền bọt, phủ cả vành đúng khi collider ngắt, sau đó quét sóng vào trong. Thân và tán cây chìm đồng bộ theo mép sóng. · Phạm vi: GDD 7.1, H01 · Nguồn: đề xuất được người dùng duyệt ngày 29/11/2026.

**D46 · 29/11/2026** · Khi sóng H01 chạm cây cọ, thân và tán xoay quanh gốc theo hướng sóng vào tâm đảo rồi chìm xuống cùng nhau. · Phạm vi: GDD 7.1, H01 · Nguồn: yêu cầu trực tiếp ngày 29/11/2026.

**D47 · 29/11/2026** · Căn bốn mesh cát L1 theo biên collider và mặt nước tràn. Mép cát trên các vành ở bán kính 12, 9, 6 và 3 m; chân thành cát không xòe sang vùng nước cạnh vành. · Phạm vi: GDD 7.1, 9.2.1, H01 · Nguồn: yêu cầu trực tiếp ngày 29/11/2026.

**D48 · 29/11/2026** · Nâng mặt nước nền sát mép cát L1 và thêm viền bọt nhấp nhô tại ranh giới cát–nước. Phao được nâng tương ứng với mực nước mới. · Phạm vi: GDD 7.1, 9.2.1, H01 · Nguồn: yêu cầu trực tiếp ngày 29/11/2026.

**D49 · 29/11/2026** · L1 cho nước phủ phía sau mép sóng và dời mực nước dâng cuối trận về sau khi sóng tới tâm. Thêm shader URP sinh gợn nước và phản sáng chuyển động tại L1. · Phạm vi: GDD 7.1, H01 · Nguồn: góp ý trực tiếp ngày 29/11/2026.

**D50 · 29/11/2026** · Nước L1 có dải màu nước nông ven cát, sóng nhỏ tiến vào bờ và bọt vỡ thành từng mảng. Ranh giới nước nông thu theo phần đảo còn khô. · Phạm vi: GDD 7.1, H01 · Nguồn: yêu cầu trực tiếp ngày 29/11/2026.

**D51 · 29/11/2026** · Thêm viền bể đồ chơi và hậu cảnh cửa hàng pastel cho L1. Thành bể, tường và kệ được dựng ngoài đảo và chỉ để hiển thị. · Phạm vi: GDD 9.2.1, 12 · Nguồn: hướng mỹ thuật được người dùng chọn ngày 29/11/2026.

**D52 · 30/11/2026** · Replace Wobble (`h`, `K(h)`, decay, overhead `×h`, dizzy cue, Most Wobble) with Elastic Squish-Charge (`< 0.15 s` Quick Dash vs `0.15–0.80 s` hold charge), velocity-scaled stun (`0.15–0.38 s`), pure-physics hazard rebalance (`185 N` air / `115 N·s` fire + `0.5 s` burning-patch hop / `60 N·s` obstacles), `105 s` Arena Overdrive on L2–L5, `140 s`/`150 s` Golden Centre Ring XZ-distance tie-breaker, Biggest Bump highlight, and updated Net/HUD/Audio/Tutorial/Bot AI (`UtilityTargeting` `c_t`, D3–D5 charge/interrupt, D5 center contest) per v1.5 spec. · Scope: GDD 3.6, 4.4, 6.1–6.5, 7.1–7.5, 10.4, 14.3, PF03/PF05/PF06, H02–H07, App. A · Issue: #137

**D53 · 30/11/2026** · Streamline v1.5 Squish-Charge (`D52`) to single-press Newtonian Dash (`2.5 s` cooldown, `0.35 s` window, 5-arg `InputCommand`, 35-byte `FighterSnapshot`, 13 SFX), restore rolling fighter movement (`upright = false` in `PresentationProfile.asset` & `AnimalSwap.cs`, superseding upright pose in `D39`), and apply interim playtest tuning (`dashImpulse = 50 N·s`, `dashBonus = 1.0`, `restitution = 1.0`). NOTE: Dash/Push tuning and discarding the Elastic Charging Logic (Squish-Charge) are not finalized and will be modified further in the near future. · Scope: GDD 6.1–6.3, 10.4, 12, 14.3, PF03, PF06, App. A · Issue: #140

**D59 · 01/12/2026** · Map 3 chỉ chơi trên đĩa xám nổi, cùng bán kính 12 m với bãi cát Map 1. Lòng xám trũng và vỏ đỏ là vùng rơi. Dời spawn theo tỷ lệ mới và đặt bốn pháo ngoài sàn ở bán kính 13,2 m. · Phạm vi: GDD 7.3, 9.2.3, H04, H05 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D60 · 01/12/2026** · Gắn họng pháo khí và pháo lửa vào miệng bốn cá đồ chơi ở vành đỏ Map 3. Chỉnh vùng quét và tầm bắn theo vị trí mới để luồng khí và đạn đều hướng vào đĩa nổi. · Phạm vi: GDD 7.3, 9.2.3, H04, H05, Phụ lục C · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D61 · 01/12/2026** · Tăng bán kính vòng cảnh báo và vùng nổ pháo lửa Map 3 từ 3 m lên 4,5 m. Tâm nổ trùng điểm đã báo. · Phạm vi: GDD 7.3, 9.2.3, H05 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D62 · 01/12/2026** · Dùng vòng cảnh báo điểm rơi làm hiệu ứng nổ đỏ Map 3. Đạn lớn dần đến đường kính 8,1 m khi bay, bằng 90% đường kính vòng. · Phạm vi: GDD 7.3, 9.2.3, H05 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D63 · 01/12/2026** · Vệt cháy Map 3 dùng cùng bán kính 4,5 m với vòng cảnh báo và vùng nổ. Hình hiển thị, tác động Wobble và vùng nguy hiểm cho bot đều dùng bán kính này. · Phạm vi: GDD 7.3, 9.2.3, H05 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D64 · 01/12/2026** · Giảm bán kính vòng cảnh báo, vùng nổ và vệt cháy Map 3 từ 4,5 m xuống 4 m. Đường kính viên đạn đạt 7,2 m, bằng 90% đường kính vòng. · Phạm vi: GDD 7.3, 9.2.3, H05 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D65 · 01/12/2026** · Mở góc phễu pháo khí Map 3 từ 30° lên 48°. Cảnh báo màu vàng, khi đẩy vùng chuyển xanh nhạt và có vệt gió từ miệng cá. · Phạm vi: GDD 7.3, 9.2.3, H04 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D66 · 01/12/2026** · Tăng tầm cơ sở phễu khí Map 3 từ 10 m lên 16 m kể từ mép gần nhất. Hình phễu, vệt gió và vùng đẩy dùng chung tầm mới. · Phạm vi: GDD 7.3, H04 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D67 · 01/12/2026** · Tăng lực cơ sở phễu khí Map 3 từ 150 N lên 300 N và thu góc mở từ 48° về 30°. Tầm cơ sở vẫn là 16 m. · Phạm vi: GDD 7.3, 9.2.3, H04 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D68 · 01/12/2026** · Pháo Map 3 bắn phát đầu ở giây 4 rồi bắn luân phiên mỗi 2 giây, tức mỗi khẩu lặp sau 8 giây. · Phạm vi: GDD 7.3, 9.2.3, H04, H05 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D69 · 01/12/2026** · Giãn khoảng cách giữa các phát pháo Map 3 từ 2 giây lên 4 giây. Phát đầu vẫn ở giây 4 và mỗi khẩu lặp sau 16 giây. · Phạm vi: GDD 7.3, 9.2.3, H04, H05 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D70 · 01/12/2026** · Phễu Map 3 chọn ngẫu nhiên một trong bốn miệng cá theo seed trận, tránh lặp ngay và ngắm qua tâm đĩa. Giữ lịch đạn lửa và phễu xen kẽ mỗi 4 giây. · Phạm vi: GDD 7.3, 9.2.3, H04 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D71 · 01/12/2026** · Tăng tầm phễu Map 3 từ 16 m lên 20 m tính từ mép gần pháo và lực cơ sở từ 300 N lên 450 N. · Phạm vi: GDD 7.3, H04 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D72 · 01/12/2026** · Thêm texture cháy xém CC0 lên vệt cháy pháo lửa Map 3. Mép vùng tác động vẫn hiện bằng lớp đỏ cam. · Phạm vi: GDD 7.3, Phụ lục C, H05 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D73 · 01/12/2026** · Gỡ texture cháy xém của D72, khôi phục vệt cháy đỏ cam bán kính 4 m trong Map 3. · Phạm vi: GDD 7.3, Phụ lục C, H05 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D74 · 01/12/2026** · Tăng xung lực nổ pháo lửa Map 3 lên 135 N·s cố định trong bán kính 4 m, không phụ thuộc khoảng cách hay Wobble. · Phạm vi: GDD 7.3, H05 · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D75 · 01/12/2026** · Đặt sân băng và làng Giáng sinh Map 4 trong quả cầu kính có đế gỗ và tuyết rơi. Thu mặt nước trang trí vào trong vỏ cầu. Hậu cảnh cửa hàng chờ duyệt quả cầu. · Phạm vi: GDD 9.2.4, Phụ lục C · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D76 · 01/12/2026** · Làm tuyết rơi rõ hơn bên trong quả cầu Map 4 và thêm lớp mờ cùng hạt tuyết bám phần dưới vỏ kính. · Phạm vi: GDD 9.2.4, Phụ lục C · Nguồn: yêu cầu trực tiếp ngày 01/12/2026.

**D77 · 02/12/2026** · Sau khi duyệt quả cầu Map 4, thêm khu trưng bày mùa đông quanh quả cầu gồm bàn gỗ, hộp quà, tường xanh xám, cửa sổ và dây đèn. Toàn bộ hậu cảnh chỉ dùng để hiển thị. · Phạm vi: GDD 9.2.4, Phụ lục C · Nguồn: duyệt trực tiếp ngày 02/12/2026.

**D78 · 02/12/2026** · Thêm cây thông Noel ngoài quả cầu Map 4, dây lá thông và quả châu quanh tường, cùng vòng nguyệt quế treo trước cửa kính. · Phạm vi: GDD 9.2.4, Phụ lục C · Nguồn: yêu cầu trực tiếp ngày 02/12/2026.

**D79 · 02/12/2026** · Tăng bề ngang cây thông Noel Map 4 thêm 16%. Ngọn cây cách trần khoảng 10% chiều cao phòng. · Phạm vi: GDD 9.2.4 · Nguồn: yêu cầu trực tiếp ngày 02/12/2026.

**D80 · 03/12/2026** · Cân bằng theo hạng cân. Heavy nhận 65 N·s khi phóng dash. Hệ số tác động dash Heavy/Vừa/Nhẹ là 1,18/1,10/1,08. Hệ số push thường là 1,12/1,08/1,22. Với chung tốc độ tiếp cận và mục tiêu, Light vẫn truyền ít xung lực hơn Heavy và Normal. · Phạm vi: GDD 6.1–6.3, PF03, PF06 · Issue: #140.

**D81 · 04/12/2026** · Tăng xung lực tự phóng dash Heavy từ 65 lên 80 N·s để quãng lao dễ nhận ra trên cát Map 1. Thêm tùy chọn test `-level 1 -tutorial` để phát lại bài tập một lần mà không đổi cờ đã hoàn tất hoặc bỏ qua trong save. · Phạm vi: GDD 6.1, 9.3, PF03 · Issue: #140.

**D82 · 04/12/2026** · Đưa thẻ hạng cân ở bước 4 tutorial vào popup giữa màn hình, làm tối nền và giữ hai nút trong khung tự giãn. Trạng thái dash chỉ hiện ở bước tập dash. · Phạm vi: GDD 9.3, SB-50 · Nguồn: duyệt trực tiếp ngày 04/12/2026.

**D83 · 04/12/2026** · Heavy tự phóng 60 N·s khi bấm nhanh hoặc tối đa 80 N·s sau 0,8 giây tụ lực. Thả Shift để phóng. Hệ số va chạm Heavy tăng từ 1,18 lên 1,30 theo mức tụ. Normal và Light bấm để dash tức thời. Tụ lực hiển thị trên HUD và tutorial, đồng bộ host qua gói snapshot thêm một byte. · Phạm vi: GDD 6.1–6.3, 9.3, 10.4, PF03, PF06 · Issue: #140.

**D84 · 04/12/2026** · Heavy khóa input di chuyển khi tụ dash, vẫn bị choáng ngắt tụ. Dash tụ đầy từ đứng yên đi khoảng 2 m trên cát Map 1, truyền xung lực 200 N·s khi húc trúng. · Phạm vi: GDD 6.1–6.3, 9.3, PF03 · Issue: #140.

**D85 · 04/12/2026** · Heavy chỉ phóng khi tụ đầy rồi nhả Shift. Dash di chuyển đúng 4 m trong pha phóng trên đường trống và không để lại quãng trượt do dash. Cú húc truyền 200 N·s. Bot Heavy dùng cùng thời gian tụ và kiểm tra đường phóng. · Phạm vi: GDD 6.1–6.3, 9.3, PF03 · Issue: #140.

**D86 · 04/12/2026** · Heavy tụ đầy sau 1 giây và phóng 3,5 m trong 0,35 giây khi nhả Shift trên đường trống. · Phạm vi: GDD 6.1, PF03 · Issue: #140.

**D87 · 04/12/2026** · Hồi chiêu dash tính từ lúc phóng. Heavy 4 giây, Normal 2,5 giây, Light 1,5 giây. · Phạm vi: GDD 6.1, PF03 · Issue: #140.

**D88 · 04/12/2026** · Light trữ hai lượt dash và hồi lần lượt mỗi 1,5 giây. Cú dash kế tiếp trúng cùng mục tiêu nhận hệ số x2 so với lực cơ sở của cú đó. Dash hụt hoặc đổi mục tiêu ngắt chuỗi. Snapshot LAN bổ sung số lượt dash còn lại. · Phạm vi: GDD 6.1–6.3, 10.4, PF03 · Issue: #140.

**D89 · 04/12/2026** · Light có một lượt dash, hồi chiêu 1,5 giây. Cú kế tiếp trúng cùng mục tiêu vẫn nhận hệ số x2. · Phạm vi: GDD 6.1–6.3, PF03 · Issue: #140.

**D90 · 04/12/2026** · Buff x2 của Light hết hạn sau 4 giây tính từ cú dash trúng trước. · Phạm vi: GDD 6.3, PF03 · Issue: #140.

**D91 · 04/12/2026** · Normal có thể bẻ hướng dash một lần bằng input di chuyển, tối đa 30° trong 0,15 giây đầu khi còn chạm sàn. Giữ lực, thời lượng và hồi chiêu. · Phạm vi: GDD 6.2, PF03 · Issue: #140.

**D92 · 05/12/2026** · Cú dash combo của Light dùng khối lượng Normal để tính xung lực, vận tốc văng ban đầu và thời gian choáng của mục tiêu. · Phạm vi: GDD 6.3, PF06 · Issue: #140.

**D93 · 05/12/2026** · Giảm xung lực cú húc Heavy khi tụ đầy từ 200 xuống 175 N·s. · Phạm vi: GDD 6.1, 6.3, PF03 · Issue: #140.

**D94 · 05/12/2026** · Gỡ bẻ góc của Normal. Dash dùng hướng lúc phóng và lực bám thông thường trong pha di chuyển. · Phạm vi: GDD 6.2, PF03 · Issue: #140.

**D95 · 05/12/2026** · Dash Normal húc trúng đối thủ đang dash hoặc tụ sẽ ngắt chiêu và áp xung lực ×1,5. Hai Normal dash đối đầu cùng phản công. Dash đã phóng tiếp tục hồi chiêu. · Phạm vi: GDD 6.3, PF03 · Issue: #140.

**D96 · 05/12/2026** · Normal báo dash trên đầu trong 0,2 giây rồi phóng 2 m trong 0,35 giây. Host đồng bộ trạng thái báo trước qua cờ snapshot để người chơi LAN nhìn thấy. · Phạm vi: GDD 6.1–6.3, 10.4, PF03 · Issue: #140.

**D97 · 05/12/2026** · Thay phản công ngắt dash của Normal bằng Repay. Lần dash tiếp theo dùng ×1,5 xung lực đã nhận nếu trúng người đã dash mình, hoặc ×1 nếu trúng người khác. Xung lực được áp vào va chạm đầu tiên của cú dash. · Phạm vi: GDD 6.3, PF03 · Issue: #140.

**D98 · 05/12/2026** · Thời gian phóng tính theo tốc độ và quãng dash. Heavy nhả trước khi tụ đầy dash 1 m, tụ đầy dash 3,5 m. Normal dash 2 m, Light dash 2,2 m. · Phạm vi: GDD 6.1–6.2, PF03 · Issue: #140.

**D99 · 05/12/2026** · Bỏ dấu DASH! trên đầu Normal và cờ đồng bộ dấu qua LAN. Normal vẫn chuẩn bị 0,2 giây trước khi phóng. · Phạm vi: GDD 6.1, 10.4, PF03 · Issue: #140.

**D100 · 05/12/2026** · Pha dash kết thúc theo quãng đường Rigidbody đã đi. Dash có thể dừng sớm nếu bị chặn hoặc choáng. · Phạm vi: GDD 6.2, PF03 · Issue: #140.

**D101 · 05/12/2026** · Tăng hệ số push thường Normal từ ×1,08 lên ×1,15. · Phạm vi: GDD 6.1, 6.3 · Issue: #140.

**D102 · 05/12/2026** · Chuyển tutorial Singleplayer ra sau cutscene và trước chọn nhân vật. Sáu bài lần lượt là di chuyển, nhảy, đẩy, dash Light, Heavy và Normal. · Phạm vi: GDD 3.7, 9.3 · Issue: #140.

**D103 · 05/12/2026** · Ba bài dash tutorial dùng Penguin đứng yên làm mục tiêu. Qua bài sau khi dash húc trúng và kết thúc pha phóng. Bài Heavy yêu cầu tụ đầy. · Phạm vi: GDD 9.3 · Issue: #140.

**D104 · 05/12/2026** · Bài Light đếm ngược 4 giây kể từ cú trúng đầu và yêu cầu húc lại Penguin trong cửa sổ combo. Bài Normal cho Penguin dash trúng Cat trước rồi hướng dẫn dùng Repay trả đòn. · Phạm vi: GDD 9.3 · Issue: #140.

**D105 · 05/12/2026** · Map 2 miễn đẩy (vật cản và quả khác) 2,5 giây sau GO và sau mỗi lần hồi sinh, để không bị hất khỏi sàn ngay khi xuất hiện. · Phạm vi: GDD 3.6, 7.2 · Nguồn: phản hồi playtest ngày 05/12/2026.

**D106 · 05/12/2026** · Map 5 thêm một khung gạch ngoài (13×12), bán kính đấu trường 14,5 m, cannon Peashooter cao 3 m đứng trên trụ sát mép bàn. · Phạm vi: GDD 7.3, 7.4, 9.2.5 · Nguồn: phản hồi playtest ngày 05/12/2026.

**D107 · 05/12/2026** · Playtest vòng 6: intro mở đầu từ trên cao thấy trọn map; cầu lửa model hiển thị 3,2 m (vùng nổ giữ 2,5 m); gió pháo cá thổi hết chiều dài ring; L3 có nước và L1/L3/L4 văng nước khi rơi (chỉ trình diễn); lấy toàn bộ vật lý của PR #145, bỏ hệ số vật lý theo level và theo hạng riêng của nhánh thử. · Phạm vi: GDD 6.1, 7.3, 9.2, 12 · Nguồn: phản hồi playtest ngày 05/12/2026.

**D108 · 06/12/2026** · Nhánh chung giữ cơ chế dash và tutorial 6 bước của PR #145 nhưng nhân thêm hệ số theo màn của ta: lực va chạm (`physicsForceScale`), tốc độ chạy (`moveSpeedScale`) và lực dash trúng (`dashHitScale`) cho L1–L4. Hệ số chỉ đổi tốc độ phóng và xung lực, không đổi quãng dash cố định; tutorial L1 áp cùng hệ số. · Phạm vi: GDD 6.1, 6.3, 9.3 · Nguồn: yêu cầu trực tiếp ngày 06/12/2026.

**D109 · 07/12/2026** · Heavy dash tăng dần theo thời gian giữ Shift: quãng, tốc độ và xung lực húc nội suy tuyến tính từ mức thả nhanh (1 m) tới mức tụ đầy sau 1 giây (3,5 m, 175 N·s). Thay hai mức rời rạc của D98. · Phạm vi: GDD 6.1–6.3, PF03 · Nguồn: phản hồi playtest ngày 07/12/2026.

**D110 · 07/12/2026** · Map 2 miễn đẩy sau GO và sau mỗi lần hồi sinh giảm từ 2,5 giây (D105) xuống 1,5 giây. · Phạm vi: GDD 3.6, 7.2 · Nguồn: phản hồi playtest ngày 07/12/2026.

**D111 · 08/12/2026** · Bot bậc D3–D5 chỉ bắt đầu húc khi mục tiêu trong khoảng `min(3,5 m, quãng dash cố định + 2 × bán kính)` lấy từ ClassProfile: Normal 3,0 m, Light 3,1 m, Heavy giữ 3,5 m; D1–D2 giữ 3,5 m (A.2). Lý do: dash của SB-85 (D96, D98) đi quãng cố định (Normal 2 m, Light 2,2 m) nên cú húc từ 3,5 m không tới đích và AI-3/AI-4 fail. · Phạm vi: GDD Phụ lục A.2, A.7 · Issue: #155

**D112 · 08/12/2026** · Map 1 chuyển sang sân vườn có cỏ và hàng rào, giữ hồ chữ nhật rộng 43,6 m và rút chiều dài xuống 54 m. Có 10 phao trang trí từ đầu trận. Cây dừa ngả theo hướng riêng và chìm trong khoảng 2,4 giây. · Phạm vi: GDD 9.2.1 · Nguồn: yêu cầu trực tiếp ngày 08/12/2026.

**D113 · 08/12/2026** · Thêm sàn lát đá, bậc ra vườn, bồn cây và ghế nghỉ có dù quanh hồ Map 1 để tạo bối cảnh sân sau nhà. · Phạm vi: GDD 9.2.1 · Nguồn: yêu cầu trực tiếp ngày 08/12/2026.

**D114 · 08/12/2026** · Bỏ sàn lát và bậc quanh hồ Map 1. Hồ nằm trực tiếp trong thảm cỏ cùng ghế nghỉ, dù và bồn cây ven hàng rào. · Phạm vi: GDD 9.2.1 · Nguồn: yêu cầu trực tiếp ngày 08/12/2026.

**D115 · 08/12/2026** · Nâng bãi cỏ ngoài hồ Map 1 lên sát chân viền xám để che phần thành xanh. Giữ kích thước hồ, cao độ sân và mực nước. · Phạm vi: GDD 9.2.1 · Nguồn: yêu cầu trực tiếp ngày 08/12/2026.

**D116 · 08/12/2026** · Thêm shader cỏ với chi tiết theo tọa độ thế giới, nền gợn nhẹ và cụm cỏ thấp gần bồn cây Map 1. · Phạm vi: GDD 9.2.1 · Nguồn: yêu cầu trực tiếp ngày 08/12/2026.

**D117 · 08/12/2026** · Map 1 có skybox riêng với texture mây và mặt trời, nền cỏ xa hòa dần vào chân trời. · Phạm vi: GDD 9.2.1 · Nguồn: yêu cầu trực tiếp ngày 08/12/2026.

**D118 · 08/12/2026** · Màn hình kết quả cuối phiên (WINNER) theo thiết kế của nhóm: chỉ hiện top 3 (model 3D, tên, SCORE), nút NEXT đưa về lobby để chơi ván mới thay vì về main menu; ở LAN chỉ host có NEXT, client đi theo host. · Phạm vi: GDD 11.2 (Session result) · Nguồn: issue SB-91 #159

**D119 · 08/12/2026** · Màn hình điểm mỗi round là một trang toàn màn hình theo thiết kế (bỏ bảng góc phải của Single Player và dòng Biggest Bump của D52; không đi lại được sau khi có kết quả). Thêm nút Home trong trận; khi đang chơi bấm Esc để mở menu pause (chuột đang khoá theo camera), Home cũng mở menu này. · Phạm vi: GDD 3.4, 11 · Issue: #160

**D120 · 08/12/2026** · Âm thanh khác GDD 12.7: nhạc synth 3xBlast (BGM-2) thay phong cách hộp nhạc, vòng lặp ngắn theo bản gốc (9–23 s; WINNER 87 s), menu và lobby chung bài, 10 giây cuối là tiếng tick thay lớp trống, rơi khỏi sàn là tiếng nước, còi L2 là chuông, jingle thắng 8-bit khoảng 1,1 s. Chỉ trình diễn. · Phạm vi: GDD 12.7 · Issue: #164

**D121 · 17/12/2026** · Ghi bù thay đổi của SB-85 (PR #146): xung lực hộp/vật cản H03 và H07 là 48 N·s (`obstacleImpulse`), thay mức 60 N·s của D52. Đồng thời `FighterSnapshot` hiện 37 byte, không còn 35 byte như D53. · Phạm vi: GDD 7.2, 10.4, H03, H07 · Issue: #137, #140

**D122 · 22/12/2026** · Sàn sụp kiểu H01 được thêm cho L3 (GDD: không co sàn, chỉ L1 rụng vành); L2, L4 và L5 không rụng vành: L2 giữ bàn xoay, hộp H07 và khối đẩy H03 như GDD, L4 và L5 chỉ còn ô băng sụp. L3: mỗi vành rộng 1/4 bán kính đấu trường như L1, rụng ở 60, 90 và 120 s (còn 25%: 3 m, rộng hơn vòng vàng 2,5 m); giới hạn 150 s không đổi. Pháo L3 im hẳn từ lần rụng 90 s đến hết trận (không bắn, không báo trước; phát bắn chỉ được khoá nếu kết thúc trọn trước 90 s). Hồi sinh Rank trên L2–L5 (đổi so với LD13): nếu mọi điểm trên sàn đều nằm trong vùng nguy hiểm thì vẫn hồi sinh đúng giờ tại điểm ít bị đe doạ nhất (bất tử hồi sinh che), không chờ; vẫn không đặt lên vành đã rụng hoặc sắp rụng; L1 giữ nguyên. Giá trị ở `LevelDefinition.crumbleSeconds`. · Phạm vi: GDD 3.6, 6.1, 7, H01, LD13 · Issue: #193, #192

**D123 · 21/12/2026** · Người đang giữ lượt Light ×2 hoặc Normal Repay ×1,5 thấy một vòng dưới chân đối thủ được đánh dấu (Light: cam #ffa51f, cạn dần trong 4 giây; Repay: xanh #27e3ff đầy, thêm vòng đứt xoay, không đếm giờ). Đối thủ bị loại khỏi sân thì chuỗi Light kết thúc và Repay mất phần ×1,5 với người đó (lượt đã lưu vẫn dùng được ×1). `FighterSnapshot` thêm mục tiêu đánh dấu và số tick còn lại, từ 37 thành 41 byte. · Phạm vi: GDD 6.3, 10.4, PF03 · Nguồn: yêu cầu trực tiếp ngày 21/12/2026. · Issue: #194, #191

**D124 · 22/12/2026** · Bỏ nút chọn luật Rank/Survival ở màn Start; luật chỉ chọn tại bàn điều khiển trong lobby 3D (Single và LAN), mặc định theo lần chọn đã lưu (ban đầu Survival). GDD 11 ghi "Rule select" ở main menu. Lý do: một chỗ chọn duy nhất, tránh trùng với lobby. Bảng hạng góc phải trong trận thêm "(YOU)" ở hàng người chơi cục bộ và co theo nội dung. · Issue: #199

**D125 · 22/12/2026** · Chaos Core (L5) bỏ vật lý băng: ô hex dùng ma sát sàn thường μ = 0,6 (GDD 7.5 và 6.1: μ_ice = 0,3 cho Frost Ring và Chaos Core); L4 giữ nguyên. Sân L5 rộng hơn: thêm một vòng gạch thứ hai (150 → 204 viên), lưới hex 7 → 9 vành (169 → 271 ô, ô không có gạch là lỗ vĩnh viễn), bán kính đấu trường 14,5 → 17 m, lưới bot 26 → 36 m. L4 và L5 không rụng vành, chỉ rụng từng ô (ghi rõ lại D122, có test). Lý do: yêu cầu chơi thử. Phạm vi: L5, H06, AI-2. · Issue: #199

**D126 · 22/12/2026** · Dash Normal hết khựng: trong 0,2 giây chuẩn bị (D99) quả vẫn chạy theo input thay vì phanh lại; hướng dash vẫn khoá lúc bấm. `dashLaunchScale` Normal 1,0 → 1,2 (dash 6 m/s, bằng tốc độ chạy, trước là 5 m/s; quãng vẫn 2 m, còn khoảng 0,33 giây). Hệ quả: cú dash Normal chạm mạnh hơn do nhanh hơn 1 m/s. · Phạm vi: GDD 6.1, 6.2, PF03 · Nguồn: yêu cầu chơi thử. · Issue: #199

**D127 · 22/12/2026** · Phao trang trí L1 (D112) trôi theo host: host gửi vị trí qua gói `SB.Floats` (unreliable, 30 Hz), client đi theo thay vì tự sinh đường trôi riêng; nhấp nhô vẫn cục bộ. Phao không có va chạm với người chơi. · Phạm vi: GDD 9.2.1, 10.4 · Nguồn: yêu cầu chơi thử. · Issue: #199

**D128 · 22/12/2026** · Hết dash, Light và Normal phanh còn 45% tốc độ chạy theo hướng dash (`dashExitSpeedScale`), Heavy giữ nguyên. Lực va thường của Normal (`pushImpactScale`) 1,15 → 1,05. · Phạm vi: GDD 6.1, 6.2, PF03 · Nguồn: yêu cầu chơi thử. · Issue: #199

**D129 · 22/12/2026** · Heavy bỏ dash. Đòn đánh thường Heavy mạnh hơn và cộng dồn: mỗi lần va thường trúng cùng một đối thủ trong 4 giây kể từ lần trúng trước thì +5% lực, tối đa +30%; đổi đối thủ hoặc quá 4 giây thì reset; không có vòng đánh dấu như Light và Normal. Lý do: gom cơ chế dash về Light (dash tụ lực) và Normal, Heavy chuyển sang tăng dần khi bám một mục tiêu. · Phạm vi: GDD 6.1, 6.2, 6.3, PF03 · Nguồn: yêu cầu chơi thử. · Issue: #198

**D130 · 22/12/2026** · L2 (Moving Ground) cũng rụng vành H01, đảo lại câu "L2 không rụng vành" của D122: dùng chung cơ chế L3 (`ArenaCrumble`, mỗi vành rộng 1/4 bán kính, rụng ở 60, 90 và 120 s trong `L2.asset`, cảnh báo 3 s như thường lệ). Khối đẩy H03 (ụ ở x = ±9,5 m, ngoài mép sàn 6,5 m) không được còn đang trượt trên sàn khi vành đầu rụng: lượt chạy chỉ được khởi hành nếu kết thúc trước giây 60, nên khoảng 53 s về sau chúng đứng yên ở ụ ngoài vành rồi rơi cùng lần rụng 60 s. Ba hộp H07 nằm trên vành ngoài nên rơi cùng vành đó ở 60 s (hộp và mũi tên bàn xoay biến mất cùng vành chứa chúng); bàn xoay vẫn quay và còn lại phần giữa đến hết trận. Bot dùng cảnh báo vành rụng sẵn có (`RingDrop` annulus) và lưới điều hướng raycast, nên tránh vành đang rụng. L3: pháo vẫn im từ lần rụng 90 s (D122), không đổi. Phạm vi: GDD 7.1 (H01), 7.2 (H03, H07), LV02 · Nguồn: yêu cầu chơi thử. · Issue: #199

**D131 · 22/12/2026** · Dash của Light và Normal đổi chỗ cơ chế. Light lấy dash tụ lực của Heavy cũ: giữ Shift để tụ 0,6 s, thả để lao; quãng 2,2 m (thả ngay) đến 4,5 m (tụ đầy), tốc độ lao từ 1,6 × 50/7 ≈ 11,4 m/s đến 14 m/s, xung lực va từ mức dash thường đến 100 N·s (nhân ×2 trong cửa sổ 4 s của combo Light như cũ), hồi 2,0 s (trước 1,5 s). Normal lấy dash nhanh của Light cũ, dài hơn: bấm là lao ngay, bỏ windup 0,2 s, quãng 3,2 m (trước 2 m), tốc độ lao 10 m/s (`dashLaunchScale` 2, trước 1,2 ≈ 6 m/s bằng đúng tốc độ chạy nên cảm giác khựng), hồi 2,5 s, giữ Repay ×1,5. Đã bấm (Normal) hoặc đã thả (Light) thì dash chạy đủ quãng, thả phím không dừng. Sửa lỗi "bấm dash mà không dash": lần bấm giờ được nhớ trong cửa sổ đệm 0,1 s (`stunInputBufferSeconds`) cho mọi lớp, nên bấm sát lúc hết hồi chiêu, hết choáng hoặc vừa chạm đất vẫn ăn; lần tụ lực đã bắt đầu không bị hủy khi mất tiếp xúc đất lúc thả (chỉ choáng hoặc nhảy mới hủy), và Light vẫn tụ + lao được trên không một lần mỗi lần rời đất như dash nhanh cũ. Bot: Light giữ phím đúng thời gian tụ rồi thả, kiểm tra mép theo quãng tụ đầy; Normal kiểm tra mép 3,2 m. Phạm vi: GDD 6.1 (bảng dash), 6.2, PF03, D111, D124-D128 · Nguồn: yêu cầu chơi thử. · Issue: #199

**D132 · 22/12/2026** · Triển khai D129 cho Heavy: `ClassProfile.hasDash = false` (Shift không làm gì, HUD ẩn thanh dash, bot không bao giờ dash, bài tập dash Heavy của tutorial bị bỏ qua: Light sang thẳng Normal), `pushImpactScale` 1,12 → 1,23 (+10%), cộng dồn đòn thường qua `pushStackStep` 0,05, `pushStackMax` 0,3 và `pushStackWindowSeconds` 4 (đều trên `ClassProfile`). Chuỗi chỉ tính đòn thường đạt ngưỡng hit lên đúng một đối thủ; đổi đối thủ, quá 4 s, hoặc một bên bị loại, hồi sinh hoặc rời trận thì về 0. Heavy không có vòng đánh dấu. Bot Heavy lao thẳng vào mục tiêu và giữ mục tiêu để chuỗi cộng dồn. Phạm vi: GDD 6.1, 6.2, 6.3, PF03 · Nguồn: yêu cầu chơi thử. · Issue: #198 (D129)

**D133 · 22/12/2026** · L4 (Frost Ring) và L5 (Chaos Core) cũng rụng vành H01, đảo lại câu "L4 và L5 không rụng vành" của D122 và D125: cùng nhịp 60, 90, 120 s (`crumbleSeconds`), mỗi vành rộng 1/4 bán kính đấu trường, cảnh báo 3 s như L3, còn lại 25% ở giữa. Vì sàn là ô hex/gạch chứ không phải một mặt phẳng nên không cắt mesh: mỗi ô thuộc vành chứa tâm ô (ô ngoài bán kính thuộc vành ngoài cùng; ô gần tâm không bao giờ rụng) và rơi vĩnh viễn như một ô đã rụng, từ ngoài vào trong nên phần còn lại luôn liền một mảnh. Luật "số ô đặc tối thiểu" co theo tỉ lệ ô còn lại để ô băng/gạch vẫn tiếp tục sụp trên sàn đã nhỏ lại. Vòng viền cảnh báo, bot (vùng nguy hiểm vành rụng), vùng hồi sinh dùng chung đường của L3. · Phạm vi: GDD 7.1, 7.5, LV04, LV05 · Nguồn: yêu cầu chơi thử. · Issue: #199

**D134 · 22/12/2026** · Sân L5 to hơn và lồi lõm: viền không còn là hình vuông có góc mà là đường lượn `16 + 2,5·cos(8θ)` m quanh tâm (8 múi, bán kính viền từ 13,5 đến 18,5 m); gạch khung được thêm đến đường này, gạch gốc giữ nguyên. Lưới hex nhân tạo 9 → 12 vành (271 → 469 ô, ô không có gạch vẫn là lỗ vĩnh viễn), bán kính đấu trường 17 → 19,5 m (vòng rụng L5 tính theo bán kính này), lưới bot tối đa 36 → 44 m (`DangerMap.MaximumSide`). Pháo đặt theo mép lồi lõm thật trên trục tây-đông. Lý do: yêu cầu chơi thử (sân lớn hơn, không còn là hình vuông). · Phạm vi: L5, H06, AI-2. · Issue: #199

**D135 · 22/12/2026** · Bot Normal từ D3 trở lên đánh trả (counter-punch): dash Normal không còn windup nên không né được, nên bot D3+ theo dõi lần dash gần nhất của đối thủ đã thấy (hồi 2,5 s), đứng ngoài tầm dash (3,5 m + 0,5 m + tốc độ tối đa × độ trễ phản ứng) khi dash của đối thủ còn sẵn, và chỉ tấn công khi đối thủ đã dùng dash hoặc sau thời gian kiên nhẫn (3 s × (1 + 0,5 × (bậc − 3)) × ngẫu nhiên 0,5–1,5, theo seed). Hướng đón đầu mục tiêu bị chặn bởi thời gian dash tới nơi (tụ lực + windup + quãng/tốc độ), và D5 không dash qua cảnh báo hazard đã biết. Phạm vi: GDD Phụ lục A (A.2, A.5), AI-2 · Nguồn: kiểm định AI4/AI6 sau D131. · Issue: #199

**D136 · 22/12/2026** · L5: lấp hết các ô trống có sẵn trong model gốc ở phía trong viền (sửa D134 "gạch gốc giữ nguyên" với các hố nhỏ), nên lúc bắt đầu sàn liền; lỗ chỉ còn do ô rụng. Pháo L5 im hẳn từ lần rụng 90 s đến hết trận, giống L3 (D122). · Phạm vi: GDD 7.4, 7.5, LV05 · Nguồn: yêu cầu chơi thử. · Issue: #199

**D137 · 22/12/2026** · Bot sau dash mới (D131), thay phần đứng chờ (counter-punch) của D135, vì nó làm D5 thua D1. Tầm bắt đầu dash theo bậc (`chargeRangeMeters`): D1–D2 3,5 m như A.2, D3 3,75, D4 4,0, D5 4,2 m, không vượt tầm với thật của dash. Bot Normal D3+ không có mục tiêu vẫn nhận đối thủ ở gần còn dash làm mục tiêu. D1 quyết định 5 Hz (A.5: 4 Hz) và nhiễu ngắm σ 30° (A.5: 25°): 4 Hz quá thưa so với dash 10 m/s nên D2 thắng D1 khoảng 82%. D4–D5 tính hộp cản L2 rộng thêm 1,5 lần bán kính thân trên lưới nguy hiểm, để đường đi không quệt hộp. · Phạm vi: GDD Phụ lục A (A.2, A.4, A.5), AI-3, AI-4, AI-6 · Nguồn: kiểm định AI3/AI4/AI6. · Issue: #199

**D138 · 22/12/2026** · Dash của Normal và Light chỉnh lại sau lần chơi thử. (1) Normal không còn bị cắt tốc độ ở tick cuối dash (`dashExitSpeedScale` 0,45): nó phanh dần trong `dashBrakeSeconds` 0,24 s, trượt thêm khoảng 1,2 m trên sàn thường (đi tiếp về hướng bấm, không về 0 ngay); choáng, nhảy, rơi hoặc dash mới ngắt phanh; Light giữ cách kết thúc cũ. (2) Đổi chỗ chiêu phụ: Light mất chiêu "dash lại cùng mục tiêu trong 4 s đánh mạnh hơn" (`repeatDashImpactScale` 1), Normal có chiêu đó với hệ số 1,4 (`repeatDashImpactScale`, cửa sổ 4 s) và vẫn có Repay ×1,5; hai chiêu không nhân nhau, lấy giá trị lớn hơn. Bỏ ghi đè khối lượng Light của `BalanceProfile.repeatDashTargetClass` (không còn lý do). Vòng đánh dấu dưới đối thủ hiện đếm ngược 4 s của Normal, chỉ hiện Repay khi hết cửa sổ; Light không có vòng. (3) Dash tụ đầy của Light mạnh hơn: `chargedDashImpactImpulse` 100 → 150 N·s (đẩy Normal khoảng 9 m, Heavy khoảng 5 m trên sàn thường), và phản lực lên bên đang dash giảm theo trường mới `dashRecoilScale` / `chargedDashRecoilScale` (Light 1 → 0,55 theo mức tụ; Normal 0,7, để dash vào Heavy không bị hất lại); dash đụng dash vẫn đẩy cả hai. (4) `InputInbox` giữ lại cú nhấn Dash bị rơi khi hàng đợi đầy (dồn lệnh sau khựng hình), gộp vào lệnh kế tiếp. (5) Bot D5 tính thêm đoạn trượt phanh của Normal khi kiểm tra dash an toàn gần mép; tutorial bỏ bài "đánh lại trong 4 s" của Light, bài Normal nêu chiêu 4 s và Repay. · Phạm vi: GDD 4.2, 4.4, 6.1, 6.3 (PF04–PF06) · Nguồn: phản hồi chơi thử, issue #199. · Issue: #199

**D139 · 22/12/2026** · Sân L5 rộng thêm và viền lồi lõm ngẫu nhiên, không đối xứng (thay đường lượn `16 + 2,5·cos(8θ)` của D134): bán kính viền = 18 m + bảng cố định 12 chỗ lồi/lõm (tâm, nửa rộng ≥ 9°, độ sâu −2,7…+2,4 m; `LevelArtSceneBuilder.L5RimBumps`), nên mọi lần dựng lại và mọi máy cho cùng một sàn. Viền trung bình ≈ 18 m (+2 m), gạch ngoài cùng cách tâm ≈ 20,3 m, chỗ lõm sâu nhất ≈ 15,3 m; bán kính sân (`arenaRadiusMeters`) 19,5 → 21,3 m, nên băng rụng đầu tiên (R/4 ≈ 5,3 m) lấy hết các chỗ lồi ngoài cùng và phần còn lại vẫn liền. Gạch ô viền có dưới hai gạch kề cạnh bị bỏ để không có gai một gạch hay gạch rời; ô chạm hiệp sĩ đen (phía đông) bị bỏ. Pháo đứng cách mép gạch thật của hướng mình 1,2 m. Hai trục tây–đông bị khoét sâu (viền ≈ 14 m phía tây, ≈ 16 m phía đông) để pháo ở hai bên đứng hẳn giữa viền và lâu đài (tháp tây chìa ra từ x = −19,8 m, tường đông từ x = 21,5 m), còn các hướng chéo lồi ra bù lại; cột gạch kề bên cũng tính vào chỗ đứng của pháo. Các ô thêm quanh viền và hai hàng giữa của model gốc (bị lệch caro) được tô lại đen/trắng xen kẽ đều. Giới hạn kích thước: lưới 12 vòng lục giác (rụng theo ô, ≈ 20,8 m ở hướng cạnh), tường lâu đài phía tây ở x ≈ −19,8 m, `DangerMap.MaximumSide` 44 (bán kính 22 m) và CPU bot AI5. · Phạm vi: GDD 7.4, 7.5, LV05 · Nguồn: yêu cầu chơi thử. · Issue: #199

**D140 · 22/12/2026** · Cân lại D1 theo dash mới của D138: nhiễu ngắm σ 33° (D137: 30°), vì phanh dần và cú dash thứ hai mạnh hơn làm D1 ngang D2 (50%). Đo 80 trận: D2 thắng D1 64%. Các bậc khác giữ nguyên. · Phạm vi: GDD Phụ lục A (A.5), AI-4 · Nguồn: kiểm định AI4. · Issue: #199

**D141 · 22/12/2026** · Bỏ Repay (payback) của Normal (D97, D123, D138): bị dash trúng không còn lưu lực để trả lại; Normal chỉ còn chiêu dash lại cùng đối thủ trong 4 giây ×1,4. Vòng đánh dấu xanh của Repay bỏ theo, chỉ còn vòng cam đếm ngược. Bài Normal trong tutorial chỉ cần dash trúng Penguin. Hết dash, thân Normal lướt về dáng đứng như Light (trước đây chỉ hạng có tụ lực mới có). D1 trở lại nhiễu ngắm σ 30° (D140: 33°). Không còn Repay nên bậc thấp khó gỡ lại hơn: đo 40–140 trận, D2 thắng D1 khoảng 75%, D3 thắng D2 khoảng 80% (A.7: 55–75%); 20 trận của AI-4 vẫn đạt. · Phạm vi: GDD 6.3, 9 (tutorial), PF03 · Nguồn: yêu cầu chơi thử. · Issue: #199

**D142 · 23/12/2026** · Khói báo trước cú dash của Light: khi Light (Chick, Frog; người hoặc bot) đang tụ lực, từng cặp cụm khói xám nhạt phụt ra sau, ngược hướng sẽ dash, như xe đua chờ xuất phát, để đối thủ thấy mà nhảy né. Khói có ngay từ khung hình đầu, dày hơn khi tụ đầy, ngừng khi thả hoặc bị hủy. Normal không tụ lực và Heavy không dash nên không có khói. Trên máy khách, hướng khói của Light khác lấy theo hướng di chuyển cuối vì hướng ngắm không được gửi. Chỉ là hình ảnh, không đổi luật, số liệu hay bot; bài Light trong tutorial thêm một câu ngắn. · Phạm vi: GDD 6.3, 9 (tutorial), 12 · Nguồn: yêu cầu chơi thử. · Issue: #201

**D143 · 28/12/2026** · Thay bản phối âm thanh bằng BGM riêng cho menu/lobby, từng map L1–L5 và WINNER, cập nhật toàn bộ cue UI và gameplay đã chốt, tách cue nạp/bắn pháo và cảnh báo/sàn rơi. Nền phòng, nước, tuyết, mâm xoay, vùng cháy và trượt băng thêm lớp âm riêng. Gió giật và fireball phát cue ngắn. · Scope: GDD 12.7, Phụ lục C · Issue: #205
