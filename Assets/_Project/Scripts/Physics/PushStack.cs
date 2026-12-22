using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.Physics
{
    /// <summary>
    /// Heavy's stacking push (D129, GDD 6.2): every landed non-dash hit on the same target inside the window
    /// adds <see cref="ClassProfile.PushStackStep"/> to the next hit, up to <see cref="ClassProfile.PushStackMax"/>.
    /// A new target or an expired window starts again at zero. Pure and host-side only.
    /// </summary>
    public struct PushStack
    {
        private ulong target;
        private int hits;
        private int lastTick;

        /// <summary>Extra impact (0.05 = +5%) the next push on <paramref name="targetId"/> receives.</summary>
        public readonly float Bonus(ClassProfile fighter, ulong targetId, int tick, float fixedDeltaTime)
        {
            if (fighter == null || fighter.PushStackStep <= 0f || hits == 0 || target != targetId
                || tick - lastTick > Mathf.RoundToInt(fighter.PushStackWindowSeconds / fixedDeltaTime)) return 0f;
            return Mathf.Min(hits * fighter.PushStackStep, fighter.PushStackMax);
        }

        /// <summary>A push of at least the hit threshold landed on <paramref name="targetId"/>.</summary>
        public void Record(ClassProfile fighter, ulong targetId, int tick, float fixedDeltaTime)
        {
            if (fighter == null || fighter.PushStackStep <= 0f) return;
            var sameTarget = hits > 0 && target == targetId
                && tick - lastTick <= Mathf.RoundToInt(fighter.PushStackWindowSeconds / fixedDeltaTime);
            hits = sameTarget ? hits + 1 : 1;
            target = targetId;
            lastTick = tick;
        }

        public void Clear() => this = default;

        public readonly bool Targets(ulong id) => hits > 0 && target == id;
    }
}
