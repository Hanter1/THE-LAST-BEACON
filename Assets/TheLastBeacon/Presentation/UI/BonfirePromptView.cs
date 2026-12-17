using System;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// Draws the rest line. It does not know about health, stamina, or checkpoints.
    /// </summary>
    public sealed class BonfirePromptView : MonoBehaviour
    {
        Text _label;
        Image _plate;

        public string Message
        {
            get
            {
                if (_label == null || !_label.enabled)
                {
                    return string.Empty;
                }

                return _label.text;
            }
        }

        public static BonfirePromptView Create(Transform parent)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null || font.material == null)
            {
                throw new InvalidOperationException(
                    "Built-in font 'LegacyRuntime.ttf' was not found.");
            }

            var canvasObject = new GameObject("BonfirePrompt");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 110;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);

            var plateObject = new GameObject("Plate");
            plateObject.transform.SetParent(canvasObject.transform, false);
            var plate = plateObject.AddComponent<Image>();
            plate.sprite = sprite;
            plate.color = new Color(0.05f, 0.05f, 0.06f, 0.82f);
            plate.raycastTarget = false;
            RectTransform plateRect = plate.rectTransform;
            plateRect.anchorMin = new Vector2(0.5f, 1f);
            plateRect.anchorMax = new Vector2(0.5f, 1f);
            plateRect.pivot = new Vector2(0.5f, 1f);
            plateRect.anchoredPosition = new Vector2(0f, -28f);
            plateRect.sizeDelta = new Vector2(280f, 52f);

            var textObject = new GameObject("Label");
            textObject.transform.SetParent(plateObject.transform, false);
            var text = textObject.AddComponent<Text>();
            text.font = font;
            text.material = font.material;
            text.fontSize = 28;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.96f, 0.9f, 0.78f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = string.Empty;
            text.enabled = false;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var view = canvasObject.AddComponent<BonfirePromptView>();
            view._label = text;
            view._plate = plate;
            plate.enabled = false;
            return view;
        }

        public void SetMessage(string message)
        {
            if (_label == null || _plate == null)
            {
                throw new InvalidOperationException("Bonfire prompt is not initialized.");
            }

            bool show = !string.IsNullOrEmpty(message);
            _label.enabled = show;
            _plate.enabled = show;
            if (show)
            {
                _label.text = message;
            }
        }
    }
}
