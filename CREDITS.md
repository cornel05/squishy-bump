# Credits và khai báo AI

Kiểm kê ngày 20/11/2026 trên main `b856485`, phục vụ SB-61 #48, GDD 15.2 và Phụ lục C.
Đây là hồ sơ nguồn của checkout, chưa xác nhận nội dung của một build phát hành.

## Nhóm thực hiện

BKU Group 18: Đình Duy (`cornel05`) và Minh Nhật (`ZteHahah`).
Phân công hiện hành nằm trong `AGENTS.md`; tác giả và các lượt sửa được truy vết bằng Git history.

## Asset đang dùng trong project

| Nhóm | Nguồn, công cụ và sử dụng | Khai báo |
| --- | --- | --- |
| Sáu nhân vật `.glb` (Gấu, Heo, Mèo, Cánh cụt, Gà, Ếch) | Gói Blender do nhóm giao qua Drive, nhập vào `Assets/_Project/Art/Characters/`; prefab fighter tại `Assets/_Project/Prefabs/Fighters/`; SB-76 #113 | Asset do nhóm tạo, thay sáu quả procedural cũ. Avatar HUD/kết quả được dựng bằng `AvatarRenderer` từ chính các model này. |
| Lobby "STAR CATCHER" (`Art/Lobby/Lobby.glb`) | `LOPPY.glb` do team Creative tự làm, giao qua Drive; `LobbySceneBuilder`; SB-76 #113 | Asset do nhóm tạo, không dùng model bên ngoài. Tên file `.fbx` trong GLB là tên node nội bộ, không phải nguồn Sketchfab (team Creative xác nhận 23/11/2026). |
| Bộ UI lobby (console lobby, Find Server, thẻ class) | Drive "1 - Assets UX/UI" mục 7, 8, 9 do team Creative làm; `tools/ui/import_lobby_ui.py`; SB-77 #115 | Asset do nhóm tạo; script chỉ cắt, xóa chữ/số baked và lưu PNG. Số trên thẻ class vẽ từ `BalanceProfile`. Nhãn "PRIVITE" trên art gốc là lỗi chính tả của file nguồn (chưa sửa). |
| 12 SFX `.wav` | `tools/audio/make_sfx.py`, Python stdlib; commit `3d22d10`, PR #78; `AudioDirector` / `PresentationProfile` | Tổng hợp bằng code có Claude hỗ trợ, seed 18, 44.1 kHz mono PCM 16-bit. Placeholder, không lấy sample âm thanh ngoài. |
| L1 và vật liệu greybox | Mesh/material dưới `Data/TrainingRing/`, `ProjectScaffold` và dữ liệu mesh đã commit (script tạo mesh ban đầu không có trong checkout); Phụ lục C đã ghi nguồn SB-14 | C# và Unity 6000.3.28f1 với Codex hỗ trợ. Không dùng seed ngẫu nhiên hay model tạo ảnh. |
| L2/L3 và hình hazard | `LevelSceneBuilder`, `MovingGround`, `PusherBlocks`, `Cannons`, `AnnulusMesh`, `RingDrop` | Primitive, mesh và màu tạo bằng C#/Unity với AI hỗ trợ code. Không có texture, model hoặc sample tải ngoài trong nhóm này. |
| Giao diện | `UI/Menus/UiFactory.cs` tạo panel và chữ bằng uGUI | Font chính là Sleeping (Darrell Flood, `Assets/ThirdParty/Fonts/Sleeping/`; miễn phí cho mục đích cá nhân, cần mua giấy phép nếu thương mại hóa). Sleeping thiếu dấu tiếng Việt nên Arial/Segoe UI làm font dự phòng. Sprite UI do nhóm vẽ: nút, khung máy chơi game, màn Start, HUD, tổng điểm round và WINNER lấy từ thư mục Drive "Assets cho UX/UI" (PNG cắt sẵn) bằng `tools/ui/import_uxui.py`; slider, toggle, panel, huy chương, avatar cắt từ Buttons.ai bằng `tools/ui/slice_kit.py`. Không nhập ảnh `[Demo]` vì nền có ảnh chụp của bên thứ ba. |
| HUD SB-17 | `UI/HUD/MatchHud.cs`, phiên bản 21/11/2026 | Codex hỗ trợ C# sinh vòng cooldown Texture2D 64 × 64, huy hiệu class bằng uGUI và chữ LegacyRuntime. Không dùng ảnh tải ngoài hoặc mô hình sinh ảnh; nguồn yêu cầu là issue #15/GDD 11.2, không dùng seed. |
| Kết quả SB-24 | `UI/Menus/MatchOverlay.cs`, 21/11/2026 | Codex hỗ trợ code trình bày standings host bằng uGUI (từ SB-74 dùng sprite/font UI kit); không thêm ảnh, font tải ngoài hoặc model sinh ảnh. Yêu cầu: issue #22, GDD 10.4/11.3; không dùng seed. |

