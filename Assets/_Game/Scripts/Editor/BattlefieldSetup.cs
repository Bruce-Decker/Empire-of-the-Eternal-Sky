using System.Collections.Generic;
using System.Linq;
using EternalSky.CameraSystem;
using EternalSky.Controls;
using EternalSky.Core;
using EternalSky.UI;
using EternalSky.Units;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;

namespace EternalSky.EditorTools
{
    /// <summary>
    /// Builds the Battlefield scene. Setup only ever adds what is missing: it never moves, resets or
    /// deletes anything, so it is safe to run repeatedly on a scene that has been edited by hand.
    /// </summary>
    public static class BattlefieldSetup
    {
        private const string TerrainName = "Terrain (Generated)";
        private const string PropsName = "Props (Generated)";
        private const string TerrainDataPath = "Art/Environment/TD_Steppe.asset";

        // Must exceed the camera's largest far plane (about 243 m at maximum zoom).
        private const float RequiredShadowDistance = 260f;
        private const float DeploymentDistance = 45f;

        [MenuItem("Tools/Eternal Sky/Setup Battlefield", priority = 0)]
        public static void SetupBattlefield()
        {
            if (!TryOpenBattlefieldScene()) return;

            PlaceholderAssets assets = PlaceholderAssets.LoadOrCreate();

            GameObject environment = FindOrCreateRoot("Environment");
            Terrain terrain = FindOrCreateTerrain(environment.transform, assets);
            FindOrCreateProps(environment.transform, terrain, assets);
            EnsureSunlight(environment.transform);

            RtsCameraController cameraController = EnsureCamera(assets);
            ArmySpawnPoint[] spawnPoints = EnsureSpawnPoints(assets, terrain);
            BattlefieldBootstrap bootstrap = EnsureBootstrap(assets, terrain, cameraController, spawnPoints);
            EnsureOverlays(bootstrap, cameraController);

            EnsureShadowDistance();
            EnsureSceneInBuild();
            SaveScene();
            Debug.Log("Battlefield is ready. Press Play to start the demonstration.");
        }

        [MenuItem("Tools/Eternal Sky/Rebuild Generated Terrain", priority = 20)]
        public static void RebuildGeneratedTerrain()
        {
            bool confirmed = EditorUtility.DisplayDialog(
                "Rebuild generated terrain?",
                $"This regenerates the terrain and everything under '{PropsName}' from the Battlefield settings. " +
                "Manual terrain sculpting and changes to those generated props will be lost. Other objects are not affected.",
                "Rebuild", "Cancel");
            if (confirmed) RebuildGeneratedTerrainWithoutPrompt();
        }

        /// <summary>Same as the menu command, for automation. Discards edits to generated terrain and props.</summary>
        public static void RebuildGeneratedTerrainWithoutPrompt()
        {
            if (!TryOpenBattlefieldScene()) return;

            PlaceholderAssets assets = PlaceholderAssets.LoadOrCreate();
            GameObject environment = FindOrCreateRoot("Environment");
            Terrain terrain = FindOrCreateTerrain(environment.transform, assets);
            SteppeTerrainGenerator.Generate(terrain.terrainData, assets.Settings, assets.TerrainLayers);
            CentreTerrain(terrain);

            Transform oldProps = environment.transform.Find(PropsName);
            if (oldProps != null) Object.DestroyImmediate(oldProps.gameObject);
            FindOrCreateProps(environment.transform, terrain, assets);

            SaveScene();
        }

        private static bool TryOpenBattlefieldScene()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                Debug.LogWarning("Leave Play Mode before setting up the battlefield.");
                return false;
            }

            if (SceneManager.GetActiveScene().path == PlaceholderAssets.ScenePath) return true;
            if (!Application.isBatchMode && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false;

            if (AssetDatabase.LoadAssetAtPath<SceneAsset>(PlaceholderAssets.ScenePath) != null)
            {
                EditorSceneManager.OpenScene(PlaceholderAssets.ScenePath);
                return true;
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene);
            ConfigureAmbientLight();
            return EditorSceneManager.SaveScene(scene, PlaceholderAssets.ScenePath);
        }

