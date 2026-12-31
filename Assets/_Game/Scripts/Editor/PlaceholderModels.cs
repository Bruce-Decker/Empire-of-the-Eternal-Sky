using UnityEngine;
using static EternalSky.Units.SoldierPaletteSlot;

namespace EternalSky.EditorTools
{
    internal enum EnvironmentPaletteSlot { Rock, DarkRock, Bark, Foliage, DarkFoliage, Shrub, Cloth, Wood }

    /// <summary>
    /// Original placeholder shapes in metres, standing on Y = 0 and facing +Z. Silhouettes and large
    /// team-coloured areas are exaggerated so units stay readable from the RTS camera.
    /// </summary>
    internal static class PlaceholderModels
    {
        public static Mesh MongolSwordsman()
        {
            LowPolyMeshBuilder builder = Body();
            return builder
                // Long flared coat with a team-coloured sash.
                .Taper(V(0, 0.38f, 0), V(0, 1.02f, 0), 0.36f, 0.22f, 8, (int)PrimaryCloth)
                .Taper(V(0, 0.98f, 0), V(0, 1.1f, 0), 0.245f, 0.245f, 8, (int)Team)
                // Pointed helmet with a fur brim and team plume.
                .Taper(V(0, 1.64f, 0), V(0, 1.73f, 0), 0.19f, 0.18f, 8, (int)Leather)
                .Taper(V(0, 1.72f, 0), V(0, 1.98f, 0), 0.15f, 0.02f, 8, (int)Steel)
                .Taper(V(0, 1.94f, 0), V(0, 2.14f, 0), 0.07f, 0f, 5, (int)Team)
                // Round shield.
                .Taper(V(-0.42f, 1.05f, 0.18f), V(-0.46f, 1.05f, 0.25f), 0.34f, 0.32f, 10, (int)Team)
                .Taper(V(-0.46f, 1.05f, 0.25f), V(-0.49f, 1.05f, 0.31f), 0.1f, 0.04f, 8, (int)Steel)
                // Curved sabre, approximated by two angled segments.
                .Box(V(0.4f, 0.98f, 0.24f), V(0.05f, 0.05f, 0.2f), (int)Wood)
                .Box(V(0.4f, 1.18f, 0.44f), V(0.025f, 0.46f, 0.07f), (int)Steel, V(28, 0, 0))
                .Box(V(0.4f, 1.55f, 0.57f), V(0.025f, 0.36f, 0.06f), (int)Steel, V(10, 0, 0))
                .Build("Mongol Swordsman");
        }

        public static Mesh ChineseSpearman()
        {
            LowPolyMeshBuilder builder = Body();
            return builder
                // Lamellar armour skirt over a robe.
                .Taper(V(0, 0.42f, 0), V(0, 0.75f, 0), 0.31f, 0.27f, 8, (int)PrimaryCloth)
                .Taper(V(0, 0.68f, 0), V(0, 1.06f, 0), 0.31f, 0.24f, 8, (int)Armor)
                .Box(V(-0.3f, 1.38f, 0), V(0.2f, 0.1f, 0.26f), (int)Armor, V(0, 0, 22))
                .Box(V(0.3f, 1.38f, 0), V(0.2f, 0.1f, 0.26f), (int)Armor, V(0, 0, -22))
                // Broad rounded helmet with a tall team plume.
                .Taper(V(0, 1.65f, 0), V(0, 1.72f, 0), 0.24f, 0.17f, 8, (int)Armor)
                .Taper(V(0, 1.72f, 0), V(0, 1.87f, 0), 0.16f, 0.07f, 8, (int)Steel)
                .Taper(V(0, 1.85f, 0), V(0, 2.16f, -0.06f), 0.03f, 0.08f, 5, (int)Team)
                // Tall rectangular shield.
                .Box(V(-0.42f, 0.92f, 0.24f), V(0.52f, 0.98f, 0.06f), (int)Team, V(0, -12, 0))
                .Box(V(-0.42f, 0.92f, 0.28f), V(0.1f, 0.86f, 0.05f), (int)SecondaryCloth, V(0, -12, 0))
                // Upright long spear.
                .Taper(V(0.42f, 0.04f, 0.24f), V(0.42f, 2.5f, 0.24f), 0.025f, 0.022f, 5, (int)Wood)
                .Taper(V(0.42f, 2.48f, 0.24f), V(0.42f, 2.82f, 0.24f), 0.06f, 0f, 4, (int)Steel)
                .Build("Chinese Spearman");
        }

