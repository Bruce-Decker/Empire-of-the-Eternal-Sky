using UnityEngine;

namespace EternalSky.Units
{
    /// <summary>
    /// Visual stand-in for one simulated soldier. Deliberately has no Update method:
    /// managers move views in batches so thousands of soldiers stay affordable.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SoldierView : MonoBehaviour
    {
        [Tooltip("Renderers that display the civilization and team palette.")]
        [SerializeField] private Renderer[] paletteRenderers = System.Array.Empty<Renderer>();

        public int SoldierId { get; private set; }

        public void Bind(int soldierId, Material armyMaterial)
        {
            SoldierId = soldierId;
            foreach (Renderer paletteRenderer in paletteRenderers)
            {
                // sharedMaterial keeps the whole army on one material, which preserves batching.
                paletteRenderer.sharedMaterial = armyMaterial;
            }
        }
    }
}