        private static void ConfigureAmbientLight()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.52f, 0.58f, 0.66f);
            RenderSettings.ambientEquatorColor = new Color(0.42f, 0.42f, 0.38f);
            RenderSettings.ambientGroundColor = new Color(0.24f, 0.21f, 0.16f);
        }

        private static void EnsureSunlight(Transform parent)
        {
            if (FindInScene<Light>().Any(light => light.type == LightType.Directional)) return;

            var sun = CreateObject("Sun", parent).AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.84f);
            sun.intensity = 1.35f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.85f;
            sun.transform.rotation = Quaternion.Euler(48f, -35f, 0f);
            RenderSettings.sun = sun;
        }

        private static Terrain FindOrCreateTerrain(Transform parent, PlaceholderAssets assets)
        {
            Terrain existing = FindInScene<Terrain>().FirstOrDefault();
            if (existing != null) return existing;

            // Generate only after the data is a saved asset: blend maps are stored as its sub-assets.
            bool isNew = false;
            TerrainData data = PlaceholderAssets.LoadOrCreate(TerrainDataPath, () =>
            {
                isNew = true;
                return new TerrainData();
            });
            if (isNew) SteppeTerrainGenerator.Generate(data, assets.Settings, assets.TerrainLayers);

            GameObject terrainObject = Terrain.CreateTerrainGameObject(data);
            terrainObject.name = TerrainName;
            terrainObject.transform.SetParent(parent, worldPositionStays: false);

            var terrain = terrainObject.GetComponent<Terrain>();
            terrain.materialTemplate = GraphicsSettings.currentRenderPipeline.defaultTerrainMaterial;
            terrain.drawInstanced = true;
            terrain.heightmapPixelError = 8f;
            terrain.shadowCastingMode = ShadowCastingMode.Off; // Gentle slopes gain nothing from self-shadowing.
            CentreTerrain(terrain);
            return terrain;
        }

        private static void CentreTerrain(Terrain terrain)
        {
            Vector3 size = terrain.terrainData.size;
            terrain.transform.position = new Vector3(-size.x * 0.5f, 0f, -size.z * 0.5f);
        }

        private static void FindOrCreateProps(Transform parent, Terrain terrain, PlaceholderAssets assets)
        {
            if (parent.Find(PropsName) != null) return;

            Transform root = CreateObject(PropsName, parent).transform;
            BattlefieldSettings settings = assets.Settings;
            var random = new System.Random(settings.Seed);

            Scatter(assets.Rock, settings.RockCount, 0.5f, 1.8f, clusterSize: 3, clusterRadius: 5f);
            Scatter(assets.Shrub, settings.ShrubCount, 0.7f, 1.6f, clusterSize: 5, clusterRadius: 9f);
            Scatter(assets.Larch, settings.TreeCount, 0.75f, 1.3f, clusterSize: 7, clusterRadius: 16f);
            PlaceBoundaryMarkers();

            void Scatter(GameObject prefab, int count, float minScale, float maxScale, int clusterSize, float clusterRadius)
            {
                // Props continue outside the border, so the landscape does not stop abruptly.
                Vector2 half = settings.MapSize * 0.5f + Vector2.one * (settings.SceneryMargin * 0.5f);
                Transform group = CreateObject(prefab.name + " Group", root).transform;
                Vector2 cluster = Vector2.zero;

                for (int i = 0; i < count; i++)
                {
                    if (i % clusterSize == 0) cluster = new Vector2(Range(-half.x, half.x), Range(-half.y, half.y));
                    Vector2 position = cluster + new Vector2(Range(-clusterRadius, clusterRadius), Range(-clusterRadius, clusterRadius));

                    // Push props out of the deployment area instead of discarding them, to keep counts exact.
                    if (position.magnitude < settings.ClearCentreRadius)
                    {
                        Vector2 direction = position == Vector2.zero ? Vector2.up : position.normalized;
                        position = direction * (settings.ClearCentreRadius + Range(0f, 30f));
                    }

                    Place(prefab, group, position, Range(0f, 360f), Range(minScale, maxScale));
                }
            }

            void PlaceBoundaryMarkers()
            {
                const float interval = 25f;
                Transform group = CreateObject("Boundary Marker Group", root).transform;
                Vector2 half = settings.MapSize * 0.5f;
                int alongX = Mathf.Max(1, Mathf.RoundToInt(settings.MapSize.x / interval));
                int alongZ = Mathf.Max(1, Mathf.RoundToInt(settings.MapSize.y / interval));

                for (int i = 0; i <= alongX; i++)
                {
                    float x = Mathf.Lerp(-half.x, half.x, (float)i / alongX);
                    Place(assets.BoundaryMarker, group, new Vector2(x, -half.y), 0f, 1f);
                    Place(assets.BoundaryMarker, group, new Vector2(x, half.y), 0f, 1f);
                }

                // Corners were placed above.
                for (int i = 1; i < alongZ; i++)
                {
                    float z = Mathf.Lerp(-half.y, half.y, (float)i / alongZ);
                    Place(assets.BoundaryMarker, group, new Vector2(-half.x, z), 90f, 1f);
                    Place(assets.BoundaryMarker, group, new Vector2(half.x, z), 90f, 1f);
                }
            }

            void Place(GameObject prefab, Transform group, Vector2 position, float yaw, float scale)
            {
                var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab, group);
                instance.transform.SetPositionAndRotation(
                    OnGround(terrain, new Vector3(position.x, 0f, position.y)), Quaternion.Euler(0f, yaw, 0f));
                instance.transform.localScale = Vector3.one * scale;
            }

            float Range(float min, float max) => Mathf.Lerp(min, max, (float)random.NextDouble());
        }

        private static RtsCameraController EnsureCamera(PlaceholderAssets assets)
        {
            RtsCameraController controller = FindInScene<RtsCameraController>().FirstOrDefault();
            if (controller == null)
            {
                GameObject cameraObject = CreateObject("RTS Camera", null);
                cameraObject.tag = "MainCamera";
                var camera = cameraObject.AddComponent<Camera>();
                camera.orthographic = true;
                camera.orthographicSize = 34f;
                camera.clearFlags = CameraClearFlags.SolidColor;
                camera.backgroundColor = new Color(0.56f, 0.60f, 0.60f);
                cameraObject.transform.SetPositionAndRotation(new Vector3(-50f, 70f, -50f), Quaternion.Euler(45f, 45f, 0f));
                cameraObject.AddComponent<AudioListener>();
                cameraObject.AddComponent<UniversalAdditionalCameraData>();
                controller = cameraObject.AddComponent<RtsCameraController>();
            }

            if (!controller.TryGetComponent(out RtsCameraInput input))
            {
                input = controller.gameObject.AddComponent<RtsCameraInput>();
            }

            AssignIfEmpty(input, "actions", assets.CameraInput);
            return controller;
        }

        private static ArmySpawnPoint[] EnsureSpawnPoints(PlaceholderAssets assets, Terrain terrain)
        {
            ArmySpawnPoint[] existing = FindInScene<ArmySpawnPoint>();
            if (existing.Length > 0) return existing;

            Transform root = FindOrCreateRoot("Spawn Points").transform;
            return new[]
            {
                CreateSpawnPoint("Spawn A - Mongols", new Vector3(0f, 0f, -DeploymentDistance), 0f,
                    assets.Mongols, assets.MongolSwordsman, 0, new Color(0.10f, 0.38f, 0.85f)),
                CreateSpawnPoint("Spawn B - Chinese", new Vector3(0f, 0f, DeploymentDistance), 180f,
                    assets.Chinese, assets.ChineseSpearman, 1, new Color(0.82f, 0.12f, 0.10f))
            };

            ArmySpawnPoint CreateSpawnPoint(string objectName, Vector3 position, float yaw,
                Civilizations.CivilizationDefinition civilization, UnitDefinition unit, int side, Color teamColor)
            {
                var spawnPoint = CreateObject(objectName, root).AddComponent<ArmySpawnPoint>();
                spawnPoint.transform.SetPositionAndRotation(OnGround(terrain, position), Quaternion.Euler(0f, yaw, 0f));

                var serialized = new SerializedObject(spawnPoint);
                serialized.FindProperty("civilization").objectReferenceValue = civilization;
                serialized.FindProperty("unit").objectReferenceValue = unit;
                serialized.FindProperty("playerId").intValue = side;
                serialized.FindProperty("teamId").intValue = side;
                serialized.FindProperty("teamColor").colorValue = teamColor;
                serialized.FindProperty("bannerPrefab").objectReferenceValue = assets.Banner.GetComponent<Renderer>();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return spawnPoint;
            }
        }

        private static BattlefieldBootstrap EnsureBootstrap(PlaceholderAssets assets, Terrain terrain,
            RtsCameraController cameraController, ArmySpawnPoint[] spawnPoints)
        {
            BattlefieldBootstrap bootstrap = FindInScene<BattlefieldBootstrap>().FirstOrDefault();
            if (bootstrap == null) bootstrap = CreateObject("Battlefield", null).AddComponent<BattlefieldBootstrap>();

            AssignIfEmpty(bootstrap, "settings", assets.Settings);
            AssignIfEmpty(bootstrap, "terrain", terrain);
            AssignIfEmpty(bootstrap, "cameraController", cameraController);

            var serialized = new SerializedObject(bootstrap);
            SerializedProperty points = serialized.FindProperty("spawnPoints");
            if (points.arraySize == 0)
            {
                points.arraySize = spawnPoints.Length;
                for (int i = 0; i < spawnPoints.Length; i++)
                {
                    points.GetArrayElementAtIndex(i).objectReferenceValue = spawnPoints[i];
                }

                serialized.ApplyModifiedPropertiesWithoutUndo();
            }

            return bootstrap;
        }

        private static void EnsureOverlays(BattlefieldBootstrap bootstrap, RtsCameraController cameraController)
        {
            PerformanceOverlay performance = FindInScene<PerformanceOverlay>().FirstOrDefault();
            if (performance == null) performance = FindOrCreateRoot("Debug UI").AddComponent<PerformanceOverlay>();
            AssignIfEmpty(performance, "battlefield", bootstrap);
            AssignIfEmpty(performance, "viewCamera", cameraController.GetComponent<Camera>());

            if (FindInScene<ControlsHelpOverlay>().Length == 0)
            {
                FindOrCreateRoot("Debug UI").AddComponent<ControlsHelpOverlay>();
            }
        }

        /// <summary>The URP template stops shadows at 50 m, closer than an isometric camera's subject.</summary>
        private static void EnsureShadowDistance()
        {
            if (!(GraphicsSettings.currentRenderPipeline is UniversalRenderPipelineAsset pipeline) ||
                pipeline.shadowDistance >= RequiredShadowDistance)
            {
                return;
            }

            pipeline.shadowDistance = RequiredShadowDistance;

            // Cascades favour detail near a perspective camera. An orthographic view has uniform detail,
            // so one cascade looks the same and draws shadow casters only once.
            pipeline.shadowCascadeCount = 1;
            EditorUtility.SetDirty(pipeline);
            Debug.Log($"Raised shadow distance to {RequiredShadowDistance} m on '{pipeline.name}' for the RTS camera.");
        }

        private static void EnsureSceneInBuild()
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(scene => scene.path == PlaceholderAssets.ScenePath)) return;

            scenes.Insert(0, new EditorBuildSettingsScene(PlaceholderAssets.ScenePath, enabled: true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void SaveScene()
        {
            AssetDatabase.SaveAssets();
            Scene scene = SceneManager.GetActiveScene();
            if (scene.isDirty) EditorSceneManager.SaveScene(scene);
        }

        private static T[] FindInScene<T>() where T : Component =>
            SceneManager.GetActiveScene().GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<T>(includeInactive: true))
                .ToArray();

        private static GameObject FindOrCreateRoot(string objectName) =>
            SceneManager.GetActiveScene().GetRootGameObjects().FirstOrDefault(root => root.name == objectName)
            ?? CreateObject(objectName, null);

        private static GameObject CreateObject(string objectName, Transform parent)
        {
            var created = new GameObject(objectName);
            created.transform.SetParent(parent, worldPositionStays: false);
            EditorSceneManager.MarkSceneDirty(created.scene);
            return created;
        }

        private static void AssignIfEmpty(Object target, string propertyName, Object value)
        {
            var serialized = new SerializedObject(target);
            SerializedProperty property = serialized.FindProperty(propertyName);
            if (property.objectReferenceValue != null) return;

            property.objectReferenceValue = value;
            serialized.ApplyModifiedProperties();
        }

        private static Vector3 OnGround(Terrain terrain, Vector3 position)
        {
            position.y = terrain.SampleHeight(position) + terrain.transform.position.y;
            return position;
        }
    }
}
