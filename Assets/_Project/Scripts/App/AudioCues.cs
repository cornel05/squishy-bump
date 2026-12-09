using System.Collections.Generic;
using System.Linq;
using SquishyBump.Core;
using UnityEngine;

namespace SquishyBump.App
{
    /// <summary>
    /// Sounds a peer can work out from what the host already replicates (no new messages): lobby changes, and
    /// bumps on a client, which has no hit event.
    /// </summary>
    public static class AudioCues
    {
        /// <summary>Cues between two lobby states; <paramref name="picked"/> is true when the local fighter changed.</summary>
        public static List<UiCue> Lobby(LobbyState before, LobbyState after, ulong localId, int tickRate, out bool picked)
        {
            var cues = new List<UiCue>();
            picked = false;
            if (before == null || after == null) return cues;
            var old = before.Players.ToDictionary(p => p.Id);
            if (after.Players.Any(p => !old.ContainsKey(p.Id))) cues.Add(UiCue.Join);
            if (after.Players.Any(p => old.TryGetValue(p.Id, out var o) && o.Ready != p.Ready)) cues.Add(UiCue.Ready);
            picked = after.Players.Any(p => p.Id == localId && p.Fruit >= 0 &&
                (!old.TryGetValue(p.Id, out var o) || o.Fruit != p.Fruit));
            var seconds = (after.RemainingTicks + tickRate - 1) / tickRate;
            if (after.Started && !before.Started) cues.Add(UiCue.Go);
            else if (seconds > 0 && seconds != (before.RemainingTicks + tickRate - 1) / tickRate) cues.Add(UiCue.Tick);
            return cues;
        }

        /// <summary>
        /// Impulse (N·s) of a probable bump on <paramref name="velocity"/>'s fighter, or 0: its horizontal velocity
        /// jumped between two snapshots while another fighter touched it.
        /// </summary>
        public static float BumpImpulse(Vector3 position, Vector3 velocityBefore, Vector3 velocity, float mass,
            Vector3 other, float contactDistance, float minImpulse)
        {
            var apart = other - position;
            var change = velocity - velocityBefore;
            apart.y = change.y = 0f;
            if (apart.magnitude > contactDistance) return 0f;
            var impulse = change.magnitude * mass;
            return impulse >= minImpulse ? impulse : 0f;
        }
    }
}
