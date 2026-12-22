using System;
using System.Collections.Generic;
using System.Linq;
using SquishyBump.Core;

namespace SquishyBump.Hazards
{
    public enum IceStage { Solid, Cracking, Fallen, Fading, PermanentHole }

    /// <summary>Bản sao balance theo tick; dùng cùng dữ liệu SO trên host và trong test.</summary>
    public readonly struct IceRules
    {
        public readonly int Rings, MinimumSolid, WaveTicks, CrackTicks, ReturnTicks, FadeTicks;
        public readonly int PhaseTwoTicks, PhaseThreeTicks, FirstCount, SecondCount, ThirdCount;
        public readonly int OverdriveStartTick, OverdriveMinimumSolid, OverdriveWaveTicks;
        public readonly double FighterWeight;
        public IceRules(int rings, int minimumSolid, int waveTicks, int crackTicks, int returnTicks,
            int fadeTicks, int phaseTwoTicks, int phaseThreeTicks, int firstCount, int secondCount,
            int thirdCount, double fighterWeight, int overdriveStartTick = int.MaxValue,
            int overdriveMinimumSolid = -1, int overdriveWaveTicks = -1)
        {
            if (rings < 1 || minimumSolid < 1 || minimumSolid > 1 + 3 * rings * (rings + 1) ||
                waveTicks < 1 || crackTicks < 1 || returnTicks < 1 || fadeTicks < 1 ||
                phaseTwoTicks < 0 || phaseThreeTicks < phaseTwoTicks || firstCount < 1 ||
                secondCount < 1 || thirdCount < 1 || fighterWeight < 0)
                throw new ArgumentOutOfRangeException(nameof(rings), "Invalid H06 configuration.");
            Rings = rings; MinimumSolid = minimumSolid; WaveTicks = waveTicks; CrackTicks = crackTicks;
            ReturnTicks = returnTicks; FadeTicks = fadeTicks; PhaseTwoTicks = phaseTwoTicks;
            PhaseThreeTicks = phaseThreeTicks; FirstCount = firstCount; SecondCount = secondCount;
            ThirdCount = thirdCount; FighterWeight = fighterWeight;
            OverdriveStartTick = overdriveStartTick;
            OverdriveMinimumSolid = overdriveMinimumSolid > 0 ? overdriveMinimumSolid : minimumSolid;
            OverdriveWaveTicks = overdriveWaveTicks > 0 ? overdriveWaveTicks : waveTicks;
        }
        public static IceRules FromProfile(IceProfile p, float dt, bool chaos = false)
        {
            int T(float seconds) => Math.Max(1, (int)Math.Round(seconds / dt));
            return new IceRules(chaos ? p.ChaosRings : p.Rings, p.MinimumSolid, T(chaos ? p.ChaosWaveSeconds : p.WaveSeconds),
                T(p.CrackSeconds), T(p.ReturnSeconds), T(p.FadeSeconds),
                T(chaos ? p.ChaosPhaseSeconds : p.SecondPhaseSeconds),
                chaos ? int.MaxValue : T(p.ThirdPhaseSeconds), p.FirstWaveCount,
                p.SecondWaveCount, p.ThirdWaveCount, p.FighterWeight,
                T(p.OverdriveStartSeconds), p.OverdriveMinimumSolid,
                T(chaos ? p.OverdriveChaosWaveSeconds : p.OverdriveWaveSeconds));
        }
        public int WaveCount(int tick) => tick < PhaseTwoTicks ? FirstCount : tick < PhaseThreeTicks ? SecondCount : ThirdCount;
        public int MinSolidAt(int tick) => tick >= OverdriveStartTick ? OverdriveMinimumSolid : MinimumSolid;
        public int WaveIntervalAt(int tick) => tick >= OverdriveStartTick ? OverdriveWaveTicks : WaveTicks;
    }

    /// <summary>H06 thuần dữ liệu. Chỉ App/host gọi Step; client nhận từng chuyển trạng thái.</summary>
    public sealed class IceField
    {
        public readonly struct Hex
        {
            public readonly int Q, R;
            public Hex(int q, int r) { Q = q; R = r; }
        }
        private static readonly (int q, int r)[] Directions = { (1, 0), (0, 1), (-1, 1), (-1, 0), (0, -1), (1, -1) };
        private readonly IceRules rules;
        private readonly Random random;
        private readonly IceStage[] stages;
        private readonly int[] changedAt;
        private readonly int[][] neighbours;
        private int nextWave, lastTick;
        public IReadOnlyList<Hex> Cells { get; }
        public int Count => stages.Length;
        public event Action<int, IceStage, int> Changed;
        public IceStage Stage(int index) => stages[index];
        public void MarkPermanentHole(int index) => Set(index, IceStage.PermanentHole, lastTick);
        // H01 on the ice: a dropped ring removes its cells for good and the solid floor the rules keep shrinks with it.
        private int ringBase, ringRemoved;
        public void MarkRingDropped(int index)
        {
            if (stages[index] == IceStage.PermanentHole) return;
            if (ringRemoved == 0) ringBase = stages.Count(s => s != IceStage.PermanentHole);
            ringRemoved++;
            Set(index, IceStage.PermanentHole, lastTick);
        }
        // A drop leaves the remaining floor whole: tiles still fallen or cracking come back at once (a tile
        // with a fighter in it only fades, and returns when it is free), so no island is left cut off.
        public void RestoreAfterRing(Func<int, bool> overlaps)
        {
            for (var i = 0; i < Count; i++)
            {
                var stage = stages[i];
                if (stage == IceStage.Solid || stage == IceStage.PermanentHole) continue;
                if (overlaps(i)) { if (stage != IceStage.Fading) Set(i, IceStage.Fading, lastTick); }
                else Set(i, IceStage.Solid, lastTick);
            }
        }

