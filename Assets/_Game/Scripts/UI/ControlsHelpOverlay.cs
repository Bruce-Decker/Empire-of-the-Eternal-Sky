using UnityEngine;
using UnityEngine.InputSystem;

namespace EternalSky.UI
{
    /// <summary>Lists the prototype's controls. Toggle with F1 or H.</summary>
    public sealed class ControlsHelpOverlay : MonoBehaviour
    {
        [SerializeField] private bool visibleOnStart = true;
        [SerializeField, TextArea(6, 16)] private string helpText =
            "WASD / Arrows / screen edge: move\n" +
            "Q / E: rotate\n" +
            "Wheel / two-finger scroll / + and -: zoom\n" +
            "Middle-drag or Option(Alt) + drag: pan\n" +
            "Option(Alt) + two-finger scroll: pan\n" +
            "Home or Backspace: reset angle and zoom\n" +
            "F3 or `: statistics     F1 or H: this help";

        private OverlayPanel panel;

        private void Start()
        {
            panel = new OverlayPanel("Controls Panel", transform, corner: Vector2.zero)
            {
                Text = helpText,
                Visible = visibleOnStart
            };
        }

        private void Update()
        {
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && (keyboard.f1Key.wasPressedThisFrame || keyboard.hKey.wasPressedThisFrame))
            {
                panel.Visible = !panel.Visible;
            }
        }
    }
}
