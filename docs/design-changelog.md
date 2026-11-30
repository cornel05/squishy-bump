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
