using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.Enemy;
using TheLastBeacon.Presentation.Enemy;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// The enemy's name and health across the bottom of the screen while it fights.
    /// A pale trail shows the health just lost and catches up after a moment.
    /// It fades in on engagement and out a while after the fight ends or the enemy falls.
    /// </summary>
    public sealed class BossHealthBar : MonoBehaviour
    {
        const float Width = 1000f;
        const float LingerSeconds = 4f;
        const float DeathLinger = 1.5f;
        const float TrailHold = 0.7f;

        CombatActor _enemy;
        EnemyBrain _brain;
        CanvasGroup _group;
        Image _fill;
        Image _trail;
        float _trailValue = 1f;
        float _lastValue = 1f;
        float _trailAt;
        float _lastSeen = float.NegativeInfinity;
        float _diedAt = -1f;

        public bool Visible
        {
            get { return _group != null && _group.alpha > 0.01f; }
        }

        public float Fill
        {
            get { return _fill != null ? _fill.fillAmount : 0f; }
        }

        public static BossHealthBar Create(Transform parent, CombatActor enemy, EnemyBrain brain, string title)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var canvasObject = new GameObject("BossHealthBar");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 105;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var group = canvasObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            Sprite white = WhiteSprite();
            Image frame = Bar(canvasObject.transform, "Frame", white, new Color(0.02f, 0.02f, 0.02f, 0.85f), Width + 6f, 18f, false, 0f);
            frame.rectTransform.anchoredPosition = new Vector2(0f, 96f);
            Bar(frame.transform, "Back", white, new Color(0.12f, 0.05f, 0.05f, 0.95f), Width, 12f, false, 0.5f);
            Image trail = Bar(frame.transform, "Trail", white, new Color(0.86f, 0.68f, 0.32f, 1f), Width, 12f, true, 0.5f);
            Image fill = Bar(frame.transform, "Fill", white, new Color(0.56f, 0.07f, 0.06f, 1f), Width, 12f, true, 0.5f);

            Font font = Resources.Load<Font>("Fonts/Cinzel-Regular");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            var labelObject = new GameObject("Name");
            labelObject.transform.SetParent(canvasObject.transform, false);
            var label = labelObject.AddComponent<Text>();
            label.font = font;
            label.fontSize = 30;
            label.alignment = TextAnchor.LowerLeft;
            label.color = new Color(0.92f, 0.88f, 0.8f, 1f);
            label.horizontalOverflow = HorizontalWrapMode.Overflow;
            label.verticalOverflow = VerticalWrapMode.Overflow;
            label.supportRichText = false;
            label.raycastTarget = false;
            label.text = title;
            RectTransform labelRect = label.rectTransform;
            labelRect.anchorMin = new Vector2(0.5f, 0f);
            labelRect.anchorMax = new Vector2(0.5f, 0f);
            labelRect.pivot = new Vector2(0f, 0f);
            labelRect.sizeDelta = new Vector2(Width, 40f);
            labelRect.anchoredPosition = new Vector2(-Width * 0.5f, 110f);
            var shadow = labelObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);

            var bar = canvasObject.AddComponent<BossHealthBar>();
            bar._enemy = enemy ?? throw new ArgumentNullException(nameof(enemy));
            bar._brain = brain ?? throw new ArgumentNullException(nameof(brain));
            bar._group = group;
            bar._fill = fill;
            bar._trail = trail;
            bar._lastValue = bar.Ratio();
            bar._trailValue = bar._lastValue;
            return bar;
        }

        void Update()
        {
            float value = Ratio();
            if (value < _lastValue - 0.0001f)
            {
                _trailAt = Time.time + TrailHold;
            }
            else if (value > _lastValue + 0.0001f)
            {
                _trailValue = value;
            }

            _lastValue = value;
            if (Time.time >= _trailAt)
            {
                _trailValue = Mathf.MoveTowards(_trailValue, value, 0.6f * Time.deltaTime);
            }

            _trailValue = Mathf.Max(_trailValue, value);
            _fill.fillAmount = value;
            _trail.fillAmount = _trailValue;

            if (EnemyEngagement.IsEngaged(_brain))
            {
                _lastSeen = Time.time;
            }

            if (_enemy.IsDead)
            {
                if (_diedAt < 0f)
                {
                    _diedAt = Time.time;
                }
            }
            else
            {
                _diedAt = -1f;
            }

            bool show = _diedAt >= 0f
                ? Time.time - _diedAt < DeathLinger
                : Time.time - _lastSeen < LingerSeconds;
            float target = show ? 1f : 0f;
            _group.alpha = Mathf.MoveTowards(_group.alpha, target, (show ? 2.5f : 1f) * Time.deltaTime);
        }

        float Ratio()
        {
            float maximum = _enemy.Health.Maximum;
            return maximum > 0f ? Mathf.Clamp01(_enemy.Health.Current / maximum) : 0f;
        }

        static Image Bar(Transform parent, string name, Sprite sprite, Color color, float width, float height, bool filled, float anchorY)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            var image = item.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            if (filled)
            {
                image.type = Image.Type.Filled;
                image.fillMethod = Image.FillMethod.Horizontal;
                image.fillOrigin = (int)Image.OriginHorizontal.Left;
                image.fillAmount = 1f;
            }

            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0.5f, anchorY);
            rect.anchorMax = rect.anchorMin;
            rect.pivot = new Vector2(0.5f, 0.5f);
            rect.sizeDelta = new Vector2(width, height);
            rect.anchoredPosition = Vector2.zero;
            return image;
        }

        static Sprite WhiteSprite()
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}
