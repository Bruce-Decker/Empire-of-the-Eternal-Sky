using System;
using UnityEngine;

namespace EternalSky.Simulation
{
    /// <summary>Pure formation geometry. Local +Z is the direction the formation faces.</summary>
    public static class FormationLayout
    {
        /// <summary>
        /// Local offset of one slot in a block of ranks and files, centred on its origin.
        /// Slots fill from the front rank backwards; an incomplete rear rank is centred.
        /// </summary>
        public static Vector3 GetBlockSlot(int index, int soldierCount, int files, float spacing)
        {
            if (files < 1) throw new ArgumentOutOfRangeException(nameof(files));
            if (index < 0 || index >= soldierCount) throw new ArgumentOutOfRangeException(nameof(index));

            int rankCount = (soldierCount + files - 1) / files;
            int rank = index / files;
            int file = index % files;
            int soldiersInRank = Mathf.Min(files, soldierCount - rank * files);

            float x = (file - (soldiersInRank - 1) * 0.5f) * spacing;
            float z = ((rankCount - 1) * 0.5f - rank) * spacing;
            return new Vector3(x, 0f, z);
        }
    }
}