| Lobby runtime SB-25 | `App/LobbyController.cs`, `UI/LobbyPanel.cs`, `Data/LobbyProfile.asset` · 21/11/2026 | Codex hỗ trợ C#/Unity primitive sphere/material URP cho avatar trung tính, uGUI/LegacyRuntime cho info/controls, nhãn khóa kệ và quầy host. Avatar đã chọn/display dùng lại sáu prefab/GLB nêu trên. Không có ảnh AI, model/font tải ngoài hoặc seed hình học; nguồn yêu cầu là issue #23, GDD 8.5/11.1. |
| Nhạc và âm thanh SB-94 | Bốn gói CC0 ở bảng "Bổ sung SB-94" cuối tệp; `tools/audio/import_packs.py` cắt, cân âm lượng và nhập | CC0 1.0, không bắt buộc ghi công; nhóm vẫn ghi nguồn. |

Danh sách từng tệp, hash SHA-256, nguồn, vị trí dùng và giới hạn thông tin nằm tại
[`docs/asset-ledger.csv`](docs/asset-ledger.csv). Các tài sản do nhóm tạo không tự động được
cấp một giấy phép nguồn mở; repo chưa có LICENSE chung. Thành phần Unity, shader URP,
font tích hợp và package vẫn theo giấy phép tương ứng của nhà cung cấp.

## Thành phần bên ngoài

Unity Editor 6000.3.28f1, URP 17.3.0, uGUI 2.0.0 (font tích hợp), Input System 1.20.1,
Cinemachine 3.1.7, Netcode for GameObjects 2.13.3, Unity Transport 2.6.0,
glTFast 6.20.0 và các package phát triển/kiểm thử được khóa trong `Packages/manifest.json`
và `Packages/packages-lock.json`. Không coi chúng là tài sản của nhóm.
Các thông báo LICENSE/Third Party Notices đi kèm package cần được giữ khi đóng gói;
chưa kiểm tra bản build cuối nên chưa xác nhận các notice đã được phát hành đầy đủ.

Blender và Python là công cụ tạo asset, không phải model hay thư viện âm thanh được nhập vào game.
Không áp giấy phép phần mềm Blender cho model đầu ra chỉ vì model được xuất từ Blender.

## Hình minh họa GDD

Phụ lục C.1 giữ danh mục A01–A15 và F1–F4 của bộ tài liệu thiết kế. A01 và A05 L1 được
GDD khai báo là ảnh Blender tinh chỉnh bằng FLUX.1 Kontext [dev], seed lần lượt 7001 và 7005;
GDD ghi giới hạn phi thương mại. Baloo 2/Fredoka được GDD ghi SIL OFL 1.1.
Đây là thông tin từ GDD; checkout hiện tại không chứa bộ nguồn `_src/`, prompt đầy đủ,
file license của bộ ảnh hay hai font nên chưa xác minh lại độc lập các hồ sơ đó.
Các ảnh thiết kế không phải ảnh chụp game hay bằng chứng nghiệm thu.

## AI trong code và tài liệu

