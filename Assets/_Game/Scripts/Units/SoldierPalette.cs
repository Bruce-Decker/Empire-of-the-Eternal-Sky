using EternalSky.Civilizations;
using EternalSky.Utilities;
using UnityEngine;

namespace EternalSky.Units
{
    /// <summary>Colour slots addressed by the UVs of placeholder soldier meshes.</summary>
    public enum SoldierPaletteSlot { Skin, PrimaryCloth, SecondaryCloth, Armor, Steel, Wood, Leather, Team }

    /// <summary>Builds the one small texture that gives an army its civilization and team colours.</summary>
    public static class SoldierPalette
    {
        private static readonly Color Skin = new Color(0.78f, 0.58f, 0.43f);
        private static readonly Color Steel = new Color(0.68f, 0.70f, 0.72f);
        private static readonly Color Wood = new Color(0.42f, 0.29f, 0.17f);
        private static readonly Color Leather = new Color(0.24f, 0.16f, 0.11f);

        public static Texture2D Create(CivilizationDefinition civilization, Color teamColor) =>
            PaletteTexture.Create(
                civilization.DisplayName + " Palette",
                Skin,
                civilization.PrimaryClothColor,
                civilization.SecondaryClothColor,
                civilization.ArmorColor,
                Steel,
                Wood,
                Leather,
                teamColor);
    }
}
