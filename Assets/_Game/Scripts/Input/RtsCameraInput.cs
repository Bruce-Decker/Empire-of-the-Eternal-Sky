using EternalSky.CameraSystem;
using UnityEngine;
using UnityEngine.InputSystem;

namespace EternalSky.Controls
{
    /// <summary>Translates keyboard, mouse and trackpad input into camera commands.</summary>
    [RequireComponent(typeof(RtsCameraController))]
    public sealed class RtsCameraInput : MonoBehaviour
    {
        [Tooltip("Asset containing the 'Camera' action map. Edit it to rebind controls.")]
        [SerializeField] private InputActionAsset actions;

        [Header("Edge scrolling")]
        [SerializeField] private bool edgeScrolling = true;
        [SerializeField, Range(1f, 100f)] private float edgeThicknessPixels = 12f;

        [Header("Sensitivity")]
        [Tooltip("Zoom change per scroll unit.")]
        [SerializeField, Min(0f)] private float scrollZoomSensitivity = 0.12f;
        [Tooltip("Limits one frame of scrolling, which tames fast trackpad flicks.")]
        [SerializeField, Min(0f)] private float maxScrollPerFrame = 3f;
        [SerializeField, Min(0f)] private float keyZoomSpeed = 1.5f;
        [Tooltip("Pixels panned per scroll unit while the scroll-pan modifier is held.")]
        [SerializeField, Min(0f)] private float scrollPanPixels = 30f;

        private RtsCameraController cameraController;
        private InputActionMap cameraMap;
        private InputAction moveAction;
        private InputAction rotateAction;
        private InputAction keyZoomAction;
        private InputAction scrollAction;
        private InputAction scrollPanModifierAction;
        private InputAction dragAction;
        private InputAction pointerDeltaAction;
        private InputAction pointerPositionAction;
        private InputAction resetViewAction;

        // Before the first mouse movement the pointer reads (0, 0), which looks like a screen corner.
        private bool pointerHasMoved;

        private void Awake()
        {
            cameraController = GetComponent<RtsCameraController>();
            if (actions == null)
            {
                Debug.LogError("Camera input actions are not assigned; camera controls are disabled.", this);
                enabled = false;
                return;
            }

            cameraMap = actions.FindActionMap("Camera", throwIfNotFound: true);
            moveAction = cameraMap.FindAction("Move", throwIfNotFound: true);
            rotateAction = cameraMap.FindAction("Rotate", throwIfNotFound: true);
            keyZoomAction = cameraMap.FindAction("KeyZoom", throwIfNotFound: true);
            scrollAction = cameraMap.FindAction("Scroll", throwIfNotFound: true);
            scrollPanModifierAction = cameraMap.FindAction("ScrollPanModifier", throwIfNotFound: true);
            dragAction = cameraMap.FindAction("Drag", throwIfNotFound: true);
            pointerDeltaAction = cameraMap.FindAction("PointerDelta", throwIfNotFound: true);
            pointerPositionAction = cameraMap.FindAction("PointerPosition", throwIfNotFound: true);
            resetViewAction = cameraMap.FindAction("ResetView", throwIfNotFound: true);
        }

        private void OnEnable() => cameraMap?.Enable();

        private void OnDisable() => cameraMap?.Disable();

        private void Update()
        {
            float deltaTime = Time.unscaledDeltaTime;
            Vector2 pointerDelta = pointerDeltaAction.ReadValue<Vector2>();
            pointerHasMoved |= pointerDelta != Vector2.zero;

            bool isDragging = dragAction.IsPressed();
            if (isDragging)
            {
                cameraController.DragByPixels(pointerDelta);
            }

            Vector2 move = moveAction.ReadValue<Vector2>();
            if (edgeScrolling && !isDragging) move += GetEdgeScroll();
            if (move != Vector2.zero) cameraController.Move(move, deltaTime);

            float rotation = rotateAction.ReadValue<float>();
            if (rotation != 0f) cameraController.Rotate(rotation, deltaTime);

            HandleZoom(deltaTime);

            if (resetViewAction.WasPressedThisFrame()) cameraController.ResetView();
        }

        private void HandleZoom(float deltaTime)
        {
            float steps = keyZoomAction.ReadValue<float>() * keyZoomSpeed * deltaTime;
            Vector2 scroll = scrollAction.ReadValue<Vector2>();

            if (scrollPanModifierAction.IsPressed())
            {
                if (scroll != Vector2.zero) cameraController.DragByPixels(new Vector2(scroll.x, -scroll.y) * scrollPanPixels);
            }
            else
            {
                steps += Mathf.Clamp(scroll.y, -maxScrollPerFrame, maxScrollPerFrame) * scrollZoomSensitivity;
            }

            if (steps != 0f) cameraController.ZoomBy(steps);
        }

        private Vector2 GetEdgeScroll()
        {
            if (!pointerHasMoved || !Application.isFocused) return Vector2.zero;

            Vector2 pointer = pointerPositionAction.ReadValue<Vector2>();
            bool isInsideWindow = pointer.x >= 0f && pointer.y >= 0f &&
                                  pointer.x <= Screen.width && pointer.y <= Screen.height;
            if (!isInsideWindow) return Vector2.zero;

            var direction = Vector2.zero;
            if (pointer.x < edgeThicknessPixels) direction.x = -1f;
            else if (pointer.x > Screen.width - edgeThicknessPixels) direction.x = 1f;
            if (pointer.y < edgeThicknessPixels) direction.y = -1f;
            else if (pointer.y > Screen.height - edgeThicknessPixels) direction.y = 1f;
            return direction;
        }
    }
}
