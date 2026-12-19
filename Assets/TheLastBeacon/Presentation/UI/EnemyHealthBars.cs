using System;
using System.Collections.Generic;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// Small health bars over lesser foes. A bar shows once its foe is hurt or locked,
    /// and fades a few seconds after the last hit. The number beside it sums a run of hits.
    /// Runs after the camera rig so the bars do not trail the view.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class EnemyHealthBars : MonoBehaviour
    {
        const float Width = 110f;
        const float Height = 7f;
        const float HeadHeight = 1.7f;
        const float MaxDistance = 30f;
        const float LingerSeconds = 4f;
        const float DeathLinger = 1.2f;
        const float ComboSeconds = 2.5f;
        const float TrailHold = 0.6f;

        sealed class Entry
        {
            public CombatActor Actor;
            public Transform Anchor;
            public float Height;
            public CanvasGroup Group;
            public RectTransform Root;
            public Image Fill;
            public Image Trail;
            public Text Sum;
            public float LastHealth;
            public float TrailValue = 1f;
            public float TrailAt;
            public float LastHitAt = float.NegativeInfinity;
            public float DiedAt = -1f;
            public float Combo;
        }

        readonly List<Entry> _entries = new List<Entry>();
        TargetLockOnController _lock;
        Transform _canvas;
        Sprite _white;
        Font _font;
        Camera _camera;

        public int Count
        {
            get { return _entries.Count; }
        }

        public bool IsShown(int index)
        {
            return _entries[index].Group.alpha > 0.01f;
        }

        public int ComboOf(int index)
        {
            return Mathf.RoundToInt(_entries[index].Combo);
        }

        public static EnemyHealthBars Create(Transform parent, TargetLockOnController lockOn)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var canvasObject = new GameObject("EnemyHealthBars");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 94;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Font font = Resources.Load<Font>("Fonts/Cinzel-Regular");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            var bars = canvasObject.AddComponent<EnemyHealthBars>();
            bars._lock = lockOn;
            bars._canvas = canvasObject.transform;
            bars._white = WhiteSprite();
            bars._font = font;
            return bars;
        }

        public void Track(CombatActor actor, Transform anchor, float headHeight = HeadHeight)
        {
            if (actor == null)
            {
                throw new ArgumentNullException(nameof(actor));
            }

            if (anchor == null)
            {
                throw new ArgumentNullException(nameof(anchor));
            }

            var rootObject = new GameObject("Bar_" + actor.Id, typeof(RectTransform));
            rootObject.transform.SetParent(_canvas, false);
            var root = (RectTransform)rootObject.transform;
            root.anchorMin = Vector2.zero;
            root.anchorMax = Vector2.zero;
            root.sizeDelta = Vector2.zero;
            var group = rootObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            Bar(root, "Frame", new Color(0.02f, 0.02f, 0.02f, 0.85f), Width + 4f, Height + 4f, false);
            Bar(root, "Back", new Color(0.12f, 0.05f, 0.05f, 0.95f), Width, Height, false);
            Image trail = Bar(root, "Trail", new Color(0.86f, 0.68f, 0.32f, 1f), Width, Height, true);
            Image fill = Bar(root, "Fill", new Color(0.56f, 0.07f, 0.06f, 1f), Width, Height, true);

            var sumObject = new GameObject("Sum");
            sumObject.transform.SetParent(root, false);
            var sum = sumObject.AddComponent<Text>();
            sum.font = _font;
            sum.fontSize = 22;
            sum.alignment = TextAnchor.MiddleLeft;
            sum.color = new Color(0.92f, 0.88f, 0.8f, 1f);
            sum.horizontalOverflow = HorizontalWrapMode.Overflow;
            sum.verticalOverflow = VerticalWrapMode.Overflow;
            sum.supportRichText = false;
            sum.raycastTarget = false;
            RectTransform sumRect = sum.rectTransform;
            sumRect.sizeDelta = new Vector2(80f, 30f);
            sumRect.pivot = new Vector2(0f, 0.5f);
            sumRect.anchoredPosition = new Vector2((Width * 0.5f) + 8f, 1f);
            var shadow = sumObject.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(1.5f, -1.5f);

            _entries.Add(new Entry
            {
                Actor = actor,
                Anchor = anchor,
                Height = headHeight,
                Group = group,
                Root = root,
                Fill = fill,
                Trail = trail,
                Sum = sum,
                LastHealth = actor.Health.Current,
            });
        }

        void LateUpdate()
        {
            if (_camera == null || !_camera.isActiveAndEnabled)
            {
                _camera = Camera.main;
            }

            for (int i = 0; i < _entries.Count; i++)
            {
                Step(_entries[i]);
            }
        }

        void Step(Entry entry)
        {
            Health health = entry.Actor.Health;
            float current = health.Current;
            if (current < entry.LastHealth - 0.0001f)
            {
                if (Time.time - entry.LastHitAt > ComboSeconds)
                {
                    entry.Combo = 0f;
                }

                entry.Combo += entry.LastHealth - current;
                entry.LastHitAt = Time.time;
                entry.TrailAt = Time.time + TrailHold;
            }
            else if (current > entry.LastHealth + 0.0001f)
            {
                entry.Combo = 0f;
                entry.LastHitAt = float.NegativeInfinity;
            }

            entry.LastHealth = current;
            float value = health.Maximum > 0f ? Mathf.Clamp01(current / health.Maximum) : 0f;
            if (Time.time >= entry.TrailAt)
            {
                entry.TrailValue = Mathf.MoveTowards(entry.TrailValue, value, 0.6f * Time.deltaTime);
            }

            entry.TrailValue = Mathf.Max(entry.TrailValue, value);
            entry.Fill.fillAmount = value;
            entry.Trail.fillAmount = entry.TrailValue;

            if (Time.time - entry.LastHitAt > ComboSeconds)
            {
                entry.Combo = 0f;
            }

            entry.Sum.text = entry.Combo >= 0.5f ? Mathf.RoundToInt(entry.Combo).ToString() : string.Empty;

            if (entry.Actor.IsDead)
            {
                if (entry.DiedAt < 0f)
                {
                    entry.DiedAt = Time.time;
                }
            }
            else
            {
                entry.DiedAt = -1f;
            }

            bool locked = _lock != null && _lock.CurrentId == entry.Actor.Id;
            bool wanted = entry.DiedAt >= 0f
                ? Time.time - entry.DiedAt < DeathLinger
                : locked || Time.time - entry.LastHitAt < LingerSeconds;

            bool onScreen = false;
            if (wanted && _camera != null)
            {
                Vector3 head = entry.Anchor.position + (Vector3.up * entry.Height);
                Vector3 screen = _camera.WorldToScreenPoint(head);
                if (screen.z > 0.1f && screen.z < MaxDistance)
                {
                    entry.Root.position = new Vector3(screen.x, screen.y, 0f);
                    onScreen = true;
                }
            }

            bool show = wanted && onScreen;
            entry.Group.alpha = Mathf.MoveTowards(entry.Group.alpha, show ? 1f : 0f, (show ? 6f : 2f) * Time.deltaTime);
        }

        Image Bar(Transform parent, string name, Color color, float width, float height, bool filled)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            var image = item.AddComponent<Image>();
            image.sprite = _white;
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
