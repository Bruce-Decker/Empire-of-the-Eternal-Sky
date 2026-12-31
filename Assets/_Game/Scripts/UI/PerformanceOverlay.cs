using System.Text;
using EternalSky.Core;
using EternalSky.Simulation;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Profiling;

namespace EternalSky.UI
{
    /// <summary>Shows frame rate, soldier counts and memory use. Toggle with F3 or the backquote key.</summary>
    public sealed class PerformanceOverlay : MonoBehaviour
    {
        private const float BytesPerMegabyte = 1024f * 1024f;
        private static readonly Vector3 SoldierBoundsSize = new Vector3(1.2f, 2.4f, 1.2f);

        [SerializeField] private BattlefieldBootstrap battlefield;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private bool visibleOnStart = true;
        [Tooltip("Seconds between refreshes. Values are averaged over this period.")]
        [SerializeField, Range(0.1f, 2f)] private float refreshInterval = 0.5f;

        private readonly StringBuilder builder = new StringBuilder(256);
        private readonly Plane[] frustumPlanes = new Plane[6];
        private OverlayPanel panel;
        private int framesInPeriod;
        private float periodDuration;
        private float slowestFrame;

        /// <summary>Text currently displayed, for tests and bug reports.</summary>
        public string DisplayedText => panel?.Text ?? string.Empty;

        private void Start()
        {
            panel = new OverlayPanel("Performance Panel", transform, corner: new Vector2(0f, 1f))
            {
                Text = "Measuring...",
                Visible = visibleOnStart
            };
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.f3Key.wasPressedThisFrame || keyboard.backquoteKey.wasPressedThisFrame))
            {
                panel.Visible = !panel.Visible;
            }

            float frameTime = Time.unscaledDeltaTime;
            framesInPeriod++;
            periodDuration += frameTime;
            slowestFrame = Mathf.Max(slowestFrame, frameTime);

            if (periodDuration < refreshInterval) return;

            if (panel.Visible) Refresh();
            framesInPeriod = 0;
            periodDuration = 0f;
            slowestFrame = 0f;
        }

        private void Refresh()
        {
            float averageFrameTime = periodDuration / framesInPeriod;
            int soldierCount = battlefield != null && battlefield.Simulation != null ? battlefield.Simulation.SoldierCount : 0;

            builder.Clear();
            builder.Append("FPS: ").Append((1f / averageFrameTime).ToString("F0"));
            builder.Append("\nFrame: ").Append((averageFrameTime * 1000f).ToString("F1"));
            builder.Append(" ms  (slowest ").Append((slowestFrame * 1000f).ToString("F1")).Append(" ms)");
            builder.Append("\nSoldiers: ").Append(soldierCount);
            builder.Append("\nVisible: ").Append(CountVisibleSoldiers());

            // Honest placeholders: these systems do not exist yet, so there is nothing to measure.
            builder.Append("\nAI: not implemented (Phase 3)");
            builder.Append("\nNavigation: not implemented (Phase 2)");
            builder.Append("\nMemory: ").Append((Profiler.GetTotalAllocatedMemoryLong() / BytesPerMegabyte).ToString("F0"));
            builder.Append(" MB  (C# ").Append((Profiler.GetMonoUsedSizeLong() / BytesPerMegabyte).ToString("F0")).Append(" MB)");
            panel.Text = builder.ToString();
        }

        private int CountVisibleSoldiers()
        {
            if (viewCamera == null || battlefield == null || battlefield.Simulation == null) return 0;

            GeometryUtility.CalculateFrustumPlanes(viewCamera, frustumPlanes);
            int visible = 0;
            foreach (ref readonly SoldierState soldier in battlefield.Simulation.Soldiers)
            {
                var soldierBounds = new Bounds(soldier.Position + Vector3.up * (SoldierBoundsSize.y * 0.5f), SoldierBoundsSize);
                if (GeometryUtility.TestPlanesAABB(frustumPlanes, soldierBounds)) visible++;
            }

            return visible;
        }
    }
}