Claude Code hỗ trợ Đình Duy, Codex hỗ trợ Minh Nhật trong thiết kế, C#, Editor tooling,
test, script sinh model/SFX và tài liệu. Phạm vi truy vết bằng commit, issue và PR;
không có log prompt/model-version đầy đủ cho mọi lượt sinh code nên không tự điền phiên bản hay seed.
Hai thành viên chịu trách nhiệm đọc, kiểm thử và giải thích phần mình nộp.
Khai báo dùng AI không đồng nghĩa mỗi dòng đã được người thật review hoặc mọi tính năng đã đạt test.

## Việc còn phải đối chiếu trước khi nộp build

- Đối chiếu lại CSV với commit được build sau khi các PR asset mới merge; giữ lịch sử khi thay asset.
- Kiểm tra Credits trong game và các notice thực sự có trong thư mục build.
- Nếu đưa hình/font từ bộ GDD vào runtime, bổ sung tệp nguồn, license và prompt gốc khi nguồn cung cấp.
- Chạy compile/PlayMode và build Windows sau khi khôi phục license Unity; lượt ngày 20/11 thoát 198,
  `No valid Unity Editor license found`, chưa có kết quả kiểm thử mới.

## Bổ sung SB-44 — H06 Frost Ring, 21/11/2026

- `H06-PROC-001`: mesh hex prism 2 m, màu băng trong suốt và vết nứt trắng lan dần bằng
  Unity Mesh API, MaterialPropertyBlock, LineRenderer; runtime tại `Scripts/Hazards/IceTiles.cs`.
  Nhóm 18 tạo với hỗ trợ AI Codex theo SB-44, GDD 7.4/9.2.4; không dùng ảnh hoặc model bên ngoài.
  Hình học không dùng RNG; lựa chọn ô dùng seed trận do host cung cấp.
- `H06-CONFIG-001`: `Data/Hazards/IceProfile.asset` và scene `Scenes/Levels/L4.unity`
  do Unity Editor 6000.3.28f1 sinh qua `Editor/IceSceneBuilder.BuildL4`; thông số từ GDD.
  Không có prompt image generation hoặc seed asset. Không khai nhận giấy phép chung của repo;
  shader URP thuộc package Unity hiện hữu, theo điều khoản nhà cung cấp.
- Native kiểm tra hành vi/collider, không thay thế kiểm tra hình ảnh, khả năng đọc cảnh báo
  hoặc LAN trên các PC riêng. Bản ghi CSV lưu hash và vị trí cụ thể của từng nguồn.

H06-PROC-001 source v3: bổ sung lịch sử chuyển trạng thái theo thời gian host để
client nội suy không hiện sàn hồi quá sớm khi nhận warning chu kỳ mới. Source v2
và hash cũ được giữ trong lịch sử Phụ lục C; không đổi asset/nguồn bên ngoài.

## Bổ sung SB-45 — L5 Chaos Core, 21/11/2026

`ENV-L5-001`: scene `Assets/_Project/Scenes/Levels/L5.unity` được Unity 6000.3.28f1
sinh qua `Editor/IceSceneBuilder.BuildL5`, có hỗ trợ AI Codex theo issue SB-45 và GDD
7.5/9.2.5. Tái dùng H06-PROC-001/H06-CONFIG-001 của L4 và Cannons/HazardProfile có sẵn
trên main (H04/H05); không thêm ảnh, texture, âm thanh hoặc model bên ngoài. Mount
và hình học không dùng RNG; chọn ô dùng seed trận do host cung cấp. Source nội bộ
chưa có LICENSE chung; shader/package Unity theo điều khoản nhà cung cấp.
Bằng chứng Native và phần hiển thị/LAN chưa kiểm chứng được ghi trong docs/testing.md.

## Bổ sung SB-46 — dữ liệu navigation, 22/11/2026

