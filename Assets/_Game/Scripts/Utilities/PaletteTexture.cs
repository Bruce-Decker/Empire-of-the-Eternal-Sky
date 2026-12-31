using UnityEngine;

namespace EternalSky.Utilities
{
    /// <summary>
    /// Creates tiny colour-strip textures. Low-poly meshes point each face's UV at one texel, so a
    /// multi-coloured model needs only one mesh, one material and one draw call.
    /// </summary>
    public static class PaletteTexture
    {
        public const int SlotCount = 8;

        public static Vector2 GetSlotUv(int slot) => new Vector2((slot + 0.5f) / SlotCount, 0.5f);

        public static Texture2D Create(string textureName, params Color[] colors)
        {
            var texture = new Texture2D(SlotCount, 1, TextureFormat.RGBA32, mipChain: false)
            {
                name = textureName,
                filterMode = FilterMode.Point,
                wrapMode = TextureWrapMode.Clamp
            };

            for (int slot = 0; slot < SlotCount; slot++)
            {
                texture.SetPixel(slot, 0, slot < colors.Length ? colors[slot] : Color.magenta);
            }

            texture.Apply(updateMipmaps: false);
            return texture;
        }
    }
}
