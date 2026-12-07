using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using SquishyBump.Presentation;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace SquishyBump.Editor
{
    /// <summary>
    /// SB-88: builds the after-hours toy-store arcade corner around STAR CATCHER in Lobby.unity.
    /// Zero colliders are added so camera confinement and fighter movement inside STAR CATCHER stay untouched.
    /// </summary>
    internal static class LobbyArcadeBuilder
    {
        private const string ArcadeRootName = "Arcade environment";
        private const string VolumeRootName = "Lobby Volume";
        private const string ArtDir = "Assets/_Project/Art/Lobby/Arcade";
        private const string CarpetTexPath = ArtDir + "/ArcadeCarpet.png";
        private const string VolumeProfilePath = ArtDir + "/LobbyArcadeVolume.asset";
        private const string PrefabPath = ArtDir + "/LobbyArcadeEnvironment.prefab";
        private const string LobbyProfilePath = "Assets/_Project/Data/LobbyProfile.asset";

        // Room bounds: camera at 7.0x zoom (~72.5 m) reaches ~-78 m in Z and ~68 m in Y, so enclose generously.
        private const float RoomMinX = -90f;
        private const float RoomMaxX = 90f;
        private const float RoomMinZ = -92f;
        private const float RoomMaxZ = 18f;
        private const float CeilY = 80f;
        private const float WallThick = 0.8f;

        // Palette aligned with Creative UX/UI (#410E9E, #FD5FB0, #3ED5D0) + warm gold/lime arcade accents.
        private static readonly Color NeonMagenta = new(1.00f, 0.25f, 0.68f);
        private static readonly Color NeonCyan = new(0.18f, 0.88f, 0.92f);
        private static readonly Color NeonGold = new(1.00f, 0.78f, 0.22f);
        private static readonly Color NeonLime = new(0.38f, 0.96f, 0.45f);

        private sealed class Palette
        {
            public Material Carpet, Wall, Wainscot, Ceiling, DarkMetal, Glass, CounterWood, ShelfWhite;
            public Material ClawMint, ClawCoral, ClawSky, CabCobalt, CabCrimson, CabTeal, CabIndigo;
            public Material NeonMagenta, NeonCyan, NeonGold, NeonLime;
            public Material ScreenCyan, ScreenMagenta, ScreenGold, ScreenLime;
            public Material[] Plushies;
        }

        public static void Build(Scene scene, Transform clawMachine, Camera mainCamera)
        {
            RemoveRoot(scene, ArcadeRootName);
            RemoveRoot(scene, VolumeRootName);

            EnsureFolder(ArtDir);
            var pal = LoadOrCreateMaterials();

            var machineBounds = ComputeBounds(clawMachine);
            var floorY = machineBounds.min.y;

            var root = new GameObject(ArcadeRootName).transform;
            SceneManager.MoveGameObjectToScene(root.gameObject, scene);

            BuildRoomShell(root, floorY, pal);
            BuildHeroFloorHalo(root, floorY, pal);
            BuildSecondaryClawMachines(root, floorY, pal);
            BuildArcadeCabinets(root, floorY, pal);
            BuildCoinChanger(root, new Vector3(-13.8f, floorY, -10.5f), -18f, pal);
            BuildPrizeCounter(root, new Vector3(19.5f, floorY, -16.0f), 46f, pal);
            BuildNeonSigns(root, floorY, pal);
            BuildToyStoreBackgroundShelves(root, floorY, pal);
            BuildLighting(scene, root, floorY);
            ConfigurePostProcessing(scene, mainCamera);
            SyncLobbyProfileZoom();

            // Save as prefab and instantiate so Lobby.unity stays compact (< 1 MB).
            var prefab = PrefabUtility.SaveAsPrefabAsset(root.gameObject, PrefabPath);
            UnityEngine.Object.DestroyImmediate(root.gameObject);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, scene);
            instance.name = ArcadeRootName;

            AssetDatabase.SaveAssets();
        }

        private static void RemoveRoot(Scene scene, string name)
        {
            foreach (var go in scene.GetRootGameObjects().Where(g => g.name == name).ToArray())
                UnityEngine.Object.DestroyImmediate(go);
        }

        private static Bounds ComputeBounds(Transform root)
        {
            var renderers = root.GetComponentsInChildren<Renderer>(false);
            if (renderers.Length == 0) return new Bounds(Vector3.zero, new Vector3(17f, 21f, 20f));
            var b = renderers[0].bounds;
            for (var i = 1; i < renderers.Length; i++) b.Encapsulate(renderers[i].bounds);
            return b;
        }

        private static void BuildRoomShell(Transform root, float floorY, Palette pal)
        {
            var shell = Group(root, "Room shell");
            var width = RoomMaxX - RoomMinX;
            var depth = RoomMaxZ - RoomMinZ;
            var height = CeilY - floorY;
            var cx = (RoomMinX + RoomMaxX) * 0.5f;
            var cz = (RoomMinZ + RoomMaxZ) * 0.5f;
            var cy = (floorY + CeilY) * 0.5f;

            // Arcade carpet floor.
            Part(shell, "Arcade carpet floor", new Vector3(cx, floorY - 0.15f, cz),
                new Vector3(width + 2f, 0.3f, depth + 2f), pal.Carpet, castShadows: false);

            // Four enclosing walls.
            Part(shell, "Back wall", new Vector3(cx, cy, RoomMaxZ + WallThick * 0.5f),
                new Vector3(width + 2f, height, WallThick), pal.Wall, castShadows: false);
            Part(shell, "Front wall", new Vector3(cx, cy, RoomMinZ - WallThick * 0.5f),
                new Vector3(width + 2f, height, WallThick), pal.Wall, castShadows: false);
            Part(shell, "Left wall", new Vector3(RoomMinX - WallThick * 0.5f, cy, cz),
                new Vector3(WallThick, height, depth + 2f), pal.Wall, castShadows: false);
            Part(shell, "Right wall", new Vector3(RoomMaxX + WallThick * 0.5f, cy, cz),
                new Vector3(WallThick, height, depth + 2f), pal.Wall, castShadows: false);

            // Dark ceiling + rafters.
            Part(shell, "Arcade ceiling", new Vector3(cx, CeilY + 0.25f, cz),
                new Vector3(width + 2f, 0.5f, depth + 2f), pal.Ceiling, castShadows: false);

            for (var z = RoomMinZ + 12f; z <= RoomMaxZ - 6f; z += 20f)
            {
                Part(shell, "Ceiling beam", new Vector3(cx, CeilY - 0.8f, z),
                    new Vector3(width, 1.2f, 0.9f), pal.Wainscot, castShadows: false);
            }

            // Lower wainscoting + neon LED trim rails around all 4 walls.
            var wainscotH = 6.5f;
            var wainscotY = floorY + wainscotH * 0.5f;
            var ledLowY = floorY + wainscotH + 0.18f;
            var ledHighY = 26.5f;

            // Back wall wainscoting & LED strips.
            Part(shell, "Back wainscot", new Vector3(cx, wainscotY, RoomMaxZ - 0.12f),
                new Vector3(width, wainscotH, 0.24f), pal.Wainscot, castShadows: false);
            Part(shell, "Back LED strip low", new Vector3(cx, ledLowY, RoomMaxZ - 0.26f),
                new Vector3(width - 1f, 0.28f, 0.18f), pal.NeonCyan, castShadows: false);
            Part(shell, "Back LED strip high", new Vector3(cx, ledHighY, RoomMaxZ - 0.26f),
                new Vector3(width - 1f, 0.32f, 0.18f), pal.NeonMagenta, castShadows: false);

            // Left wall wainscoting & LED strips.
            Part(shell, "Left wainscot", new Vector3(RoomMinX + 0.12f, wainscotY, cz),
                new Vector3(0.24f, wainscotH, depth), pal.Wainscot, castShadows: false);
            Part(shell, "Left LED strip low", new Vector3(RoomMinX + 0.26f, ledLowY, cz),
                new Vector3(0.18f, 0.28f, depth - 1f), pal.NeonMagenta, castShadows: false);
            Part(shell, "Left LED strip high", new Vector3(RoomMinX + 0.26f, ledHighY, cz),
                new Vector3(0.18f, 0.32f, depth - 1f), pal.NeonCyan, castShadows: false);

            // Right wall wainscoting & LED strips.
            Part(shell, "Right wainscot", new Vector3(RoomMaxX - 0.12f, wainscotY, cz),
                new Vector3(0.24f, wainscotH, depth), pal.Wainscot, castShadows: false);
            Part(shell, "Right LED strip low", new Vector3(RoomMaxX - 0.26f, ledLowY, cz),
                new Vector3(0.18f, 0.28f, depth - 1f), pal.NeonGold, castShadows: false);
            Part(shell, "Right LED strip high", new Vector3(RoomMaxX - 0.26f, ledHighY, cz),
                new Vector3(0.18f, 0.32f, depth - 1f), pal.NeonCyan, castShadows: false);

            // Front wall (behind zoomed-out camera) wainscoting & closed storefront shutter hint.
            Part(shell, "Front wainscot", new Vector3(cx, wainscotY, RoomMinZ + 0.12f),
                new Vector3(width, wainscotH, 0.24f), pal.Wainscot, castShadows: false);
            Part(shell, "Front LED strip low", new Vector3(cx, ledLowY, RoomMinZ + 0.26f),
                new Vector3(width - 1f, 0.28f, 0.18f), pal.NeonCyan, castShadows: false);

            // Vertical neon accent pillars flanking STAR CATCHER on the back wall.
            foreach (var x in new[] { -11.5f, 11.5f, -30f, 30f })
            {
                Part(shell, "Wall pillar", new Vector3(x, cy, RoomMaxZ - 0.45f),
                    new Vector3(1.1f, height, 0.9f), pal.Wainscot, castShadows: false);
                var isInner = Mathf.Abs(x) < 15f;
                var ledH = isInner ? 18f : 24f;
                Part(shell, "Pillar LED", new Vector3(x, floorY + ledH * 0.5f + 2f, RoomMaxZ - 0.92f),
                    new Vector3(0.24f, ledH, 0.14f), isInner ? pal.NeonMagenta : pal.NeonCyan, castShadows: false);
            }
        }

        private static void BuildHeroFloorHalo(Transform root, float floorY, Palette pal)
        {
            var halo = Group(root, "Hero floor halo");
            // Grounding dark runner + glowing magenta/cyan LED border in front of STAR CATCHER.
            Part(halo, "Hero mat", new Vector3(0.2f, floorY + 0.03f, -15.2f),
                new Vector3(16.8f, 0.06f, 5.2f), pal.Wainscot, castShadows: false);
            Part(halo, "Hero mat trim front", new Vector3(0.2f, floorY + 0.05f, -17.8f),
                new Vector3(17.1f, 0.08f, 0.26f), pal.NeonCyan, castShadows: false);
            Part(halo, "Hero mat trim left", new Vector3(-8.2f, floorY + 0.05f, -15.2f),
                new Vector3(0.26f, 0.08f, 5.4f), pal.NeonMagenta, castShadows: false);
            Part(halo, "Hero mat trim right", new Vector3(8.6f, floorY + 0.05f, -15.2f),
                new Vector3(0.26f, 0.08f, 5.4f), pal.NeonMagenta, castShadows: false);
        }

        private static void BuildSecondaryClawMachines(Transform root, float floorY, Palette pal)
        {
            var claws = Group(root, "Secondary claw machines");
            // 3 smaller, differently colored claw machines flanking STAR CATCHER.
            BuildMiniClaw(claws, "Secondary Claw Mint", new Vector3(-16.8f, floorY, 2.2f), -12f, 0.74f,
                pal.ClawMint, pal.ShelfWhite, pal.NeonCyan, NeonCyan, pal, 0f);
            BuildMiniClaw(claws, "Secondary Claw Sunny", new Vector3(16.8f, floorY, 2.2f), 12f, 0.74f,
                pal.ClawSky, pal.NeonGold, pal.NeonGold, NeonGold, pal, 1.5f);
            BuildMiniClaw(claws, "Secondary Claw Coral", new Vector3(26.5f, floorY, -4.8f), 28f, 0.70f,
                pal.ClawCoral, pal.ShelfWhite, pal.NeonMagenta, NeonMagenta, pal, 3.0f);
        }

        private static void BuildMiniClaw(Transform parent, string name, Vector3 pos, float yaw, float scale,
            Material bodyMat, Material trimMat, Material glowMat, Color glowColor, Palette pal, float phaseOffset)
        {
            var m = Group(parent, name, pos, Quaternion.Euler(0f, yaw, 0f));
            m.localScale = Vector3.one * scale;

            // Base cabinet (width 13, height 8.2, depth 13) -> at 0.74x = 9.6 x 6.1 x 9.6 m.
            Part(m, "Base", new Vector3(0f, 4.1f, 0f), new Vector3(13f, 8.2f, 13f), bodyMat);
            Part(m, "Front apron", new Vector3(0f, 7.6f, -7.2f), new Vector3(13.2f, 1.4f, 2.2f), trimMat);
            Part(m, "Prize chute", new Vector3(-3.4f, 3.2f, -6.6f), new Vector3(3.6f, 3.8f, 0.5f), pal.DarkMetal);
            Part(m, "Coin door", new Vector3(2.8f, 3.2f, -6.6f), new Vector3(2.8f, 3.4f, 0.35f), pal.DarkMetal);
            Part(m, "Coin slot glow", new Vector3(2.8f, 3.9f, -6.8f), new Vector3(0.7f, 0.45f, 0.12f), glowMat, castShadows: false);

            // Joystick & button on front apron.
            Part(m, "Joystick stalk", new Vector3(0.4f, 8.8f, -7.3f), new Vector3(0.32f, 0.9f, 0.32f), pal.DarkMetal, PrimitiveType.Cylinder, false);
            Part(m, "Joystick ball", new Vector3(0.4f, 9.5f, -7.3f), Vector3.one * 0.9f, glowMat, PrimitiveType.Sphere, false);
            Part(m, "Drop button", new Vector3(2.4f, 8.45f, -7.3f), new Vector3(1.1f, 0.35f, 1.1f), glowMat, PrimitiveType.Cylinder, false);

            // Four corner posts + glass display enclosure (y = 8.2 .. 17.8).
            foreach (var sx in new[] { -6.0f, 6.0f })
            foreach (var sz in new[] { -6.0f, 6.0f })
                Part(m, "Corner post", new Vector3(sx, 13.0f, sz), new Vector3(1.0f, 9.6f, 1.0f), bodyMat);

            Part(m, "Back interior wall", new Vector3(0f, 13.0f, 6.0f), new Vector3(11.4f, 9.6f, 0.4f), pal.Wainscot, castShadows: false);
            Part(m, "Glass front", new Vector3(0f, 13.0f, -6.1f), new Vector3(11.2f, 9.2f, 0.16f), pal.Glass, castShadows: false);
            Part(m, "Glass left", new Vector3(-6.1f, 13.0f, 0f), new Vector3(0.16f, 9.2f, 11.2f), pal.Glass, castShadows: false);
            Part(m, "Glass right", new Vector3(6.1f, 13.0f, 0f), new Vector3(0.16f, 9.2f, 11.2f), pal.Glass, castShadows: false);

            // Mini plushies piled inside.
            for (var i = 0; i < 5; i++)
            {
                var px = -3.6f + (i % 3) * 3.4f + (i / 3) * 1.4f;
                var pz = -1.8f + (i / 3) * 3.6f;
                var py = 9.3f + (i % 2) * 0.35f;
                Part(m, $"Mini plush {i + 1}", new Vector3(px, py, pz),
                    new Vector3(2.3f, 2.2f, 2.2f), pal.Plushies[i % pal.Plushies.Length], PrimitiveType.Sphere, false);
            }

            // Claw rail + dangling 3-prong claw.
            Part(m, "Gantry rail", new Vector3(0f, 17.2f, 0f), new Vector3(11f, 0.35f, 0.45f), pal.DarkMetal, castShadows: false);
            Part(m, "Claw cord", new Vector3(1.2f, 15.6f, -0.5f), new Vector3(0.18f, 1.6f, 0.18f), pal.DarkMetal, PrimitiveType.Cylinder, false);
            Part(m, "Claw head", new Vector3(1.2f, 14.0f, -0.5f), new Vector3(1.3f, 0.9f, 1.3f), pal.ShelfWhite, PrimitiveType.Sphere, false);

            // Top canopy + glowing header + animated chase bulbs.
            Part(m, "Canopy", new Vector3(0f, 19.2f, 0f), new Vector3(13.4f, 2.8f, 13.4f), bodyMat);
            Part(m, "Header sign", new Vector3(0f, 19.2f, -6.8f), new Vector3(11.0f, 1.8f, 0.25f), glowMat, castShadows: false);
            for (var b = 0; b < 4; b++)
            {
                var bx = -4.2f + b * 2.8f;
                var bulb = Part(m, $"Chase bulb {b + 1}", new Vector3(bx, 18.0f, -6.85f),
                    Vector3.one * 0.6f, glowMat, PrimitiveType.Sphere, false);
                bulb.gameObject.AddComponent<ArcadeGlowAnimator>().Configure(glowColor * 2.4f, 0.25f, 1.35f, 4.2f, phaseOffset + b * 1.1f, chase: true);
            }
        }

        private static void BuildArcadeCabinets(Transform root, float floorY, Palette pal)
        {
            var cabs = Group(root, "Arcade cabinets");
            // 4 classic upright arcade cabinets (2 left flank, 2 right/front flank).
            BuildCabinet(cabs, "Arcade Cabinet 1", new Vector3(-21.8f, floorY, -8.8f), -26f,
                pal.CabCobalt, pal.NeonCyan, pal.ScreenCyan, pal.NeonMagenta, NeonCyan, pal, 0.0f);
            BuildCabinet(cabs, "Arcade Cabinet 2", new Vector3(-25.2f, floorY, -16.8f), -42f,
                pal.CabCrimson, pal.NeonMagenta, pal.ScreenMagenta, pal.NeonGold, NeonMagenta, pal, 1.4f);
            BuildCabinet(cabs, "Arcade Cabinet 3", new Vector3(-19.6f, floorY, -24.8f), -60f,
                pal.CabIndigo, pal.NeonLime, pal.ScreenLime, pal.NeonCyan, NeonLime, pal, 2.7f);
            BuildCabinet(cabs, "Arcade Cabinet 4", new Vector3(26.2f, floorY, -24.5f), 58f,
                pal.CabTeal, pal.NeonGold, pal.ScreenGold, pal.NeonMagenta, NeonGold, pal, 4.1f);
        }

        private static void BuildCabinet(Transform parent, string name, Vector3 pos, float yaw,
            Material bodyMat, Material trimMat, Material screenMat, Material marqueeMat, Color screenHdr, Palette pal, float phase)
        {
            var c = Group(parent, name, pos, Quaternion.Euler(0f, yaw, 0f));
            // Classic upright arcade proportions scaled to match the 21 m hero claw machine (~5.4 x 13.6 x 5.8 m).
            Part(c, "Lower body", new Vector3(0f, 3.2f, 0.2f), new Vector3(5.2f, 6.4f, 5.4f), bodyMat);
            Part(c, "Upper body", new Vector3(0f, 9.2f, 0.7f), new Vector3(5.2f, 6.0f, 4.4f), bodyMat);
            Part(c, "Top overhang", new Vector3(0f, 12.6f, -0.3f), new Vector3(5.4f, 1.9f, 5.6f), bodyMat);

            // Glowing T-molding side trim strips.
            foreach (var sx in new[] { -2.65f, 2.65f })
            {
                Part(c, "Side trim lower", new Vector3(sx, 3.2f, -2.5f), new Vector3(0.18f, 6.4f, 0.22f), trimMat, castShadows: false);
                Part(c, "Side trim upper", new Vector3(sx, 9.2f, -1.5f), new Vector3(0.18f, 6.2f, 0.22f), trimMat, castShadows: false);
            }

            // Coin door with glowing buttons.
            Part(c, "Coin door", new Vector3(0f, 2.6f, -2.55f), new Vector3(2.4f, 2.8f, 0.2f), pal.DarkMetal, castShadows: false);
            Part(c, "Coin slot 1", new Vector3(-0.55f, 3.2f, -2.68f), new Vector3(0.45f, 0.55f, 0.1f), pal.NeonGold, castShadows: false);
            Part(c, "Coin slot 2", new Vector3(0.55f, 3.2f, -2.68f), new Vector3(0.45f, 0.55f, 0.1f), pal.NeonGold, castShadows: false);

            // Sloped control deck + 2 joysticks & colorful buttons.
            var deck = Part(c, "Control deck", new Vector3(0f, 6.55f, -2.2f), new Vector3(5.1f, 0.65f, 2.3f), pal.DarkMetal);
            deck.localRotation = Quaternion.Euler(14f, 0f, 0f);
            foreach (var jx in new[] { -1.35f, 0.85f })
            {
                Part(c, "Stick", new Vector3(jx, 7.15f, -2.3f), new Vector3(0.16f, 0.5f, 0.16f), pal.ShelfWhite, PrimitiveType.Cylinder, false);
                Part(c, "Stick top", new Vector3(jx, 7.6f, -2.3f), Vector3.one * 0.45f, marqueeMat, PrimitiveType.Sphere, false);
                Part(c, "Button A", new Vector3(jx + 0.75f, 6.9f, -2.45f), new Vector3(0.32f, 0.16f, 0.32f), trimMat, PrimitiveType.Cylinder, false);
                Part(c, "Button B", new Vector3(jx + 1.20f, 6.95f, -2.15f), new Vector3(0.32f, 0.16f, 0.32f), pal.NeonGold, PrimitiveType.Cylinder, false);
            }

            // Recessed glowing CRT screen with subtle animated shimmer.
            var bezel = Part(c, "Screen bezel", new Vector3(0f, 9.4f, -1.52f), new Vector3(4.5f, 3.8f, 0.3f), pal.DarkMetal, castShadows: false);
            bezel.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            var screen = Part(c, "CRT screen", new Vector3(0f, 9.4f, -1.66f), new Vector3(3.8f, 3.0f, 0.12f), screenMat, castShadows: false);
            screen.localRotation = Quaternion.Euler(-16f, 0f, 0f);
            screen.gameObject.AddComponent<ArcadeGlowAnimator>().Configure(screenHdr * 2.1f, 0.78f, 1.22f, 2.6f, phase, chase: false);

            // Glowing marquee header.
            var marquee = Part(c, "Marquee", new Vector3(0f, 12.6f, -3.12f), new Vector3(4.7f, 1.35f, 0.18f), marqueeMat, castShadows: false);
            marquee.gameObject.AddComponent<ArcadeGlowAnimator>().Configure(NeonGold * 2.0f, 0.85f, 1.15f, 1.7f, phase + 0.7f, chase: false);
        }

        private static void BuildCoinChanger(Transform root, Vector3 pos, float yaw, Palette pal)
        {
            var m = Group(root, "Coin Changer", pos, Quaternion.Euler(0f, yaw, 0f));
            // Compact token/coin changer kiosk right next to STAR CATCHER.
            Part(m, "Body", new Vector3(0f, 4.6f, 0f), new Vector3(3.8f, 9.2f, 3.2f), pal.CabTeal);
            Part(m, "Front faceplate", new Vector3(0f, 5.2f, -1.64f), new Vector3(3.1f, 6.2f, 0.16f), pal.DarkMetal, castShadows: false);
            Part(m, "Header box", new Vector3(0f, 9.9f, -0.1f), new Vector3(4.0f, 1.5f, 3.4f), pal.Wainscot);
            Part(m, "Header glow", new Vector3(0f, 9.9f, -1.82f), new Vector3(3.4f, 1.0f, 0.14f), pal.NeonGold, castShadows: false);
            Part(m, "Bill acceptor", new Vector3(-0.7f, 6.4f, -1.75f), new Vector3(0.95f, 1.35f, 0.16f), pal.NeonLime, castShadows: false);
            Part(m, "Status screen", new Vector3(0.75f, 6.4f, -1.75f), new Vector3(1.1f, 1.0f, 0.12f), pal.NeonCyan, castShadows: false);
            Part(m, "Coin dispenser tray", new Vector3(0f, 3.1f, -1.85f), new Vector3(2.2f, 1.1f, 0.55f), pal.ShelfWhite, castShadows: false);
            Part(m, "Side LED left", new Vector3(-1.95f, 4.8f, -1.55f), new Vector3(0.16f, 8.8f, 0.16f), pal.NeonGold, castShadows: false);
            Part(m, "Side LED right", new Vector3(1.95f, 4.8f, -1.55f), new Vector3(0.16f, 8.8f, 0.16f), pal.NeonGold, castShadows: false);
        }

        private static void BuildPrizeCounter(Transform root, Vector3 pos, float yaw, Palette pal)
        {
            var p = Group(root, "Prize Redemption Counter", pos, Quaternion.Euler(0f, yaw, 0f));

            // Front L-shaped glass display counter (width 13, height 4.6, depth 4.2).
            Part(p, "Counter base", new Vector3(0f, 1.3f, -2.5f), new Vector3(13.0f, 2.6f, 4.0f), pal.CounterWood);
            Part(p, "Counter LED trim", new Vector3(0f, 2.65f, -4.55f), new Vector3(13.1f, 0.24f, 0.16f), pal.NeonGold, castShadows: false);
            Part(p, "Glass case front", new Vector3(0f, 3.65f, -4.45f), new Vector3(12.6f, 1.9f, 0.14f), pal.Glass, castShadows: false);
            Part(p, "Glass case top", new Vector3(0f, 4.65f, -2.5f), new Vector3(13.0f, 0.16f, 4.1f), pal.Glass, castShadows: false);

            // Ticket prizes & mini toys inside the glass counter.
            for (var i = 0; i < 5; i++)
            {
                var x = -4.6f + i * 2.3f;
                Part(p, $"Counter prize {i + 1}", new Vector3(x, 3.35f, -2.5f),
                    new Vector3(1.35f, 1.35f, 1.35f), pal.Plushies[i % pal.Plushies.Length],
                    i % 2 == 0 ? PrimitiveType.Cube : PrimitiveType.Sphere, false);
            }

            // Tall plushie display shelving unit behind the counter (z = +2.8, height 13.5).
            Part(p, "Shelf back", new Vector3(0f, 6.8f, 3.4f), new Vector3(13.6f, 13.6f, 0.5f), pal.Wainscot);
            foreach (var sx in new[] { -6.6f, 0f, 6.6f })
                Part(p, "Shelf divider", new Vector3(sx, 6.8f, 2.0f), new Vector3(0.45f, 13.6f, 2.8f), pal.CounterWood);

            // 3 illuminated tiers stocked with cute procedural plushies (head + ears + body).
            for (var tier = 0; tier < 3; tier++)
            {
                var sy = 3.2f + tier * 3.4f;
                Part(p, $"Shelf plank {tier + 1}", new Vector3(0f, sy, 2.0f), new Vector3(13.2f, 0.35f, 2.9f), pal.ShelfWhite);
                Part(p, $"Shelf LED {tier + 1}", new Vector3(0f, sy + 2.95f, 3.05f), new Vector3(12.6f, 0.18f, 0.18f),
                    tier == 1 ? pal.NeonCyan : pal.NeonGold, castShadows: false);

                for (var slot = 0; slot < 4; slot++)
                {
                    var px = -4.6f + slot * 3.06f;
                    if (Mathf.Abs(px) < 0.7f) px += px < 0f ? -0.55f : 0.55f;
                    var mat = pal.Plushies[(tier * 3 + slot) % pal.Plushies.Length];
                    BuildPlushie(p, $"Plush T{tier + 1}_{slot + 1}", new Vector3(px, sy + 0.18f, 2.0f), mat);
                }
            }

            // Canopy header with glowing "PRIZES" neon sign.
            Part(p, "Shelf canopy", new Vector3(0f, 14.2f, 1.6f), new Vector3(14.0f, 2.2f, 4.0f), pal.Wainscot);
            BuildNeonText(p, "Neon PRIZES", "PRIZES", new Vector3(0f, 14.2f, -0.55f), 0.72f, pal.NeonGold);
        }

        private static void BuildPlushie(Transform parent, string name, Vector3 basePos, Material bodyMat)
        {
            var g = Group(parent, name, basePos, Quaternion.identity);
            Part(g, "Body", new Vector3(0f, 0.85f, 0f), new Vector3(1.45f, 1.50f, 1.30f), bodyMat, PrimitiveType.Sphere, false);
            Part(g, "Head", new Vector3(0f, 1.85f, -0.05f), new Vector3(1.18f, 1.08f, 1.10f), bodyMat, PrimitiveType.Sphere, false);
            Part(g, "Ears", new Vector3(0f, 2.38f, 0f), new Vector3(1.25f, 0.42f, 0.42f), bodyMat, PrimitiveType.Sphere, false);
        }

        private static void BuildNeonSigns(Transform root, float floorY, Palette pal)
        {
            var signs = Group(root, "Neon signs");

            // Main hero neon sign "GAME ZONE" mounted on an overhead arch directly above STAR CATCHER's back edge
            // so the entire sign stays clearly in frame even at default 45-degree pitch when zoomed out.
            var mainSign = Group(signs, "Neon Sign GAME ZONE", new Vector3(0.2f, 17.6f, 9.2f), Quaternion.identity);
            Part(mainSign, "Support left", new Vector3(-12.5f, -5.5f, 0.35f), new Vector3(0.6f, 11f, 0.6f), pal.DarkMetal, castShadows: false);
            Part(mainSign, "Support right", new Vector3(12.5f, -5.5f, 0.35f), new Vector3(0.6f, 11f, 0.6f), pal.DarkMetal, castShadows: false);
            Part(mainSign, "Backing board", new Vector3(0f, 0f, 0.25f), new Vector3(31.5f, 6.2f, 0.45f), pal.DarkMetal, castShadows: false);
            // Glowing cyan border frame.
            Part(mainSign, "Frame top", new Vector3(0f, 3.0f, -0.05f), new Vector3(31.8f, 0.34f, 0.24f), pal.NeonCyan, castShadows: false);
            Part(mainSign, "Frame bottom", new Vector3(0f, -3.0f, -0.05f), new Vector3(31.8f, 0.34f, 0.24f), pal.NeonCyan, castShadows: false);
            Part(mainSign, "Frame left", new Vector3(-15.75f, 0f, -0.05f), new Vector3(0.34f, 6.3f, 0.24f), pal.NeonCyan, castShadows: false);
            Part(mainSign, "Frame right", new Vector3(15.75f, 0f, -0.05f), new Vector3(0.34f, 6.3f, 0.24f), pal.NeonCyan, castShadows: false);
            BuildNeonText(mainSign, "Letters GAME ZONE", "GAME ZONE", new Vector3(0f, 0f, -0.15f), 1.45f, pal.NeonMagenta);
        }

        // Renders crisp block neon letters from horizontal/vertical stroke segments (zero external fonts/textures).
        private static void BuildNeonText(Transform parent, string name, string text, Vector3 localPos, float scale, Material mat)
        {
            var g = Group(parent, name, localPos, Quaternion.identity);
            var step = 2.0f * scale;
            var totalW = (text.Length - 1) * step;
            var startX = -totalW * 0.5f;
            var thick = 0.26f * scale;
            var depth = 0.24f * scale;

            for (var i = 0; i < text.Length; i++)
            {
                var ch = text[i];
                if (ch == ' ') continue;
                var cx = startX + i * step;
                foreach (var seg in LetterSegments(ch))
                {
                    var p0 = new Vector3(cx + seg.x * scale, seg.y * scale, 0f);
                    var p1 = new Vector3(cx + seg.z * scale, seg.w * scale, 0f);
                    var mid = (p0 + p1) * 0.5f;
                    var delta = p1 - p0;
                    var len = delta.magnitude + thick * 0.6f;
                    var angle = Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg;
                    var bar = Part(g, $"Stroke {ch}", mid, new Vector3(len, thick, depth), mat, castShadows: false);
                    bar.localRotation = Quaternion.Euler(0f, 0f, angle);
                }
            }
        }

        // Normalized stroke segments (x0, y0, x1, y1) in [-0.65..0.65] x [-1..1] for readable neon block letters.
        private static IEnumerable<Vector4> LetterSegments(char c) => c switch
        {
            'A' => new[] { new Vector4(-0.6f, -1f, -0.6f, 1f), new Vector4(0.6f, -1f, 0.6f, 1f), new Vector4(-0.6f, 1f, 0.6f, 1f), new Vector4(-0.6f, 0f, 0.6f, 0f) },
            'C' => new[] { new Vector4(-0.6f, -1f, -0.6f, 1f), new Vector4(-0.6f, 1f, 0.6f, 1f), new Vector4(-0.6f, -1f, 0.6f, -1f) },
            'D' => new[] { new Vector4(-0.6f, -1f, -0.6f, 1f), new Vector4(-0.6f, 1f, 0.35f, 1f), new Vector4(0.35f, 1f, 0.6f, 0.55f), new Vector4(0.6f, 0.55f, 0.6f, -0.55f), new Vector4(0.6f, -0.55f, 0.35f, -1f), new Vector4(-0.6f, -1f, 0.35f, -1f) },
            'E' => new[] { new Vector4(-0.6f, -1f, -0.6f, 1f), new Vector4(-0.6f, 1f, 0.6f, 1f), new Vector4(-0.6f, 0f, 0.45f, 0f), new Vector4(-0.6f, -1f, 0.6f, -1f) },
            'G' => new[] { new Vector4(-0.6f, -1f, -0.6f, 1f), new Vector4(-0.6f, 1f, 0.6f, 1f), new Vector4(-0.6f, -1f, 0.6f, -1f), new Vector4(0.6f, -1f, 0.6f, 0f), new Vector4(0.05f, 0f, 0.6f, 0f) },
            'I' => new[] { new Vector4(0f, -1f, 0f, 1f), new Vector4(-0.5f, 1f, 0.5f, 1f), new Vector4(-0.5f, -1f, 0.5f, -1f) },
            'M' => new[] { new Vector4(-0.65f, -1f, -0.65f, 1f), new Vector4(0.65f, -1f, 0.65f, 1f), new Vector4(-0.65f, 1f, 0f, 0.05f), new Vector4(0.65f, 1f, 0f, 0.05f) },
            'N' => new[] { new Vector4(-0.6f, -1f, -0.6f, 1f), new Vector4(0.6f, -1f, 0.6f, 1f), new Vector4(-0.6f, 1f, 0.6f, -1f) },
            'O' => new[] { new Vector4(-0.6f, -1f, -0.6f, 1f), new Vector4(0.6f, -1f, 0.6f, 1f), new Vector4(-0.6f, 1f, 0.6f, 1f), new Vector4(-0.6f, -1f, 0.6f, -1f) },
            'P' => new[] { new Vector4(-0.6f, -1f, -0.6f, 1f), new Vector4(-0.6f, 1f, 0.6f, 1f), new Vector4(0.6f, 1f, 0.6f, 0.05f), new Vector4(-0.6f, 0.05f, 0.6f, 0.05f) },
            'R' => new[] { new Vector4(-0.6f, -1f, -0.6f, 1f), new Vector4(-0.6f, 1f, 0.6f, 1f), new Vector4(0.6f, 1f, 0.6f, 0.05f), new Vector4(-0.6f, 0.05f, 0.6f, 0.05f), new Vector4(0f, 0.05f, 0.6f, -1f) },
            'S' => new[] { new Vector4(-0.6f, 1f, 0.6f, 1f), new Vector4(-0.6f, 1f, -0.6f, 0f), new Vector4(-0.6f, 0f, 0.6f, 0f), new Vector4(0.6f, 0f, 0.6f, -1f), new Vector4(-0.6f, -1f, 0.6f, -1f) },
            'Z' => new[] { new Vector4(-0.6f, 1f, 0.6f, 1f), new Vector4(0.6f, 1f, -0.6f, -1f), new Vector4(-0.6f, -1f, 0.6f, -1f) },
            _ => Array.Empty<Vector4>(),
        };

        // Darkened toy-store shelving silhouettes along the outer edges to tie into GDD 8 (toy store after closing).
        private static void BuildToyStoreBackgroundShelves(Transform root, float floorY, Palette pal)
        {
            var store = Group(root, "Closed toy store backdrop");
            foreach (var x in new[] { -37f, 37f })
            {
                var shelf = Group(store, x < 0f ? "Toy shelf left" : "Toy shelf right", new Vector3(x, floorY, 12.8f), Quaternion.identity);
                Part(shelf, "Frame", new Vector3(0f, 7.5f, 0f), new Vector3(11.5f, 15f, 2.8f), pal.Wainscot, castShadows: false);
                for (var t = 0; t < 3; t++)
                {
                    var y = 3.2f + t * 4.2f;
                    Part(shelf, $"Plank {t + 1}", new Vector3(0f, y, -0.6f), new Vector3(11.0f, 0.35f, 2.4f), pal.CounterWood, castShadows: false);
                    for (var b = 0; b < 2; b++)
                    {
                        var bx = -2.4f + b * 4.8f;
                        Part(shelf, $"Toy box {t}_{b}", new Vector3(bx, y + 1.35f, -0.6f),
                            new Vector3(3.2f, 2.3f, 1.8f), pal.Plushies[(t * 2 + b) % pal.Plushies.Length], castShadows: false);
                    }
                }
            }
        }

        private static void BuildLighting(Scene scene, Transform root, float floorY)
        {
            // Dim the scene's existing Directional Light to cool after-hours moonlight / closed-store ambient.
            var dirLight = scene.GetRootGameObjects().Select(g => g.GetComponent<Light>()).FirstOrDefault(l => l != null && l.type == LightType.Directional);
            if (dirLight != null)
            {
                dirLight.color = new Color(0.56f, 0.62f, 0.96f);
                dirLight.intensity = 0.38f;
                dirLight.transform.rotation = Quaternion.Euler(48f, -32f, 0f);
            }

            // After-hours ambient lighting (cool twilight indigo, no bright skybox).
            RenderSettings.skybox = null;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.16f, 0.13f, 0.30f);
            RenderSettings.ambientEquatorColor = new Color(0.11f, 0.09f, 0.22f);
            RenderSettings.ambientGroundColor = new Color(0.06f, 0.05f, 0.12f);
            RenderSettings.fog = false;

            var lights = Group(root, "After-hours lighting");

            // Bright warm-white interior lights inside STAR CATCHER so fighters, stands, and boards stay crisp & readable.
            AddPointLight(lights, "STAR CATCHER Interior Key", new Vector3(0f, 7.6f, -0.5f),
                new Color(1.0f, 0.97f, 0.92f), 55f, 22f);
            AddPointLight(lights, "STAR CATCHER Interior Front Fill", new Vector3(0f, 5.2f, -6.2f),
                new Color(1.0f, 0.95f, 0.98f), 28f, 17f);

            // Soft hero marquee accent so the STAR CATCHER title pops in after-hours lighting.
            AddPointLight(lights, "STAR CATCHER Marquee Glow", new Vector3(0.2f, 15.2f, -15.5f),
                new Color(1.0f, 0.84f, 0.98f), 26f, 20f);

            // Colored neon bounce lights in the arcade around STAR CATCHER (no shadows for high FPS).
            AddPointLight(lights, "Neon Sign Magenta Glow", new Vector3(0.2f, 19.5f, 9.0f),
                NeonMagenta, 42f, 34f);
            AddPointLight(lights, "Arcade Left Cyan Glow", new Vector3(-16.5f, floorY + 16.0f, -18.5f),
                NeonCyan, 28f, 34f);
            AddPointLight(lights, "Prize Counter Warm Glow", new Vector3(17.5f, floorY + 14.0f, -14.5f),
                NeonGold, 36f, 32f);
        }

        private static void AddPointLight(Transform parent, string name, Vector3 pos, Color color, float intensity, float range)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = LightShadows.None;
        }

        private static void ConfigurePostProcessing(Scene scene, Camera mainCamera)
        {
            if (mainCamera != null)
            {
                mainCamera.clearFlags = CameraClearFlags.SolidColor;
                mainCamera.backgroundColor = new Color(0.03f, 0.02f, 0.08f);
                var data = mainCamera.GetUniversalAdditionalCameraData();
                if (data != null) data.renderPostProcessing = true;
            }

            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(VolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, VolumeProfilePath);
            }
            profile.components.RemoveAll(c => c == null);

            var bloom = EnsureOverride<Bloom>(profile);
            bloom.active = true;
            bloom.threshold.Override(0.95f);
            bloom.intensity.Override(0.55f);
            bloom.scatter.Override(0.65f);
            bloom.clamp.Override(8f);
            EditorUtility.SetDirty(bloom);

            var tone = EnsureOverride<Tonemapping>(profile);
            tone.active = true;
            tone.mode.Override(TonemappingMode.Neutral);
            EditorUtility.SetDirty(tone);

            var vignette = EnsureOverride<Vignette>(profile);
            vignette.active = true;
            vignette.intensity.Override(0.16f);
            vignette.smoothness.Override(0.45f);
            EditorUtility.SetDirty(vignette);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();

            var volGo = new GameObject(VolumeRootName);
            SceneManager.MoveGameObjectToScene(volGo, scene);
            var vol = volGo.AddComponent<Volume>();
            vol.isGlobal = true;
            vol.priority = 10f;
            vol.sharedProfile = profile;
        }

        private static T EnsureOverride<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet<T>(out var component))
                component = profile.Add<T>(true);
            if (!AssetDatabase.Contains(component))
                AssetDatabase.AddObjectToAsset(component, profile);
            component.hideFlags = HideFlags.HideInHierarchy;
            return component;
        }

        private static void SyncLobbyProfileZoom()
        {
            var profile = AssetDatabase.LoadAssetAtPath<SquishyBump.Core.LobbyProfile>(LobbyProfilePath);
            if (profile == null) return;
            var so = new SerializedObject(profile);
            var changed = false;
            var maxProp = so.FindProperty("cameraZoomMax");
            if (maxProp != null && !Mathf.Approximately(maxProp.floatValue, 7.0f)) { maxProp.floatValue = 7.0f; changed = true; }
            var stepProp = so.FindProperty("cameraZoomStepScale");
            if (stepProp != null && !Mathf.Approximately(stepProp.floatValue, 1.5f)) { stepProp.floatValue = 1.5f; changed = true; }
            if (changed)
            {
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(profile);
            }
        }

        private static Palette LoadOrCreateMaterials()
        {
            var lit = Shader.Find("Universal Render Pipeline/Lit")
                ?? throw new InvalidOperationException("Missing URP Lit shader.");

            var carpetTex = EnsureCarpetTexture();
            var carpet = EnsureLitMat("ArcadeCarpet", lit, Color.white, 0.12f, 0f);
            carpet.SetTexture("_BaseMap", carpetTex);
            carpet.SetTextureScale("_BaseMap", new Vector2(24f, 16f));
            EditorUtility.SetDirty(carpet);

            return new Palette
            {
                Carpet = carpet,
                Wall = EnsureLitMat("ArcadeWall", lit, new Color(0.11f, 0.08f, 0.24f), 0.18f, 0f),
                Wainscot = EnsureLitMat("ArcadeWainscot", lit, new Color(0.07f, 0.05f, 0.15f), 0.25f, 0.1f),
                Ceiling = EnsureLitMat("ArcadeCeiling", lit, new Color(0.05f, 0.04f, 0.12f), 0.1f, 0f),
                DarkMetal = EnsureLitMat("ArcadeDarkMetal", lit, new Color(0.10f, 0.11f, 0.16f), 0.55f, 0.45f),
                Glass = EnsureGlassMat("ArcadeGlass", lit),
                CounterWood = EnsureLitMat("ArcadeCounterWood", lit, new Color(0.28f, 0.18f, 0.34f), 0.35f, 0.05f),
                ShelfWhite = EnsureLitMat("ArcadeTrimCream", lit, new Color(0.92f, 0.89f, 0.96f), 0.3f, 0f),
                ClawMint = EnsureLitMat("ArcadeClawMint", lit, new Color(0.20f, 0.76f, 0.66f), 0.48f, 0.05f),
                ClawCoral = EnsureLitMat("ArcadeClawCoral", lit, new Color(0.96f, 0.44f, 0.38f), 0.48f, 0.05f),
                ClawSky = EnsureLitMat("ArcadeClawSky", lit, new Color(0.25f, 0.62f, 0.96f), 0.48f, 0.05f),
                CabCobalt = EnsureLitMat("ArcadeCabCobalt", lit, new Color(0.14f, 0.24f, 0.54f), 0.42f, 0.1f),
                CabCrimson = EnsureLitMat("ArcadeCabCrimson", lit, new Color(0.48f, 0.12f, 0.34f), 0.42f, 0.1f),
                CabTeal = EnsureLitMat("ArcadeCabTeal", lit, new Color(0.10f, 0.38f, 0.46f), 0.45f, 0.15f),
                CabIndigo = EnsureLitMat("ArcadeCabIndigo", lit, new Color(0.22f, 0.14f, 0.48f), 0.42f, 0.1f),
                NeonMagenta = EnsureEmissiveMat("ArcadeNeonMagenta", lit, NeonMagenta, 2.5f),
                NeonCyan = EnsureEmissiveMat("ArcadeNeonCyan", lit, NeonCyan, 2.4f),
                NeonGold = EnsureEmissiveMat("ArcadeNeonGold", lit, NeonGold, 2.3f),
                NeonLime = EnsureEmissiveMat("ArcadeNeonLime", lit, NeonLime, 2.3f),
                ScreenCyan = EnsureEmissiveMat("ArcadeScreenCyan", lit, new Color(0.25f, 0.85f, 0.98f), 1.9f),
                ScreenMagenta = EnsureEmissiveMat("ArcadeScreenMagenta", lit, new Color(0.98f, 0.32f, 0.72f), 1.9f),
                ScreenGold = EnsureEmissiveMat("ArcadeScreenGold", lit, new Color(1.0f, 0.74f, 0.24f), 1.9f),
                ScreenLime = EnsureEmissiveMat("ArcadeScreenLime", lit, new Color(0.42f, 0.96f, 0.46f), 1.9f),
                Plushies = new[]
                {
                    EnsureLitMat("ArcadePlushPink", lit, new Color(0.98f, 0.62f, 0.76f), 0.15f, 0f),
                    EnsureLitMat("ArcadePlushYellow", lit, new Color(0.99f, 0.86f, 0.42f), 0.15f, 0f),
                    EnsureLitMat("ArcadePlushMint", lit, new Color(0.55f, 0.90f, 0.72f), 0.15f, 0f),
                    EnsureLitMat("ArcadePlushBlue", lit, new Color(0.56f, 0.78f, 0.98f), 0.15f, 0f),
                    EnsureLitMat("ArcadePlushPeach", lit, new Color(0.98f, 0.72f, 0.50f), 0.15f, 0f),
                },
            };
        }

        // Generates a seamless 256x256 retro arcade carpet pattern (stars, diamonds, neon confetti on deep indigo).
        private static Texture2D EnsureCarpetTexture()
        {
            var existing = AssetDatabase.LoadAssetAtPath<Texture2D>(CarpetTexPath);
            if (existing != null) return existing;

            const int size = 256;
            var tex = new Texture2D(size, size, TextureFormat.RGBA32, true);
            var bg = new Color(0.09f, 0.06f, 0.21f);
            var bgAlt = new Color(0.12f, 0.08f, 0.27f);
            var pixels = new Color[size * size];

            for (var y = 0; y < size; y++)
            for (var x = 0; x < size; x++)
            {
                // Subtle diagonal weave base.
                var weave = ((x + y) / 16) % 2 == 0 ? bg : bgAlt;
                pixels[y * size + x] = weave;
            }

            void Dot(int cx, int cy, int r, Color c)
            {
                for (var dy = -r; dy <= r; dy++)
                for (var dx = -r; dx <= r; dx++)
                {
                    if (dx * dx + dy * dy > r * r) continue;
                    var px = (cx + dx + size) % size;
                    var py = (cy + dy + size) % size;
                    pixels[py * size + px] = c;
                }
            }

            void Star(int cx, int cy, int r, Color c)
            {
                for (var dy = -r; dy <= r; dy++)
                for (var dx = -r; dx <= r; dx++)
                {
                    var ax = Mathf.Abs(dx);
                    var ay = Mathf.Abs(dy);
                    if ((ax <= 2 && ay <= r) || (ay <= 2 && ax <= r) || (ax + ay <= r * 0.55f))
                    {
                        var px = (cx + dx + size) % size;
                        var py = (cy + dy + size) % size;
                        pixels[py * size + px] = c;
                    }
                }
            }

            void Diamond(int cx, int cy, int r, Color c)
            {
                for (var dy = -r; dy <= r; dy++)
                for (var dx = -r; dx <= r; dx++)
                {
                    if (Mathf.Abs(dx) + Mathf.Abs(dy) > r) continue;
                    var px = (cx + dx + size) % size;
                    var py = (cy + dy + size) % size;
                    pixels[py * size + px] = c;
                }
            }

            // Deterministic arcade motif placement (zero RNG).
            Star(42, 48, 12, NeonMagenta * 0.85f);
            Star(174, 168, 13, NeonCyan * 0.85f);
            Star(200, 52, 9, NeonGold * 0.85f);
            Star(64, 196, 10, NeonGold * 0.85f);
            Diamond(118, 96, 9, NeonCyan * 0.75f);
            Diamond(228, 132, 8, NeonMagenta * 0.75f);
            Diamond(24, 136, 7, NeonLime * 0.75f);
            Diamond(132, 224, 9, NeonMagenta * 0.75f);
            Dot(96, 32, 5, NeonLime * 0.8f);
            Dot(156, 124, 5, NeonGold * 0.8f);
            Dot(32, 232, 5, NeonCyan * 0.8f);
            Dot(220, 212, 6, NeonLime * 0.8f);

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(CarpetTexPath, tex.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(tex);
            AssetDatabase.ImportAsset(CarpetTexPath, ImportAssetOptions.ForceUpdate);

            if (AssetImporter.GetAtPath(CarpetTexPath) is TextureImporter imp)
            {
                imp.wrapMode = TextureWrapMode.Repeat;
                imp.filterMode = FilterMode.Bilinear;
                imp.SaveAndReimport();
            }

            return AssetDatabase.LoadAssetAtPath<Texture2D>(CarpetTexPath);
        }

        private static Material EnsureLitMat(string name, Shader shader, Color color, float smoothness, float metallic)
        {
            var path = $"{ArtDir}/{name}.mat";
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.shader = shader;
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureEmissiveMat(string name, Shader shader, Color color, float hdrIntensity)
        {
            var mat = EnsureLitMat(name, shader, color, 0.35f, 0f);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", color * hdrIntensity);
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureGlassMat(string name, Shader shader)
        {
            var mat = EnsureLitMat(name, shader, new Color(0.76f, 0.90f, 1.0f, 0.22f), 0.92f, 0.05f);
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
            mat.SetInt("_SrcBlend", (int)BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Transform Group(Transform parent, string name, Vector3 localPos = default, Quaternion? localRot = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            if (localRot.HasValue) go.transform.localRotation = localRot.Value;
            return go.transform;
        }

        private static Transform Part(Transform parent, string name, Vector3 localPos, Vector3 localScale,
            Material material, PrimitiveType primitive = PrimitiveType.Cube, bool castShadows = true)
        {
            var go = GameObject.CreatePrimitive(primitive);
            go.name = name;
            var col = go.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;
            go.transform.localScale = localScale;
            var r = go.GetComponent<Renderer>();
            r.sharedMaterial = material;
            r.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go.transform;
        }

        private static void EnsureFolder(string assetPath)
        {
            var parts = assetPath.Split('/');
            var current = parts[0];
            for (var i = 1; i < parts.Length; i++)
            {
                var next = $"{current}/{parts[i]}";
                if (!AssetDatabase.IsValidFolder(next))
                    AssetDatabase.CreateFolder(current, parts[i]);
                current = next;
            }
        }
    }
}
