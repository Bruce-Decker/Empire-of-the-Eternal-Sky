using System;
using System.IO;
using EternalSky.Civilizations;
using EternalSky.Core;
using EternalSky.Units;
using EternalSky.Utilities;
using UnityEditor;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace EternalSky.EditorTools
{
    /// <summary>
    /// Creates the prototype's assets. An asset that already exists is loaded and returned untouched,
    /// so manual edits always survive another run of the setup command.
    /// </summary>
    internal sealed class PlaceholderAssets
    {
        private const string Root = "Assets/_Game/";
        public const string ScenePath = Root + "Scenes/Battlefield.unity";

        public BattlefieldSettings Settings { get; private set; }
        public InputActionAsset CameraInput { get; private set; }
        public TerrainLayer[] TerrainLayers { get; private set; }
        public CivilizationDefinition Mongols { get; private set; }
        public CivilizationDefinition Chinese { get; private set; }
        public UnitDefinition MongolSwordsman { get; private set; }
        public UnitDefinition ChineseSpearman { get; private set; }
        public GameObject Banner { get; private set; }
        public GameObject Rock { get; private set; }
        public GameObject Shrub { get; private set; }
        public GameObject Larch { get; private set; }
        public GameObject BoundaryMarker { get; private set; }

        public static PlaceholderAssets LoadOrCreate()
        {
            var assets = new PlaceholderAssets
            {
                Settings = LoadOrCreate("Data/Battlefields/Battlefield_Steppe.asset", ScriptableObject.CreateInstance<BattlefieldSettings>),
                CameraInput = AssetDatabase.LoadAssetAtPath<InputActionAsset>(Root + "Data/Input/EternalSkyInput.inputactions")
            };

            assets.TerrainLayers = new[]
            {
                GroundLayer("Grass", new Color(0.25f, 0.29f, 0.13f), new Color(0.43f, 0.45f, 0.22f), 11),
                GroundLayer("DryGrass", new Color(0.42f, 0.38f, 0.20f), new Color(0.62f, 0.56f, 0.33f), 12),
                GroundLayer("Earth", new Color(0.32f, 0.25f, 0.17f), new Color(0.48f, 0.39f, 0.27f), 13)
            };

            assets.CreateArmies();
            assets.CreateEnvironment();
            return assets;
        }

        private void CreateArmies()
        {
            // Civilizations come first because the shared soldier material previews a real palette.
            Mongols = LoadOrCreate("Data/Civilizations/Civ_Mongols.asset", () => Civilization(
                1, "Mongol Empire", "1206-1368",
                new Color(0.27f, 0.34f, 0.42f), new Color(0.55f, 0.44f, 0.30f), new Color(0.40f, 0.29f, 0.19f)));
            Chinese = LoadOrCreate("Data/Civilizations/Civ_Chinese.asset", () => Civilization(
                2, "Chinese Dynasties", "Song dynasty, 960-1279",
                new Color(0.46f, 0.24f, 0.18f), new Color(0.80f, 0.70f, 0.48f), new Color(0.36f, 0.37f, 0.38f)));

            Texture2D previewPalette = LoadOrCreate("Art/Textures/T_SoldierPalette_Preview.asset",
                () => SoldierPalette.Create(Mongols, Color.gray));
            Material soldierMaterial = LoadOrCreate("Art/Materials/M_Soldier_Placeholder.mat", () => PaletteMaterial(previewPalette));

            MongolSwordsman = Unit("MongolSwordsman", "Mongol Swordsman", WeaponType.Sword, 1.4f, 13f,
                PlaceholderModels.MongolSwordsman, soldierMaterial, Mongols);
            ChineseSpearman = Unit("ChineseSpearman", "Chinese Spearman", WeaponType.Spear, 2.4f, 11f,
                PlaceholderModels.ChineseSpearman, soldierMaterial, Chinese);
            Banner = Prefab("Prefabs/Units/ArmyBanner.prefab", "Art/Weapons/SM_ArmyBanner.asset",
                PlaceholderModels.ArmyBanner, soldierMaterial);
        }

        private void CreateEnvironment()
        {
            // Order matches EnvironmentPaletteSlot.
            Texture2D palette = LoadOrCreate("Art/Textures/T_EnvironmentPalette.asset", () => PaletteTexture.Create(
                "Environment Palette",
                new Color(0.50f, 0.48f, 0.44f), new Color(0.37f, 0.35f, 0.32f), new Color(0.31f, 0.23f, 0.16f),
                new Color(0.36f, 0.42f, 0.19f), new Color(0.26f, 0.33f, 0.16f), new Color(0.42f, 0.42f, 0.22f),
                new Color(0.88f, 0.84f, 0.72f), new Color(0.42f, 0.30f, 0.19f)));
            Material material = LoadOrCreate("Art/Materials/M_Environment_Placeholder.mat", () => PaletteMaterial(palette));

            Rock = EnvironmentPrefab("Rock", PlaceholderModels.Rock, material);
            Shrub = EnvironmentPrefab("Shrub", PlaceholderModels.Shrub, material);
            Larch = EnvironmentPrefab("Larch", PlaceholderModels.Larch, material);
            BoundaryMarker = EnvironmentPrefab("BoundaryMarker", PlaceholderModels.BoundaryMarker, material);
        }

        /// <summary>Loads an asset, or creates and saves it when the path is free.</summary>
        public static T LoadOrCreate<T>(string relativePath, Func<T> create) where T : Object
        {
            string path = Root + relativePath;
            var existing = AssetDatabase.LoadAssetAtPath<T>(path);
            if (existing != null) return existing;

            if (File.Exists(path))
            {
                throw new InvalidOperationException($"{path} exists but is not a {typeof(T).Name}. Move it aside and run setup again.");
            }

            EnsureFolder(path);
            T asset = create();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        private static CivilizationDefinition Civilization(
            int id, string displayName, string period, Color primary, Color secondary, Color armor)
        {
            var civilization = ScriptableObject.CreateInstance<CivilizationDefinition>();
            var serialized = new SerializedObject(civilization);
            serialized.FindProperty("civilizationId").intValue = id;
            serialized.FindProperty("displayName").stringValue = displayName;
            serialized.FindProperty("historicalPeriod").stringValue = period;
            serialized.FindProperty("primaryClothColor").colorValue = primary;
            serialized.FindProperty("secondaryClothColor").colorValue = secondary;
            serialized.FindProperty("armorColor").colorValue = armor;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return civilization;
        }

        private static UnitDefinition Unit(string assetName, string displayName, WeaponType weapon, float range,
            float damage, Func<Mesh> createMesh, Material material, CivilizationDefinition civilization)
        {
            GameObject prefab = Prefab($"Prefabs/Units/{assetName}.prefab", $"Art/Characters/SM_{assetName}.asset",
                createMesh, material, instance =>
                {
                    var view = new SerializedObject(instance.AddComponent<SoldierView>());
                    SerializedProperty renderers = view.FindProperty("paletteRenderers");
                    renderers.arraySize = 1;
                    renderers.GetArrayElementAtIndex(0).objectReferenceValue = instance.GetComponent<MeshRenderer>();
                    view.ApplyModifiedPropertiesWithoutUndo();
                });

            return LoadOrCreate($"Data/Units/Unit_{assetName}.asset", () =>
            {
                var unit = ScriptableObject.CreateInstance<UnitDefinition>();
                var serialized = new SerializedObject(unit);
                serialized.FindProperty("displayName").stringValue = displayName;
                serialized.FindProperty("weaponType").enumValueIndex = (int)weapon;
                serialized.FindProperty("attackRange").floatValue = range;
                serialized.FindProperty("attackDamage").floatValue = damage;
                serialized.FindProperty("viewPrefab").objectReferenceValue = prefab.GetComponent<SoldierView>();
                serialized.ApplyModifiedPropertiesWithoutUndo();
                return unit;
            }, unit => AddToRoster(civilization, unit));
        }

        private static T LoadOrCreate<T>(string relativePath, Func<T> create, Action<T> onCreated) where T : Object
        {
            bool existed = AssetDatabase.LoadAssetAtPath<T>(Root + relativePath) != null;
            T asset = LoadOrCreate(relativePath, create);
            if (!existed) onCreated(asset);
            return asset;
        }

        private static void AddToRoster(CivilizationDefinition civilization, UnitDefinition unit)
        {
            var serialized = new SerializedObject(civilization);
            SerializedProperty roster = serialized.FindProperty("units");
            roster.arraySize++;
            roster.GetArrayElementAtIndex(roster.arraySize - 1).objectReferenceValue = unit;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private static GameObject EnvironmentPrefab(string assetName, Func<Mesh> createMesh, Material material) =>
            Prefab($"Prefabs/Environment/{assetName}.prefab", $"Art/Environment/SM_{assetName}.asset", createMesh, material);

        private static GameObject Prefab(string prefabPath, string meshPath, Func<Mesh> createMesh, Material material,
            Action<GameObject> configure = null)
        {
            string path = Root + prefabPath;
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (existing != null) return existing;

            EnsureFolder(path);
            Mesh mesh = LoadOrCreate(meshPath, createMesh);
            var instance = new GameObject(Path.GetFileNameWithoutExtension(path), typeof(MeshFilter), typeof(MeshRenderer));
            try
            {
                instance.GetComponent<MeshFilter>().sharedMesh = mesh;
                instance.GetComponent<MeshRenderer>().sharedMaterial = material;
                configure?.Invoke(instance);
                return PrefabUtility.SaveAsPrefabAsset(instance, path);
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }

        private static Material PaletteMaterial(Texture2D palette)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Simple Lit");
            if (shader == null) throw new InvalidOperationException("URP Simple Lit shader not found. Is URP installed?");
            return new Material(shader) { mainTexture = palette, enableInstancing = true };
        }

        private static TerrainLayer GroundLayer(string layerName, Color dark, Color light, int seed)
        {
            Texture2D texture = LoadOrCreate($"Art/Textures/T_Ground_{layerName}.asset",
                () => SteppeTerrainGenerator.CreateGroundTexture("T_Ground_" + layerName, dark, light, seed));
            return LoadOrCreate($"Art/Environment/TL_{layerName}.terrainlayer", () => new TerrainLayer
            {
                diffuseTexture = texture,
                tileSize = new Vector2(14f, 14f),
                metallic = 0f,
                smoothness = 0f
            });
        }

        private static void EnsureFolder(string assetPath)
        {
            string folder = Path.GetDirectoryName(assetPath)?.Replace('\\', '/');
            if (string.IsNullOrEmpty(folder) || AssetDatabase.IsValidFolder(folder)) return;

            EnsureFolder(folder);
            AssetDatabase.CreateFolder(Path.GetDirectoryName(folder)?.Replace('\\', '/'), Path.GetFileName(folder));
        }
    }
}
