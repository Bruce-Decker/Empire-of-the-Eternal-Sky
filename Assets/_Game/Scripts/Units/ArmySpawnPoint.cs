using EternalSky.Civilizations;
using EternalSky.Simulation;
using UnityEngine;

namespace EternalSky.Units
{
    /// <summary>
    /// Marks where an army deploys and describes it. The transform's forward (blue) axis is the
    /// direction the army faces. The bootstrap reads this once at battle start.
    /// </summary>
    public sealed class ArmySpawnPoint : MonoBehaviour
    {
        [Header("Army")]
        [SerializeField] private CivilizationDefinition civilization;
        [SerializeField] private UnitDefinition unit;
        [SerializeField, Min(0)] private int playerId;
        [SerializeField, Min(0)] private int teamId;
        [SerializeField] private Color teamColor = Color.blue;

        [Header("Formation")]
        [SerializeField, Range(0, 2000)] private int soldierCount = 50;
        [SerializeField, Min(1)] private int files = 10;
        [SerializeField, Min(0.5f)] private float spacing = 2f;
        [SerializeField, Min(1)] private int squadSize = 10;

        [Header("Visuals")]
        [Tooltip("Optional standard planted in front of the army.")]
        [SerializeField] private Renderer bannerPrefab;

        public CivilizationDefinition Civilization => civilization;
        public UnitDefinition Unit => unit;
        public int PlayerId => playerId;
        public int TeamId => teamId;
        public Color TeamColor => teamColor;
        public int SoldierCount => soldierCount;
        public int SquadSize => squadSize;
        public Renderer BannerPrefab => bannerPrefab;

        /// <summary>Position beside the front rank for the army's standard.</summary>
        public Vector3 BannerPosition
        {
            get
            {
                int ranks = (soldierCount + files - 1) / files;
                return transform.TransformPoint(new Vector3(0f, 0f, (ranks * 0.5f + 1f) * spacing));
            }
        }

        public Vector3 GetSlotPosition(int index) =>
            transform.TransformPoint(FormationLayout.GetBlockSlot(index, soldierCount, files, spacing));

        private void OnDrawGizmos()
        {
            // Previews the deployment in the Scene view, because soldiers only exist in Play Mode.
            Gizmos.color = teamColor;
            for (int i = 0; i < soldierCount; i++)
            {
                Gizmos.DrawWireCube(GetSlotPosition(i) + Vector3.up * 0.9f, new Vector3(0.6f, 1.8f, 0.6f));
            }

            Gizmos.DrawRay(transform.position + Vector3.up, transform.forward * 12f);
        }
    }
}
