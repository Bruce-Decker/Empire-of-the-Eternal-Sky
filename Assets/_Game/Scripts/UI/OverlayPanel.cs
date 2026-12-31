using UnityEngine;
using UnityEngine.UI;

namespace EternalSky.UI
{
    /// <summary>A dark, click-through text panel for debug information, built without external assets.</summary>
    public sealed class OverlayPanel
    {
        private readonly GameObject canvasObject;
        private readonly Text label;

        /// <param name="corner">Screen corner to dock to: (0, 1) is top left, (1, 1) is top right.</param>
        public OverlayPanel(string panelName, Transform parent, Vector2 corner)
        {
            canvasObject = new GameObject(panelName, typeof(Canvas), typeof(CanvasScaler));
            canvasObject.transform.SetParent(parent, worldPositionStays: false);

            var canvas = canvasObject.GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 1000;

            var scaler = canvasObject.GetComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 1f;

            var background = new GameObject("Background", typeof(Image), typeof(VerticalLayoutGroup), typeof(ContentSizeFitter));
            background.transform.SetParent(canvasObject.transform, worldPositionStays: false);
            var image = background.GetComponent<Image>();
            image.color = new Color(0.05f, 0.05f, 0.05f, 0.72f);
            image.raycastTarget = false;

            var rect = (RectTransform)background.transform;
            rect.anchorMin = rect.anchorMax = rect.pivot = corner;
            rect.anchoredPosition = new Vector2(corner.x > 0.5f ? -16f : 16f, corner.y > 0.5f ? -16f : 16f);

            background.GetComponent<VerticalLayoutGroup>().padding = new RectOffset(14, 14, 10, 10);
            var fitter = background.GetComponent<ContentSizeFitter>();
            fitter.horizontalFit = ContentSizeFitter.FitMode.PreferredSize;
            fitter.verticalFit = ContentSizeFitter.FitMode.PreferredSize;

            var textObject = new GameObject("Text", typeof(Text));
            textObject.transform.SetParent(background.transform, worldPositionStays: false);
            label = textObject.GetComponent<Text>();
            label.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            label.fontSize = 20;
            label.color = new Color(0.94f, 0.91f, 0.82f);
            label.raycastTarget = false;
        }

        public string Text
        {
            get => label.text;
            set => label.text = value;
        }

        public bool Visible
        {
            get => canvasObject.activeSelf;
            set => canvasObject.SetActive(value);
        }
    }
}