        private int ScaledMinimum(int minimumSolid) => ringRemoved == 0 ? minimumSolid
            : Math.Max(1, (int)Math.Ceiling(minimumSolid * (double)(ringBase - ringRemoved) / ringBase));
        public int ChangedAt(int index) => changedAt[index];
        public int SolidCount => stages.Count(s => s == IceStage.Solid || s == IceStage.Cracking);
        // Ô nứt đã được dự trữ để cả nhóm rụng không làm mất liên thông.
        public int ReservedSolidCount => stages.Count(s => s == IceStage.Solid);

        public IceField(IceRules config, uint seed)
        {
            rules = config; random = new Random(unchecked((int)seed)); nextWave = rules.WaveTicks;
            var cells = new List<Hex>();
            for (var q = -rules.Rings; q <= rules.Rings; q++)
                for (var r = Math.Max(-rules.Rings, -q - rules.Rings); r <= Math.Min(rules.Rings, -q + rules.Rings); r++)
                    cells.Add(new Hex(q, r));
            Cells = cells.AsReadOnly(); stages = new IceStage[cells.Count]; changedAt = new int[cells.Count];
            var lookup = cells.Select((h, i) => (h, i)).ToDictionary(x => (x.h.Q, x.h.R), x => x.i);
            neighbours = cells.Select(h => Directions.Select(d => (h.Q + d.q, h.R + d.r))
                .Where(lookup.ContainsKey).Select(p => lookup[p]).ToArray()).ToArray();
        }

        public void Step(int tick, Func<int, int> standingFighters, Func<int, bool> overlaps)
        {
            if (tick <= lastTick) return;
            lastTick = tick;
            for (var i = 0; i < Count; i++)
            {
                var age = tick - changedAt[i];
                if (stages[i] == IceStage.Cracking && age >= rules.CrackTicks) Set(i, IceStage.Fallen, tick);
                else if (stages[i] == IceStage.Fallen && age >= rules.ReturnTicks) Set(i, IceStage.Fading, tick);
                else if (stages[i] == IceStage.Fading && age >= rules.FadeTicks && !overlaps(i) &&
                    neighbours[i].Any(n => stages[n] == IceStage.Solid)) Set(i, IceStage.Solid, tick);
            }
            if (tick == rules.OverdriveStartTick)
                nextWave = Math.Min(nextWave, tick + rules.OverdriveWaveTicks);
            if (tick < nextWave) return;
            nextWave = tick + rules.WaveIntervalAt(tick);
            var minSolid = ScaledMinimum(rules.MinSolidAt(tick));
            var candidates = Enumerable.Range(0, Count).Where(i => stages[i] == IceStage.Solid).ToList();
            var picked = 0;
            while (picked < rules.WaveCount(tick) && candidates.Count > 0 && ReservedSolidCount > minSolid)
            {
                double Weight(int i) => 1 + rules.FighterWeight * Math.Max(0, standingFighters(i));
                var roll = random.NextDouble() * candidates.Sum(Weight);
                var index = candidates[candidates.Count - 1];
                foreach (var c in candidates) { roll -= Weight(c); if (roll < 0) { index = c; break; } }
                candidates.Remove(index);
                if (!CanRemove(index)) continue;
                Set(index, IceStage.Cracking, tick); picked++;
            }
        }

        // Toàn bộ sàn được giữ liên thông từ trạng thái ban đầu, mạnh hơn kiểm tra từng ô riêng lẻ.
        public bool CanRemove(int index)
        {
            if (stages[index] != IceStage.Solid || ReservedSolidCount <= ScaledMinimum(rules.MinSolidAt(lastTick))) return false;
            return Connected(i => i != index && stages[i] == IceStage.Solid);
        }
        public bool SolidConnected(bool reserveCracks = false) => Connected(i => stages[i] == IceStage.Solid ||
            (!reserveCracks && stages[i] == IceStage.Cracking));
        private bool Connected(Func<int, bool> included)
        {
            var total = 0; var first = -1;
            for (var i = 0; i < Count; i++) if (included(i)) { total++; first = i; }
            if (first < 0) return false;
            var seen = new HashSet<int> { first }; var queue = new Queue<int>(); queue.Enqueue(first);
            while (queue.Count > 0)
                foreach (var n in neighbours[queue.Dequeue()]) if (included(n) && seen.Add(n)) queue.Enqueue(n);
            return seen.Count == total;
        }
        private void Set(int index, IceStage stage, int tick)
        {
            stages[index] = stage; changedAt[index] = tick; Changed?.Invoke(index, stage, tick);
        }
    }
}
