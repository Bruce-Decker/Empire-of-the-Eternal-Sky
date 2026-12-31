using System.Collections.Generic;
using EternalSky.CameraSystem;
using EternalSky.Simulation;
using EternalSky.Units;
using UnityEngine;

namespace EternalSky.Core
{
    /// <summary>
    /// Composition root of the Battlefield scene: creates the simulation, deploys each army into it and
    /// builds matching views. Data flows one way, from simulation to view.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    public sealed class BattlefieldBootstrap : MonoBehaviour
    {
        [SerializeField] private BattlefieldSettings settings;
        [SerializeField] private Terrain terrain;
        [SerializeField] private RtsCameraController cameraController;
        [SerializeField] private ArmySpawnPoint[] spawnPoints = System.Array.Empty<ArmySpawnPoint>();

        // Created at runtime, so they must be destroyed explicitly when the battle ends.
        private readonly List<Object> runtimeAssets = new List<Object>();

        public BattlefieldSimulation Simulation { get; private set; }

        private void Awake()
        {
            if (settings == null)
            {
                Debug.LogError("Battlefield settings are missing. Run Tools > Eternal Sky > Setup Battlefield.", this);
                enabled = false;
                return;
            }

            int totalSoldiers = 0;
            foreach (ArmySpawnPoint spawnPoint in spawnPoints)
            {
                if (spawnPoint != null) totalSoldiers += spawnPoint.SoldierCount;
            }

            Simulation = new BattlefieldSimulation(settings.Bounds, totalSoldiers);

            if (cameraController != null)
            {
                cameraController.SetBounds(settings.Bounds);
            }

            for (int armyId = 0; armyId < spawnPoints.Length; armyId++)
            {
                DeployArmy(armyId, spawnPoints[armyId]);
            }
        }

        private void OnDestroy()
        {
            foreach (Object runtimeAsset in runtimeAssets)
            {
                Destroy(runtimeAsset);
            }
        }

        private void DeployArmy(int armyId, ArmySpawnPoint spawnPoint)
        {
            if (spawnPoint == null || spawnPoint.Civilization == null ||
                spawnPoint.Unit == null || spawnPoint.Unit.ViewPrefab == null)
            {
                Debug.LogError($"Army {armyId} is not fully configured and was not deployed.", this);
                return;
            }

            UnitDefinition unit = spawnPoint.Unit;
            var armyRoot = new GameObject($"Army {armyId} - {spawnPoint.Civilization.DisplayName}").transform;
            armyRoot.SetParent(transform, worldPositionStays: false);

            Material armyMaterial = CreateArmyMaterial(spawnPoint);
            float facing = spawnPoint.transform.eulerAngles.y;
            Quaternion rotation = Quaternion.Euler(0f, facing, 0f);

            for (int i = 0; i < spawnPoint.SoldierCount; i++)
            {
                int soldierId = Simulation.AddSoldier(new SoldierState
                {
                    PlayerId = spawnPoint.PlayerId,
                    TeamId = spawnPoint.TeamId,
                    CivilizationId = spawnPoint.Civilization.CivilizationId,
                    ArmyId = armyId,
                    SquadId = i / spawnPoint.SquadSize,
                    Position = SnapToGround(spawnPoint.GetSlotPosition(i)),
                    FacingDegrees = facing,
                    Health = unit.MaxHealth,
                    Stamina = unit.MaxStamina,
                    Morale = unit.StartingMorale
                });

                // Read the position back: the simulation may have clamped it to the map.
                Vector3 position = Simulation.Soldiers[Simulation.SoldierCount - 1].Position;
                SoldierView view = Instantiate(unit.ViewPrefab, position, rotation, armyRoot);
                view.Bind(soldierId, armyMaterial);
            }

            if (spawnPoint.BannerPrefab != null)
            {
                Renderer banner = Instantiate(
                    spawnPoint.BannerPrefab, SnapToGround(spawnPoint.BannerPosition), rotation, armyRoot);
                banner.sharedMaterial = armyMaterial;
            }
        }

        private Material CreateArmyMaterial(ArmySpawnPoint spawnPoint)
        {
            Renderer prefabRenderer = spawnPoint.Unit.ViewPrefab.GetComponentInChildren<Renderer>();
            Texture2D palette = SoldierPalette.Create(spawnPoint.Civilization, spawnPoint.TeamColor);
            var material = new Material(prefabRenderer.sharedMaterial)
            {
                name = spawnPoint.Civilization.DisplayName + " Army Material",
                mainTexture = palette
            };

            runtimeAssets.Add(palette);
            runtimeAssets.Add(material);
            return material;
        }

        private Vector3 SnapToGround(Vector3 position)
        {
            if (terrain != null)
            {
                position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
            }

            return position;
        }
    }
}
