using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// The flask's charges as small diamonds under the stamina bar: gold while full, dim
    /// once spent. A charge that was just spent flares and shrinks away. It only reads the flask.
    /// </summary>
    public sealed class FlaskCounter : MonoBehaviour
    {
        const float Left = 52f;
        const float Top = 92f;
        const float Size = 15f;
        const float Gap = 26f;
        const float SpendSeconds = 0.35f;

        static readonly Color FullColor = new Color(1f, 0.74f, 0.32f, 1f);
        static readonly Color EmptyColor = new Color(0.22f, 0.16f, 0.1f, 0.85f);

        HealingFlask _flask;
        Image[] _pips;
        int _shown;
        float _spentAt = -1f;
        int _spentIndex;

        public static FlaskCounter Create(Transform parent, HealingFlask flask)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var canvasObject = new GameObject("FlaskCanvas");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var counter = canvasObject.AddComponent<FlaskCounter>();
            counter._flask = flask ?? throw new ArgumentNullException(nameof(flask));
            counter._pips = new Image[0];
            counter.EnsurePips();
            counter._shown = flask.Charges;
            counter.Paint();
            return counter;
        }

        void Update()
        {
            if (_pips.Length != _flask.MaxCharges)
            {
                EnsurePips();
                Paint();
            }

            int charges = _flask.Charges;
            if (charges < _shown)
            {
                _spentIndex = charges;
                _spentAt = Time.time;
            }

            if (charges != _shown)
            {
                _shown = charges;
                Paint();
            }

            if (_spentAt >= 0f)
            {
                float t = (Time.time - _spentAt) / SpendSeconds;
                Image pip = _pips[_spentIndex];
                if (t >= 1f || _spentIndex < _shown)
                {
                    _spentAt = -1f;
                    pip.rectTransform.localScale = Vector3.one;
                    Paint();
                }
                else
                {
                    pip.color = Color.Lerp(Color.white, EmptyColor, t);
                    pip.rectTransform.localScale = Vector3.one * Mathf.Lerp(1.6f, 1f, t);
                }
            }
        }

        void EnsurePips()
        {
            int count = _flask.MaxCharges;
            if (count <= _pips.Length)
            {
                return;
            }

            var pips = new Image[count];
            Array.Copy(_pips, pips, _pips.Length);
            for (int i = _pips.Length; i < count; i++)
            {
                Pip(transform, Left + (i * Gap), Size + 5f, new Color(0f, 0f, 0f, 0.7f));
                pips[i] = Pip(transform, Left + (i * Gap), Size, FullColor);
            }

            _pips = pips;
        }

        void Paint()
        {
            for (int i = 0; i < _pips.Length; i++)
            {
                _pips[i].color = i < _shown ? FullColor : EmptyColor;
            }
        }

        static Image Pip(Transform parent, float x, float size, Color color)
        {
            var item = new GameObject("FlaskPip");
            item.transform.SetParent(parent, false);
            var image = item.AddComponent<Image>();
            image.color = color;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.anchoredPosition = new Vector2(x + (Size * 0.5f), -(Top + (Size * 0.5f)));
            rect.sizeDelta = new Vector2(size, size);
            rect.localRotation = Quaternion.Euler(0f, 0f, 45f);
            return image;
        }
    }
}
