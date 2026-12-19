using System;
using TheLastBeacon.Domain.World;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// The carried souls in the lower right corner. A gain shows as a fading "+N" above the
    /// number while the number counts up to it; a loss drops the number at once. It only
    /// reads the purse.
    /// </summary>
    public sealed class SoulCounter : MonoBehaviour
    {
        const float CountSeconds = 0.8f;
        const float PopSeconds = 1.8f;

        static readonly Color NumberColor = new Color(0.92f, 0.88f, 0.78f, 1f);
        static readonly Color GainColor = new Color(0.7f, 1f, 0.9f, 1f);

        SoulPurse _purse;
        Text _number;
        Text _gain;
        float _shown;
        int _target;
        float _countSpeed;
        float _gainAt = -1f;
        int _gainAmount;

        public int Shown
        {
            get { return Mathf.RoundToInt(_shown); }
        }

        public static SoulCounter Create(Transform parent, SoulPurse purse)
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

            var canvasObject = new GameObject("SoulCanvas");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var plateObject = new GameObject("Plate");
            plateObject.transform.SetParent(canvasObject.transform, false);
            var plate = plateObject.AddComponent<Image>();
            plate.color = new Color(0f, 0f, 0f, 0.55f);
            plate.raycastTarget = false;
            RectTransform plateRect = plate.rectTransform;
            plateRect.anchorMin = new Vector2(1f, 0f);
            plateRect.anchorMax = new Vector2(1f, 0f);
            plateRect.pivot = new Vector2(1f, 0f);
            plateRect.anchoredPosition = new Vector2(-60f, 56f);
            plateRect.sizeDelta = new Vector2(230f, 52f);

            var counter = canvasObject.AddComponent<SoulCounter>();
            counter._purse = purse ?? throw new ArgumentNullException(nameof(purse));
            counter._number = Label(plateObject.transform, font, 34, NumberColor, Vector2.zero);
            counter._gain = Label(plateObject.transform, font, 26, GainColor, new Vector2(0f, 50f));
            counter._gain.enabled = false;
            counter._target = purse.Carried;
            counter._shown = purse.Carried;
            counter._number.text = purse.Carried.ToString();
            return counter;
        }

        void Update()
        {
            int carried = _purse.Carried;
            if (carried != _target)
            {
                if (carried > _target)
                {
                    _gainAmount = carried - _target;
                    _gainAt = Time.time;
                    _countSpeed = Mathf.Max(1f, (carried - _shown) / CountSeconds);
                }
                else
                {
                    _shown = carried;
                }

                _target = carried;
            }

            if (_shown < _target)
            {
                _shown = Mathf.Min(_target, _shown + (_countSpeed * Time.deltaTime));
            }

            _number.text = Mathf.RoundToInt(_shown).ToString();

            if (_gainAt >= 0f)
            {
                float t = (Time.time - _gainAt) / PopSeconds;
                if (t >= 1f)
                {
                    _gainAt = -1f;
                    _gain.enabled = false;
                }
                else
                {
                    _gain.enabled = true;
                    _gain.text = "+" + _gainAmount;
                    Color color = GainColor;
                    color.a = t < 0.1f ? t / 0.1f : 1f - Mathf.Clamp01((t - 0.6f) / 0.4f);
                    _gain.color = color;
                    _gain.rectTransform.anchoredPosition = new Vector2(-3f, 50f + (14f * t));
                }
            }
        }

        static Text Label(Transform parent, Font font, int size, Color color, Vector2 offset)
        {
            var item = new GameObject("Label");
            item.transform.SetParent(parent, false);
            var text = item.AddComponent<Text>();
            text.font = font;
            text.material = font.material;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleRight;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = new Vector2(12f, 0f) + offset;
            rect.offsetMax = new Vector2(-18f, 0f) + offset;
            return text;
        }
    }
}
