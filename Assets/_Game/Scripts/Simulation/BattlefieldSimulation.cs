using System;

namespace EternalSky.Simulation
{
    /// <summary>
    /// Owns every soldier in a battle in one contiguous array. Systems added in later phases
    /// (movement, combat, AI) should iterate this array in batches rather than use per-soldier Updates.
    /// </summary>
    public sealed class BattlefieldSimulation
    {
        private SoldierState[] soldiers;
        private int nextSoldierId = 1;

        public BattlefieldSimulation(MapBounds bounds, int initialCapacity = 256)
        {
            Bounds = bounds;
            soldiers = new SoldierState[Math.Max(1, initialCapacity)];
        }

        public MapBounds Bounds { get; }

        public int SoldierCount { get; private set; }

        /// <summary>Allocation-free view of the soldiers. Do not hold it across AddSoldier calls.</summary>
        public ReadOnlySpan<SoldierState> Soldiers => new ReadOnlySpan<SoldierState>(soldiers, 0, SoldierCount);

        /// <summary>Adds a soldier, clamped to the map, and returns its unique ID.</summary>
        public int AddSoldier(SoldierState soldier)
        {
            if (SoldierCount == soldiers.Length)
            {
                Array.Resize(ref soldiers, soldiers.Length * 2);
            }

            soldier.Id = nextSoldierId++;
            soldier.Position = Bounds.Clamp(soldier.Position);
            soldiers[SoldierCount++] = soldier;
            return soldier.Id;
        }
    }
}
