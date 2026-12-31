using EternalSky.Simulation;
using UnityEngine;

namespace EternalSky.Core
{
    /// <summary>
    /// Map configuration. After changing it, run Tools > Eternal Sky > Rebuild Generated Terrain
    /// so the landscape matches.
    /// </summary>
    [CreateAssetMenu(menuName = "Eternal Sky/Battlefield Settings", fileName = "Battlefield_New")]
    public sealed class BattlefieldSettings : ScriptableObject
    {
        [Header("Playable area")]
        [SerializeField] private Vector2 mapSize = new Vector2(500f, 500f);
        [Tooltip("Scenery beyond each edge, so the camera never sees the end of the world.")]
        [SerializeField, Min(0f)] private float sceneryMargin = 250f;

        [Header("Landscape generation")]
        [SerializeField] private int seed = 1206;
        [SerializeField, Min(0f)] private float playableRelief = 1.5f;
        [SerializeField, Min(0f)] private float sceneryHillHeight = 14f;

        [Header("Props")]
        [SerializeField, Range(0, 2000)] private int rockCount = 160;
        [SerializeField, Range(0, 2000)] private int shrubCount = 320;
        [SerializeField, Range(0, 2000)] private int treeCount = 140;
        [Tooltip("Radius around the map centre kept free of props for the opening battle.")]
        [SerializeField, Min(0f)] private float clearCentreRadius = 75f;

        public Vector2 MapSize => mapSize;
        public MapBounds Bounds => new MapBounds(mapSize);
        public float SceneryMargin => sceneryMargin;
        public int Seed => seed;
        public float PlayableRelief => playableRelief;
        public float SceneryHillHeight => sceneryHillHeight;
        public int RockCount => rockCount;
        public int ShrubCount => shrubCount;
        public int TreeCount => treeCount;
        public float ClearCentreRadius => clearCentreRadius;

        private void OnValidate()
        {
            mapSize.x = Mathf.Max(50f, mapSize.x);
            mapSize.y = Mathf.Max(50f, mapSize.y);
        }
    }
}
