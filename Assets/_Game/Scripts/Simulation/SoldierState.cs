using UnityEngine;

namespace EternalSky.Simulation
{
    /// <summary>
    /// Authoritative data for one soldier. Plain values only: no GameObjects, materials or animation,
    /// so the same state can later drive AI players, replays, networking and a dedicated server.
    /// </summary>
    public struct SoldierState
    {
        /// <summary>Assigned by <see cref="BattlefieldSimulation"/>; never reused within a battle.</summary>
        public int Id;

        public int PlayerId;
        public int TeamId;
        public int CivilizationId;
        public int ArmyId;
        public int SquadId;

        public Vector3 Position;
        public float FacingDegrees;

        public float Health;
        public float Stamina;
        public float Morale;
    }
}
