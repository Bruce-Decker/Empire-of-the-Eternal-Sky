using System.Collections.Generic;
using EternalSky.Units;
using UnityEngine;

namespace EternalSky.Civilizations
{
    /// <summary>
    /// Data-only description of a civilization. Shared systems read this asset and must never branch on
    /// a particular civilization. Buildings, technologies and bonuses are added here in later phases.
    /// </summary>
    [CreateAssetMenu(menuName = "Eternal Sky/Civilization Definition", fileName = "Civ_New")]
    public sealed class CivilizationDefinition : ScriptableObject
    {
        [Header("Identity")]
        [Tooltip("Unique, permanent number used by saves and networking. Never change it after release.")]
        [SerializeField, Min(1)] private int civilizationId = 1;
        [SerializeField] private string displayName = "New Civilization";
        [SerializeField, TextArea] private string historicalPeriod = string.Empty;

        [Header("Appearance")]
        [SerializeField] private Color primaryClothColor = Color.gray;
        [SerializeField] private Color secondaryClothColor = Color.white;
        [SerializeField] private Color armorColor = Color.gray;

        [Header("Roster")]
        [SerializeField] private List<UnitDefinition> units = new List<UnitDefinition>();

        public int CivilizationId => civilizationId;
        public string DisplayName => displayName;
        public string HistoricalPeriod => historicalPeriod;
        public Color PrimaryClothColor => primaryClothColor;
        public Color SecondaryClothColor => secondaryClothColor;
        public Color ArmorColor => armorColor;
        public IReadOnlyList<UnitDefinition> Units => units;
    }
}
