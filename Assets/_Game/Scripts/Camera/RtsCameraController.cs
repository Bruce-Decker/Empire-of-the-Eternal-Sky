using EternalSky.Simulation;
using UnityEngine;

namespace EternalSky.CameraSystem
{
    /// <summary>
    /// Orthographic isometric camera that orbits a focus point on the ground. It knows nothing about
    /// input devices: anything (player input, cutscenes, replays, tests) can call its public methods.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class RtsCameraController : MonoBehaviour
    {
        private const float NearClip = 0.3f;

        // URP fades shadows out over the last part of the shadow range; this keeps the fade off screen.
        private const float FarClipPadding = 1.15f;

        [Header("View")]
        [SerializeField] private Vector3 startFocus = Vector3.zero;
        [SerializeField, Range(20f, 85f)] private float pitch = 45f;
        [SerializeField] private float defaultYaw = 45f;

        [Header("Movement")]
        [Tooltip("Speed in screen heights per second, so panning feels the same at every zoom level.")]
        [SerializeField, Min(0f)] private float moveSpeed = 0.9f;
        [SerializeField, Min(0f)] private float rotationSpeed = 100f;
        [Tooltip("Higher is snappier, lower is smoother.")]
        [SerializeField, Min(0.1f)] private float moveSharpness = 12f;
        [SerializeField, Min(0.1f)] private float rotationSharpness = 12f;

        [Header("Zoom (half the visible height, in metres)")]
        [SerializeField, Min(1f)] private float minZoom = 6f;
        [SerializeField, Min(1f)] private float maxZoom = 70f;
        [SerializeField, Min(1f)] private float defaultZoom = 34f;
        [SerializeField, Min(0.1f)] private float zoomSharpness = 10f;

        [Header("Boundaries")]
        [Tooltip("Used when no battlefield supplies its own bounds.")]
        [SerializeField] private Vector2 fallbackMapSize = new Vector2(500f, 500f);
        [Tooltip("Tallest hill or object, in metres, that must never be clipped by the camera.")]
        [SerializeField, Min(0f)] private float maxSceneryHeight = 25f;

        private Camera controlledCamera;
        private MapBounds bounds;
        private bool hasExternalBounds;

        private Vector3 targetFocus;
        private float targetYaw;
        private float targetZoom;

        public Vector3 Focus { get; private set; }
        public float Yaw { get; private set; }
        public float Zoom { get; private set; }
        public float Pitch => pitch;
        public float MinZoom => minZoom;
        public float MaxZoom => maxZoom;

        private void Awake()
        {
            controlledCamera = GetComponent<Camera>();
            controlledCamera.orthographic = true;

            if (!hasExternalBounds) bounds = new MapBounds(fallbackMapSize);

            Focus = targetFocus = bounds.Clamp(startFocus);
            ResetView();
            Yaw = targetYaw;
            Zoom = targetZoom;
            ApplyToCamera();
        }

        private void LateUpdate()
        {
            // Unscaled time keeps the camera usable while the battle is paused or sped up.
            float deltaTime = Time.unscaledDeltaTime;
            Focus = Vector3.Lerp(Focus, targetFocus, Smoothing(moveSharpness, deltaTime));
            Yaw = Mathf.Lerp(Yaw, targetYaw, Smoothing(rotationSharpness, deltaTime));
            Zoom = Mathf.Lerp(Zoom, targetZoom, Smoothing(zoomSharpness, deltaTime));
            ApplyToCamera();
        }

        public void SetBounds(MapBounds newBounds)
        {
            bounds = newBounds;
            hasExternalBounds = true;
            targetFocus = bounds.Clamp(targetFocus);
            Focus = bounds.Clamp(Focus);
        }

        /// <summary>Moves continuously. X is screen right, Y is screen up; length is limited to 1.</summary>
        public void Move(Vector2 direction, float deltaTime)
        {
            direction = Vector2.ClampMagnitude(direction, 1f);
            float metresPerSecond = moveSpeed * 2f * targetZoom;
            targetFocus = bounds.Clamp(targetFocus + ScreenToGround(direction) * (metresPerSecond * deltaTime));
        }

        /// <summary>Drags the ground with the pointer so the grabbed point stays under the cursor.</summary>
        public void DragByPixels(Vector2 pixelDelta)
        {
            float metresPerPixel = 2f * Zoom / Mathf.Max(1, controlledCamera.pixelHeight);

            // Vertical screen distance is foreshortened by the pitch, so it covers more ground.
            var viewDelta = new Vector2(pixelDelta.x, pixelDelta.y / Mathf.Sin(pitch * Mathf.Deg2Rad));
            targetFocus = bounds.Clamp(targetFocus - ScreenToGround(viewDelta) * metresPerPixel);

            // Smoothing a drag feels like lag, so follow the hand immediately.
            Focus = targetFocus;
        }

        /// <summary>Rotates around the focus point. Positive values turn the view clockwise.</summary>
        public void Rotate(float direction, float deltaTime) =>
            targetYaw += Mathf.Clamp(direction, -1f, 1f) * rotationSpeed * deltaTime;

        /// <summary>Zooms proportionally: positive steps zoom in, negative steps zoom out.</summary>
        public void ZoomBy(float steps) =>
            targetZoom = Mathf.Clamp(targetZoom * Mathf.Exp(-steps), minZoom, maxZoom);

        /// <summary>Restores the default angle and zoom without moving the focus point.</summary>
        public void ResetView()
        {
            // Turn back by the shortest route even after several full rotations.
            targetYaw = Yaw + Mathf.DeltaAngle(Yaw, defaultYaw);
            targetZoom = Mathf.Clamp(defaultZoom, minZoom, maxZoom);
        }

        // Exponential smoothing produces the same motion at 30 FPS and at 144 FPS.
        private static float Smoothing(float sharpness, float deltaTime) => 1f - Mathf.Exp(-sharpness * deltaTime);

        private Vector3 ScreenToGround(Vector2 screenDirection) =>
            Quaternion.Euler(0f, targetYaw, 0f) * new Vector3(screenDirection.x, 0f, screenDirection.y);

        /// <summary>
        /// Places the camera just far enough back to see the whole visible ground, and fits the clip planes
        /// tightly around it. URP limits shadow range to the far plane, so a tight fit also keeps the
        /// shadow map sharp at every zoom level.
        /// </summary>
        private void ApplyToCamera()
        {
            float pitchRadians = pitch * Mathf.Deg2Rad;
            float groundHalfDepth = Zoom / Mathf.Tan(pitchRadians);
            float sceneryHalfDepth = maxSceneryHeight / Mathf.Sin(pitchRadians);
            float halfDepth = groundHalfDepth + sceneryHalfDepth;
            float distance = halfDepth + NearClip;

            Quaternion rotation = Quaternion.Euler(pitch, Yaw, 0f);
            transform.SetPositionAndRotation(Focus - rotation * Vector3.forward * distance, rotation);

            controlledCamera.orthographicSize = Zoom;
            controlledCamera.nearClipPlane = NearClip;
            controlledCamera.farClipPlane = (distance + halfDepth) * FarClipPadding;
        }

        private void OnValidate()
        {
            maxZoom = Mathf.Max(minZoom, maxZoom);
            defaultZoom = Mathf.Clamp(defaultZoom, minZoom, maxZoom);
        }
    }
}
