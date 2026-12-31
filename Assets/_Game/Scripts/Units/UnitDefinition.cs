using UnityEngine;

namespace EternalSky.Units
{
    public enum WeaponType { Sword, Spear, Bow, Lance, SiegeTools }

    /// <summary>
    /// Designer-editable statistics and visuals for a unit type. Replace <see cref="ViewPrefab"/> to swap
    /// placeholder art for a final model; gameplay data does not depend on it.
    /// </summary>
    [CreateAssetMenu(menuName = "Eternal Sky/Unit Definition", fileName = "Unit_New")]
    public sealed class UnitDefinition : ScriptableObject
    {
        [Header("Identity")]
        [SerializeField] private string displayName = "New Unit";
        [SerializeField] private WeaponType weaponType = WeaponType.Sword;

        [Header("Visuals")]
        [SerializeField] private SoldierView viewPrefab;

        [Header("Condition")]
        [SerializeField, Min(1f)] private float maxHealth = 100f;
        [SerializeField, Min(0f)] private float maxStamina = 100f;
        [SerializeField, Range(0f, 100f)] private float startingMorale = 75f;

        [Header("Movement and combat (used from Phase 2 onwards)")]
        [SerializeField, Min(0f)] private float moveSpeed = 3.5f;
        [SerializeField, Min(0f)] private float attackDamage = 12f;
        [SerializeField, Min(0f)] private float attackRange = 1.5f;
        [SerializeField, Min(0f)] private float attacksPerSecond = 0.8f;
        [SerializeField, Min(0f)] private float armor = 3f;
        [SerializeField, Min(0f)] private float visionRange = 40f;

        public string DisplayName => displayName;
        public WeaponType WeaponType => weaponType;
        public SoldierView ViewPrefab => viewPrefab;
        public float MaxHealth => maxHealth;
        public float MaxStamina => maxStamina;
        public float StartingMorale => startingMorale;
        public float MoveSpeed => moveSpeed;
        public float AttackDamage => attackDamage;
        public float AttackRange => attackRange;
        public float AttacksPerSecond => attacksPerSecond;
        public float Armor => armor;
        public float VisionRange => visionRange;
    }
}
