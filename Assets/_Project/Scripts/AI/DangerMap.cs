using System;
using System.Collections.Generic;
using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.AI
{
    /// <summary>Lưới 1 m, GDD A.4. Một lần dựng ở mỗi quyết định từ ảnh chụp cảm nhận.</summary>
    public sealed class DangerMap
    {
        public const int MaximumSide = 44; // covers the L5 arena radius (19.5 m)
        private readonly float[] danger;
        private readonly bool[] walkable;
        public int Width { get; }
        public int Height { get; }
        public int Count => danger.Length;
        public Vector2 Origin { get; }
        public float this[int index] => danger[index];
        public bool Walkable(int index) => index >= 0 && index < Count && walkable[index];

        public DangerMap(IBotNavigationSnapshot snapshot, float edgeMargin,
            BotAwareness awareness, float iceMarginMultiplier = 1f, float warningAgeSeconds = 0, float boxClearance = 0)
        {
            if (snapshot == null) throw new ArgumentNullException(nameof(snapshot));
            if (snapshot.Width < 1 || snapshot.Height < 1 || snapshot.Width > MaximumSide ||
                snapshot.Height > MaximumSide || !Finite(edgeMargin) || edgeMargin <= 0 ||
                !Finite(iceMarginMultiplier) || iceMarginMultiplier < 1 || !Finite(warningAgeSeconds) || warningAgeSeconds < 0)
                throw new ArgumentOutOfRangeException(nameof(snapshot));
            Width = snapshot.Width; Height = snapshot.Height; Origin = snapshot.Origin;
            danger = new float[Width * Height]; walkable = new bool[Count];
            // Per warning, once: its yaw trig, its bounding circle and the danger it adds. The cell loop then only
            // runs the exact shape test on cells inside the circle (most cells are far from every warning).
            var live = new List<Prepared>();
            foreach (var warning in snapshot.Warnings)
                if ((warning.Awareness & awareness) != 0)
                    live.Add(new Prepared(Padded(warning, boxClearance), Mathf.Clamp01(1 - (warning.SecondsUntilImpact - warningAgeSeconds) / 2f)));
            for (var i = 0; i < Count; i++)
            {
                var cell = snapshot.Cell(i);
                if (!Finite(cell.EdgeDistance) || cell.EdgeDistance < 0)
                    throw new ArgumentException("Edge distance must be finite and non-negative.");
                walkable[i] = cell.Walkable;
                var margin = edgeMargin * (cell.Ice ? iceMarginMultiplier : 1f);
                var value = cell.Walkable ? Mathf.Clamp01(1 - cell.EdgeDistance / margin) : 1f;
                var x = Origin.x + i % Width; var z = Origin.y + i / Width;
                foreach (var warning in live)
                    if (warning.Contains(x, z)) value = Mathf.Max(value, warning.Danger);
                danger[i] = value;
            }
        }

        // A box is solid: a body whose centre passes beside it still hits it.
        private static BotHazardWarning Padded(BotHazardWarning w, float clearance) =>
            clearance <= 0 || w.Awareness != BotAwareness.ObstacleBoxes || w.Shape != BotHazardShape.Box ? w :
                new BotHazardWarning(w.Awareness, w.Shape, w.Center, w.Size + Vector2.one * clearance, w.YawDegrees,
                    w.SecondsUntilImpact, w.TopMeters);

        private readonly struct Prepared
        {
            private readonly BotHazardWarning warning;
            private readonly float reachSquared;
            public readonly float Danger;
            public Prepared(BotHazardWarning source, float danger)
            {
                warning = source; Danger = danger;
                var s = source.Size;
                var reach = source.Shape == BotHazardShape.Annulus ? s.y
                    : source.Shape == BotHazardShape.Box ? s.magnitude : s.x;
                reachSquared = reach * reach;
            }
            public bool Contains(float x, float z)
            {
                var dx = x - warning.Center.x; var dz = z - warning.Center.y;
                // Outside the bounding circle of every shape: the exact test would also say no.
                if (dx * dx + dz * dz > reachSquared) return false;
                return DangerMap.Contains(warning, new Vector3(x, 0, z));
            }
        }

        public int Index(int x, int z) => x < 0 || z < 0 || x >= Width || z >= Height ? -1 : z * Width + x;
        public int CellAt(Vector3 position) => Index(Mathf.RoundToInt(position.x - Origin.x),
            Mathf.RoundToInt(position.z - Origin.y));
        public Vector3 Position(int index) => new(Origin.x + index % Width, 0, Origin.y + index / Width);

        public static bool Contains(BotHazardWarning warning, Vector3 point)
        {
            var delta = new Vector2(point.x, point.z) - warning.Center;
            var yaw = warning.YawDegrees * Mathf.Deg2Rad;
            var local = new Vector2(Mathf.Cos(yaw) * delta.x - Mathf.Sin(yaw) * delta.y,
                Mathf.Sin(yaw) * delta.x + Mathf.Cos(yaw) * delta.y);
            switch (warning.Shape)
            {
                case BotHazardShape.Circle: return delta.sqrMagnitude <= warning.Size.x * warning.Size.x;
                case BotHazardShape.Annulus:
                    return delta.sqrMagnitude >= warning.Size.x * warning.Size.x &&
                        delta.sqrMagnitude <= warning.Size.y * warning.Size.y;
                case BotHazardShape.Box:
                    return Mathf.Abs(local.x) <= warning.Size.x && Mathf.Abs(local.y) <= warning.Size.y;
                case BotHazardShape.Cone:
                    return delta.sqrMagnitude <= warning.Size.x * warning.Size.x &&
                        (delta.sqrMagnitude < 0.000001f || local.y / delta.magnitude >= Mathf.Cos(warning.Size.y * Mathf.Deg2Rad));
                case BotHazardShape.Hex:
                    return Mathf.Abs(local.x) <= warning.Size.x / 2f && Mathf.Abs(local.y) <=
                        warning.Size.x / Mathf.Sqrt(3f) - Mathf.Abs(local.x) / Mathf.Sqrt(3f);
                default: return false;
            }
        }
        /// <summary>Biên bảo thủ cho footprint quả khi chọn điểm đứng; cost lưới vẫn theo A.4.</summary>
        public static bool ContainsExpanded(BotHazardWarning warning, Vector3 point, float padding)
        {
            if (padding <= 0) return Contains(warning, point);
            var size = warning.Size;
            switch (warning.Shape)
            {
                case BotHazardShape.Circle: size.x += padding; break;
                case BotHazardShape.Annulus: size = new Vector2(Mathf.Max(0, size.x - padding), size.y + padding); break;
                case BotHazardShape.Box: size += Vector2.one * padding; break;
                case BotHazardShape.Hex: size.x += 2 * padding; break;
                case BotHazardShape.Cone:
                    var distance = Vector2.Distance(new Vector2(point.x, point.z), warning.Center);
                    if (distance <= padding) return true;
                    size.x += padding;
                    size.y = Mathf.Min(180, size.y + Mathf.Asin(padding / distance) * Mathf.Rad2Deg);
                    break;
            }
            return Contains(new BotHazardWarning(warning.Awareness, warning.Shape, warning.Center,
                size, warning.YawDegrees, warning.SecondsUntilImpact), point);
        }
        private static bool Finite(float value) => !float.IsNaN(value) && !float.IsInfinity(value);
    }
}
