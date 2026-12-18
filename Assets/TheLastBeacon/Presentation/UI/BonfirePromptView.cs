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

            Font font = Resources.Load<Font>("Fonts/Cinzel-Regular");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            if (font == null || font.material == null)
            {
                throw new InvalidOperationException("No font for the bonfire prompt.");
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

            const int width = 64;
            var texture = new Texture2D(width, 1, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int x = 0; x < width; x++)
            {
                float u = Mathf.Abs(((x + 0.5f) / width * 2f) - 1f);
                float a = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.15f, 1f, u));
                texture.SetPixel(x, 0, new Color(1f, 1f, 1f, a));
            }

            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, width, 1f), new Vector2(0.5f, 0.5f), 1f);

            var plateObject = new GameObject("Plate");
            plateObject.transform.SetParent(canvasObject.transform, false);
            var plate = plateObject.AddComponent<Image>();
            plate.sprite = sprite;
            plate.color = new Color(0f, 0f, 0f, 0.8f);
            plate.raycastTarget = false;
            RectTransform plateRect = plate.rectTransform;
            plateRect.anchorMin = new Vector2(0.5f, 0f);
            plateRect.anchorMax = new Vector2(0.5f, 0f);
            plateRect.pivot = new Vector2(0.5f, 0f);
            plateRect.anchoredPosition = new Vector2(0f, 190f);
            plateRect.sizeDelta = new Vector2(760f, 54f);

            var textObject = new GameObject("Label");
            textObject.transform.SetParent(plateObject.transform, false);
            var text = textObject.AddComponent<Text>();
            text.font = font;
            text.material = font.material;
            text.fontSize = 30;
            text.alignment = TextAnchor.MiddleCenter;
            text.color = new Color(0.95f, 0.88f, 0.72f, 1f);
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