        public static Mesh ArmyBanner() => new LowPolyMeshBuilder()
            .Taper(V(0, 0, 0), V(0, 5.2f, 0), 0.07f, 0.05f, 6, (int)Wood)
            .Taper(V(0, 5.2f, 0), V(0, 5.6f, 0), 0.1f, 0f, 6, (int)Steel)
            .Box(V(0, 4.95f, 0), V(1.9f, 0.07f, 0.07f), (int)Wood)
            .Box(V(0, 3.9f, 0), V(1.7f, 2f, 0.04f), (int)Team)
            .Box(V(0, 3.9f, 0), V(0.7f, 0.7f, 0.08f), (int)SecondaryCloth, V(0, 0, 45))
            .Build("Army Banner");

        public static Mesh Rock() => new LowPolyMeshBuilder()
            .Blob(V(0, 0.25f, 0), V(0.9f, 0.6f, 0.7f), (int)EnvironmentPaletteSlot.Rock, 0.22f, 3)
            .Blob(V(0.75f, 0.1f, 0.3f), V(0.4f, 0.32f, 0.45f), (int)EnvironmentPaletteSlot.DarkRock, 0.25f, 8)
            .Build("Rock");

        public static Mesh Shrub() => new LowPolyMeshBuilder()
            .Blob(V(0, 0.28f, 0), V(0.5f, 0.42f, 0.5f), (int)EnvironmentPaletteSlot.Shrub, 0.25f, 5)
            .Blob(V(0.42f, 0.18f, 0.2f), V(0.34f, 0.28f, 0.34f), (int)EnvironmentPaletteSlot.DarkFoliage, 0.25f, 9)
            .Build("Shrub");

        /// <summary>Larch, the characteristic tree of the northern Mongolian steppe.</summary>
        public static Mesh Larch() => new LowPolyMeshBuilder()
            .Taper(V(0, -0.3f, 0), V(0, 2.2f, 0), 0.22f, 0.15f, 6, (int)EnvironmentPaletteSlot.Bark)
            .Taper(V(0, 1.5f, 0), V(0, 4.2f, 0), 1.7f, 0.3f, 7, (int)EnvironmentPaletteSlot.DarkFoliage)
            .Taper(V(0, 3.2f, 0), V(0, 5.8f, 0), 1.3f, 0.2f, 7, (int)EnvironmentPaletteSlot.Foliage)
            .Taper(V(0, 4.9f, 0), V(0, 7.4f, 0), 0.85f, 0f, 7, (int)EnvironmentPaletteSlot.Foliage)
            .Build("Larch");

        public static Mesh BoundaryMarker() => new LowPolyMeshBuilder()
            .Taper(V(0, -0.5f, 0), V(0, 3f, 0), 0.09f, 0.07f, 6, (int)EnvironmentPaletteSlot.Wood)
            .Box(V(0.45f, 2.5f, 0), V(0.9f, 0.6f, 0.04f), (int)EnvironmentPaletteSlot.Cloth)
            .Blob(V(0, 0.1f, 0), V(0.55f, 0.35f, 0.55f), (int)EnvironmentPaletteSlot.Rock, 0.2f, 4)
            .Build("Boundary Marker");

        /// <summary>Legs, torso, arms and head shared by all infantry.</summary>
        private static LowPolyMeshBuilder Body() => new LowPolyMeshBuilder()
            .Box(V(-0.12f, 0.07f, 0.05f), V(0.14f, 0.14f, 0.3f), (int)Leather)
            .Box(V(0.12f, 0.07f, 0.05f), V(0.14f, 0.14f, 0.3f), (int)Leather)
            .Taper(V(-0.12f, 0.1f, 0), V(-0.11f, 0.8f, 0), 0.08f, 0.11f, 6, (int)SecondaryCloth)
            .Taper(V(0.12f, 0.1f, 0), V(0.11f, 0.8f, 0), 0.08f, 0.11f, 6, (int)SecondaryCloth)
            .Taper(V(0, 0.95f, 0), V(0, 1.45f, 0), 0.22f, 0.25f, 8, (int)PrimaryCloth)
            .Taper(V(-0.28f, 1.42f, 0), V(-0.38f, 1.06f, 0.16f), 0.09f, 0.06f, 6, (int)PrimaryCloth)
            .Taper(V(0.28f, 1.42f, 0), V(0.4f, 1.02f, 0.2f), 0.09f, 0.06f, 6, (int)PrimaryCloth)
            .Taper(V(0, 1.42f, 0), V(0, 1.52f, 0), 0.08f, 0.07f, 6, (int)Skin)
            .Blob(V(0, 1.61f, 0), V(0.14f, 0.16f, 0.15f), (int)Skin);

        private static Vector3 V(float x, float y, float z) => new Vector3(x, y, z);
    }
}
