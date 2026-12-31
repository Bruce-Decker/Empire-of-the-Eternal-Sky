using EternalSky.Core;
using UnityEngine;

namespace EternalSky.EditorTools
{
    /// <summary>Fills a TerrainData with gently rolling steppe, deterministically from the settings' seed.</summary>
    internal static class SteppeTerrainGenerator
    {
        private const int HeightResolution = 513;
        private const int BlendResolution = 512;

        // Hills begin this far outside the playable area, so they never block the view of its edge.
        private const float HillStart = 30f;
        private const float HillRamp = 90f;

        /// <summary>Expects the layers in the order: grass, dry grass, bare earth.</summary>
        public static void Generate(TerrainData data, BattlefieldSettings settings, TerrainLayer[] layers)
        {
            Vector2 size = settings.MapSize + Vector2.one * (settings.SceneryMargin * 2f);
            float maxHeight = Mathf.Max(1f, settings.PlayableRelief + settings.SceneryHillHeight);

            data.heightmapResolution = HeightResolution;
            data.alphamapResolution = BlendResolution;
            data.size = new Vector3(size.x, maxHeight, size.y);
            data.terrainLayers = layers;

            var offset = new Vector2(settings.Seed % 1000 + 0.37f, settings.Seed / 7 % 1000 + 0.61f);
            data.SetHeights(0, 0, BuildHeights(settings, size, maxHeight, offset));
            data.SetAlphamaps(0, 0, BuildBlend(settings, size, offset));
        }

        private static float[,] BuildHeights(BattlefieldSettings settings, Vector2 size, float maxHeight, Vector2 offset)
        {
            var heights = new float[HeightResolution, HeightResolution];
            for (int row = 0; row < HeightResolution; row++)
            {
                for (int column = 0; column < HeightResolution; column++)
                {
                    Vector2 position = GridToWorld(column, row, HeightResolution, size);
                    float hills = Mathf.SmoothStep(0f, 1f, (DistanceOutside(position, settings) - HillStart) / HillRamp);
                    float height = Noise(position, offset, 0.012f) * settings.PlayableRelief +
                                   Noise(position, offset * 2f, 0.009f) * settings.SceneryHillHeight * hills;
                    heights[row, column] = Mathf.Clamp01(height / maxHeight);
                }
            }

            return heights;
        }

        private static float[,,] BuildBlend(BattlefieldSettings settings, Vector2 size, Vector2 offset)
        {
            var blend = new float[BlendResolution, BlendResolution, 3];
            for (int row = 0; row < BlendResolution; row++)
            {
                for (int column = 0; column < BlendResolution; column++)
                {
                    Vector2 position = GridToWorld(column, row, BlendResolution, size);
                    float patches = Noise(position, offset, 0.02f) * 0.65f + Noise(position, offset * 3f, 0.075f) * 0.35f;
                    float dry = Mathf.SmoothStep(0f, 1f, (patches - 0.38f) / 0.3f) * 0.85f;
                    float earth = Mathf.SmoothStep(0f, 1f, (Noise(position, offset * 5f, 0.045f) - 0.68f) / 0.15f) * 0.6f;

                    // Barer ground outside the border makes the playable limit obvious.
                    earth = Mathf.Max(earth, Mathf.Clamp01(DistanceOutside(position, settings) / 5f) * 0.65f);

                    blend[row, column, 2] = earth;
                    blend[row, column, 1] = (1f - earth) * dry;
                    blend[row, column, 0] = (1f - earth) * (1f - dry);
                }
            }

            return blend;
        }

        private static Vector2 GridToWorld(int column, int row, int resolution, Vector2 size) => new Vector2(
            ((float)column / (resolution - 1) - 0.5f) * size.x,
            ((float)row / (resolution - 1) - 0.5f) * size.y);

        private static float DistanceOutside(Vector2 position, BattlefieldSettings settings)
        {
            Vector2 half = settings.MapSize * 0.5f;
            float x = Mathf.Max(0f, Mathf.Abs(position.x) - half.x);
            float y = Mathf.Max(0f, Mathf.Abs(position.y) - half.y);
            return Mathf.Sqrt(x * x + y * y);
        }

        private static float Noise(Vector2 position, Vector2 offset, float frequency) =>
            Mathf.Clamp01(Mathf.PerlinNoise(position.x * frequency + offset.x + 100f, position.y * frequency + offset.y + 100f));

        /// <summary>Creates a seamless speckled ground texture.</summary>
        public static Texture2D CreateGroundTexture(string textureName, Color dark, Color light, int seed)
        {
            const int size = 256;
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, mipChain: true)
            {
                name = textureName,
                wrapMode = TextureWrapMode.Repeat,
                anisoLevel = 4
            };

            var random = new System.Random(seed);
            float[] coarse = RandomGrid(random, 16);
            float[] medium = RandomGrid(random, 64);
            var pixels = new Color[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float value = SampleWrapped(coarse, 16, x / 16f, y / 16f) * 0.35f +
                                  SampleWrapped(medium, 64, x / 4f, y / 4f) * 0.4f +
                                  (float)random.NextDouble() * 0.25f;
                    Color color = Color.Lerp(dark, light, value);
                    color.a = 0f; // The terrain shader reads alpha as smoothness; dry grass is matte.
                    pixels[y * size + x] = color;
                }
            }

            texture.SetPixels(pixels);
            texture.Apply(updateMipmaps: true);
            return texture;
        }

        private static float[] RandomGrid(System.Random random, int size)
        {
            var grid = new float[size * size];
            for (int i = 0; i < grid.Length; i++) grid[i] = (float)random.NextDouble();
            return grid;
        }

        private static float SampleWrapped(float[] grid, int size, float x, float y)
        {
            int x0 = (int)x;
            int y0 = (int)y;
            int x1 = (x0 + 1) % size;
            int y1 = (y0 + 1) % size;
            return Mathf.Lerp(
                Mathf.Lerp(grid[y0 * size + x0], grid[y0 * size + x1], x - x0),
                Mathf.Lerp(grid[y1 * size + x0], grid[y1 * size + x1], x - x0),
                y - y0);
        }
    }
}