Hazard hiện có chỉ bổ sung hint sàn/cảnh báo cho AI qua Core, với hỗ trợ AI Codex
(C#, Unity 6000.3.28f1, GDD A.3/A.4); không thêm ảnh/model/font/âm thanh hoặc vật liệu.
Hình học H01–H07 giữ nguyên; source H06 có hash mới trong CSV vì thêm API chỉ đọc,
hash/commit trước đó được ghi ở Phụ lục C. Bot dùng seed trận/ID cho RNG; không có
prompt image generation. Nguồn và giới hạn giấy phép của asset tái dùng không đổi.


## SB-17 — nguồn HUD v2 và bằng chứng review, 23/11/2026

Giữ hình vòng cooldown và badge procedural của v1; v2 sửa bố cục Wobble trong
Assets/_Project/Scripts/UI/HUD/MatchHud.cs với hỗ trợ AI Codex, theo issue #15/GDD11.2.
Không dùng model sinh ảnh, prompt ảnh hoặc RNG. Tám PNG trong
docs/testing/sb17-hud-review là ScreenCapture Windows Player Direct3D12 nguyên bản,
không phải ảnh AI hay asset runtime mới. Hash nguồn và bằng chứng trong manifest.json.
Nguồn nhóm tạo chưa có LICENSE chung; font/uGUI theo điều khoản Unity hiện hữu.


SB-26 (24/11/2026): CFG-SINGLE-001 là MatchSetup.asset được Unity 6000.3.28f1
sửa qua SinglePlayerSetup.Configure để tham chiếu D1–D5 hiện hữu. Codex hỗ trợ
code luồng/roster và helper Editor theo GDD 3.5/A.6; không thêm model/ảnh/font/SFX
hay asset sinh ảnh. D39 giữ các slot/hạng cân khi đổi sang thú. Không dùng RNG
để sinh asset; RNG gameplay do host giữ seed. Hash config trong asset-ledger.csv;
nguồn/giấy phép tài nguyên UI/nhân vật tái dùng giữ nguyên.

## Bổ sung SB-47 — metadata hạng cân, 22/11/2026 (đang kiểm chứng)

`CFG-WEIGHT-HEAVY/NORMAL/LIGHT`: ba ClassProfile hiện có được Unity Editor API
`BotDifficultySetup.ConfigureWeightClasses` gán enum category theo tên asset đã xác định.
Khối lượng, bán kính, tốc độ và lực bám giữ số liệu GDD 6.1. Codex hỗ trợ C# theo
issue SB-47/GDD A.5; không thêm ảnh, model, texture, âm thanh hay nguồn ngoài.
CSV lưu hash từng asset; không dùng RNG khi gán category. Các chiến thuật bot mới
còn đang kiểm chứng; metadata này không chứng minh AI-1–AI-6 hoặc T13 đã đạt.


SB-47 (25/11/2026), `MAT-L1-DEFAULT`: Unity Editor API lưu bản sao material
mặc định của glTFast hiện hữu thành `Art/Levels/L1/MapDefault.mat`, gán cho 19
Roundcube mà nguồn Map1.glb không khai báo material. Không thêm mesh/texture,
không sinh ảnh và không dùng RNG. Nguồn/giấy phép model Creative giữ nguyên;
glTFast 6.20.0 theo Apache-2.0 (LICENSE.md) của package trong PackageCache (phiên bản trong packages-lock).
Codex hỗ trợ mã C# lưu material bền vững; hash asset trong `docs/asset-ledger.csv`.

Cập nhật kiểm chứng 25/11/2026: metadata hạng cân được bộ T13 tự động xác nhận;
xem `docs/testing/sb47-bot-difficulty.md`. Trạng thái WIP22/11 ở trên là mốc lịch sử;
feature hiện chờ PR review/merge, không thay thế bằng chứng LAN/playtest người thật.

SB-50 tái dùng uGUI, font tích hợp, hình cầu/trụ Unity và URP Lit để dựng
marker, bóng tập và lời nhắc trên L1. Codex hỗ trợ C# theo issue #41, GDD
3.7 và 9.3. Cấu hình được tạo qua Editor API Unity 6000.3.28f1. Danh mục
nguồn ghi tại `docs/asset-ledger.csv` với ID TUT-CFG-001, TUT-PROC-001 và TUT-UI-001.

SB-50 dùng lại MapDefault.mat từ PR #133 để 19 prop Roundcube tải
được material mặc định. Nguồn là glTFast 6.20.0 (Apache-2.0), lưu qua
Unity Editor API. Chi tiết trong dòng MAT-L1-DEFAULT của danh mục asset.

SB-71 tái dùng các sprite bg_start, avatar_0–5, medal_1 và banner_round_1 từ UI kit
đã khai báo ở trên. Storyboard, phụ đề và chuyển cảnh được dựng trong Unity
6000.3.28f1 bằng C# và uGUI với hỗ trợ Codex, theo kịch bản Phụ lục B.
Không có ảnh hoặc âm thanh mới. Mục CUT-STORY-001 trong danh mục asset.

Bản sửa material L1 tái dùng từ PR #133. MapDefault.mat là bản lưu material mặc
định glTFast 6.20.0 (Apache-2.0) qua Editor API, dùng cho 19 prop Roundcube.

## Bổ sung SB-90 — Cảnh quan sân vườn hồ bơi Map 1
Texture lớn hơn 1024 px (file rời và texture nhúng trong GLB) đã được thu nhỏ còn tối đa 1024 px so với bản gốc.

| Asset | Tác giả & Nguồn | Giấy phép | Đường dẫn & Sử dụng |
| --- | --- | --- | --- |
| Fences - lowpoly | reramil · [Sketchfab](https://sketchfab.com/3d-models/none-422193af2bc84f08a1b590385f43f36f) | CC BY 4.0 | `Assets/ThirdParty/FencesLowpoly/fences_-_lowpoly.glb` · Hàng rào gỗ bao quanh khu vườn Map 1 (`L1GardenBuilder`). |
| Patio Set | zhixson · [Sketchfab](https://sketchfab.com/3d-models/none-37c3f6ee451f495ba183427a38a804b4) | CC BY 4.0 | `Assets/ThirdParty/PatioSet/patio_set.glb` · Bộ bàn ghế + ô cạnh hồ Map 1 (`L1GardenBuilder`). |
| Grass 004 (1K PBR) | Lennart Demes · [ambientCG](https://ambientcg.com/a/Grass004) | CC0 1.0 | `Assets/ThirdParty/AmbientCGGrass004/` · Diffuse, NormalGL, Roughness 1K cho mặt cỏ sân vườn Map 1 (`GardenGrass.shader`). |
| Coast Sand 01 (1K PBR) | Rob Tuytel · [Poly Haven](https://polyhaven.com/a/coast_sand_01) | CC0 1.0 | `Assets/ThirdParty/PolyHavenCoastSand/` · Diffuse, Normal 1K cho viền cát ven hồ và bãi cát biển ngoài hàng rào (`GardenGrass.shader`). |
| Cobblestone 01 (1K PBR) | Rob Tuytel · [Poly Haven](https://polyhaven.com/a/cobblestone_01) | CC0 1.0 | `Assets/ThirdParty/PolyHavenCobblestone/` · Diffuse, Normal 1K cho nền lát patio, lối đá bước dạo và vỉa hè phố biển Map 1. |
| Fern 02 (1K glTF + Alpha) | Rob Tuytel, Rico Cilliers · [Poly Haven](https://polyhaven.com/a/fern_02) | CC0 1.0 | `Assets/ThirdParty/PolyHavenFern02/` · Cây dương xỉ quanh bồn hoa, đá và hàng rào Map 1. |
| Flower Gazania (1K glTF + Alpha) | James Ray Cock, Jenelle van Heerden · [Poly Haven](https://polyhaven.com/a/flower_gazania) | CC0 1.0 | `Assets/ThirdParty/PolyHavenFlowerGazania/` · Bụi hoa cam quanh bồn hoa và ven lối đi Map 1. |
| Flower Ursinia (1K FBX + Alpha) | Jenelle van Heerden, Rico Cilliers · [Poly Haven](https://polyhaven.com/a/flower_ursinia) | CC0 1.0 | `Assets/ThirdParty/PolyHavenFlowerUrsinia/` · Cụm hoa vàng rực quanh bồn hoa và cạnh hồ Map 1. |
| Potted Plant 04 (1K glTF) | James Ray Cock · [Poly Haven](https://polyhaven.com/a/potted_plant_04) | CC0 1.0 | `Assets/ThirdParty/PolyHavenPottedPlant04/potted_plant_04_1k.gltf` · Chậu cây cảnh đặt cạnh bộ bàn ô Map 1. |
| Namaqualand Boulders 01 (1K FBX) | Greg Zaal, Jenelle van Heerden · [Poly Haven](https://polyhaven.com/a/namaqualand_boulders_01) | CC0 1.0 | `Assets/ThirdParty/PolyHavenNamaqualandBoulders01/` · Đá tảng nhỏ tông ấm ven bồn hoa và lối đi Map 1. |
| Namaqualand Boulder 03 (1K FBX) | Jenelle van Heerden, Dario Barresi · [Poly Haven](https://polyhaven.com/a/namaqualand_boulder_03) | CC0 1.0 | `Assets/ThirdParty/PolyHavenNamaqualandBoulder03/` · Đá tảng nhỏ tông ấm trang trí sân vườn Map 1. |
| Pachira Aquatica 01 (1K FBX) | Rob Tuytel, Rico Cilliers · [Poly Haven](https://polyhaven.com/a/pachira_aquatica_01) | CC0 1.0 | `Assets/ThirdParty/PolyHavenPachiraAquatica/` · Cây xanh nhiệt đới dọc vỉa hè đại lộ ven biển Map 1. |
| Coconut palm with curved trunk | Innerscene · [Innerscene 3D Parts](https://www.innerscene.com/tools/library/3d-parts/coconut-palm-with-curved-trunk-15-m-3ac10ffa) | CC0 1.0 | `Assets/ThirdParty/InnersceneCoconutPalm/coconut-palm-with-curved-trunk.glb` · Dừa thân cong dọc bãi cát và bờ kè biển Map 1. |
| Flowering Rose Bush | Innerscene · [Innerscene 3D Parts](https://www.innerscene.com/tools/library/3d-parts/flowering-rose-bush-a9534324) | CC0 1.0 | `Assets/ThirdParty/InnersceneRoseBush/flowering-rose-bush.glb` · Bụi hoa nhiều màu tạo luống hoa nổi bật quanh hồ Map 1. |
| Rounded Landscape Shrub | Innerscene · [Innerscene 3D Parts](https://www.innerscene.com/tools/library/3d-parts/rounded-landscape-shrub-71bcc316) | CC0 1.0 | `Assets/ThirdParty/InnersceneRoundedShrub/rounded-landscape-shrub.glb` · Bụi cây xanh lá dày ven hàng rào bên trong vườn Map 1. |
| Fishing boat | Innerscene · [Innerscene 3D Parts](https://www.innerscene.com/tools/library/3d-parts/fishing-boat-3c5a6bfd) | CC0 1.0 | `Assets/ThirdParty/InnersceneFishingBoat/fishing-boat.glb` · Thuyền đánh cá neo trên vịnh biển ngoài hàng rào Map 1. |
| Beach umbrella (2 m tilted) | Innerscene · [Innerscene 3D Parts](https://www.innerscene.com/tools/library/3d-parts/beach-umbrella-2-m-tilted-with-sand-anchor-3fcfd8de) | CC0 1.0 | `Assets/ThirdParty/InnersceneBeachUmbrella/beach-umbrella.glb` · Dù che nắng bãi biển ngoài hàng rào Map 1. |
| Sun lounger with cushion | Innerscene · [Innerscene 3D Parts](https://www.innerscene.com/tools/library/3d-parts/sun-lounger-with-cushion-reclined-and-side-table-2233b511) | CC0 1.0 | `Assets/ThirdParty/InnersceneSunLounger/sun-lounger.glb` · Ghế tắm nắng bãi biển dưới dù ngoài hàng rào Map 1. |
| Asphalt 012 (1K PBR) | Lennart Demes · [ambientCG](https://ambientcg.com/a/Asphalt012) | CC0 1.0 | `Assets/ThirdParty/AmbientCGAsphalt012/` · Nhựa đường đại lộ ven biển bên phải Map 1. |
| Plaster 001 (1K PBR) | Lennart Demes · [ambientCG](https://ambientcg.com/a/Plaster001) | CC0 1.0 | `Assets/ThirdParty/AmbientCGPlaster001/` · Tường vữa pastel dãy nhà phố biển bên phải Map 1 (`BeachBuildingWall.shader`). |
| Roofing Tiles 010 (1K PBR) | Lennart Demes · [ambientCG](https://ambientcg.com/a/RoofingTiles010) | CC0 1.0 | `Assets/ThirdParty/AmbientCGRoofingTiles010/` · Ngói đất nung cho mái nhà phố biển thấp tầng Map 1. |

## Bổ sung SB-94 — nhạc nền và âm thanh (#162), 08/12/2026

| Asset | Tác giả & Nguồn | Giấy phép | Đường dẫn & Sử dụng |
| --- | --- | --- | --- |
| 3xBlast Free Music Pack (4 bài) | Harm-Jan "3xBlast" Wiechers · [OpenGameArt](https://opengameart.org/content/3xblast-free-music-pack-15-songs) | CC0 1.0 | `Assets/ThirdParty/Music3xBlast/` · Nhạc menu/lobby, trận L1–L2, trận L3–L5, WINNER. |
| 100 CC0 SFX + 40 water/splash/slime SFX | rubberduck · [100 SFX](https://opengameart.org/content/100-cc0-sfx) · [slime](https://opengameart.org/content/40-cc0-water-splash-slime-sfx) | CC0 1.0 | `Assets/ThirdParty/RubberduckSFX/` · Âm nhân vật, đại bác, nứt băng, vòng L1, chuông L2. |
| 512 Sound Effects (8-bit) | Juhani Junkala · [OpenGameArt](https://opengameart.org/content/512-sound-effects-8-bit-style) | CC0 1.0 | `Assets/ThirdParty/Junkala512/` · Overdrive, jingle thắng. |
| Interface Sounds | Kenney · [kenney.nl](https://kenney.nl/assets/interface-sounds) | CC0 1.0 | `Assets/ThirdParty/KenneyInterface/` · Âm UI. |

Ở mốc SB-94 còn dùng các placeholder cho dash, tiếng gió vật cản L2 và cảnh báo đại bác/vòng L1. Bản phối cuối đã thay các cue này.

## Bản phối âm thanh cuối

Bảy bản BGM gốc do nhóm tạo với [Sound (OpenAI)](https://openai.com/policies/terms-of-use/) cho menu/lobby, L1–L5 và WINNER, gồm Crown of Jelly. Các clip game trong `Assets/_Project/Audio/FinalMix/` được cân âm lượng và tạo điểm nối cho các lớp loop.

- [@motionbykrit](https://motionwithkrit.itch.io/game-feel-sfx-pack) (Dùng trong game thương mại, không đăng lại nguyên gói).
- [Nox_Sound](https://freesound.org/people/Nox_Sound/sounds/558967/) (CC0 1.0).
- [Qvantor](https://freesound.org/people/Qvantor/sounds/877968/) (CC0 1.0).
- [Qvantor / Chisper](https://qvantor.itch.io/ui-sounds-clicks-hovers-popups) (CC0 1.0).
- [Rehanjo](https://freesound.org/people/Rehanjo/sounds/593623/) (CC0 1.0).
- [Snowchip SFX](https://fverconvertman-sudo.itch.io/snowchip-sfx) (CC0 1.0).
- [TRP](https://freesound.org/people/TRP/sounds/573163/) (CC0 1.0).
- [bolkmar](https://freesound.org/people/bolkmar/sounds/451126/) (CC0 1.0).
- [dav0r](https://freesound.org/people/dav0r/sounds/381258/) (CC0 1.0).
- [julianmateo_](https://freesound.org/people/julianmateo_/sounds/522705/) (CC0 1.0).

Xem [danh mục từng file](docs/asset-ledger.csv) để tra cue, tên file nguồn, khai báo AI, giấy phép và SHA-256.
