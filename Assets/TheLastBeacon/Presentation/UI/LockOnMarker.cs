using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// A small glowing dot on the locked target, drawn a little above the lock point so
    /// it sits on the chest. It only reads the lock; the camera still aims at the lock point.
    /// Runs after the camera rig so the dot does not trail the view.
    /// </summary>
    [DefaultExecutionOrder(1000)]
    public sealed class LockOnMarker : MonoBehaviour
    {
        const float Lift = 0.35f;
        const float AppearSeconds = 0.16f;
        const float FadeSeconds = 0.12f;

        TargetLockOnController _lock;
        CanvasGroup _group;
        RectTransform _mark;
        Image _halo;
        Camera _camera;
        float _shown;
        float _lockedAt;
        bool _wasLocked;

        public bool Visible
        {
            get { return _group != null && _group.alpha > 0.01f; }
        }

        public Vector2 ScreenPosition
        {
            get { return _mark != null ? (Vector2)_mark.position : Vector2.zero; }
        }

        public static LockOnMarker Create(Transform parent, TargetLockOnController lockOn)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var canvasObject = new GameObject("LockOnMarker");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 95;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var group = canvasObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            var markObject = new GameObject("Mark", typeof(RectTransform));
            markObject.transform.SetParent(canvasObject.transform, false);
            var mark = (RectTransform)markObject.transform;
            mark.anchorMin = Vector2.zero;
            mark.anchorMax = Vector2.zero;
            mark.sizeDelta = Vector2.zero;

            Sprite glow = GlowSprite();
            Image halo = Dot(mark, glow, 58f, new Color(1f, 0.62f, 0.3f, 0.35f));
            Dot(mark, glow, 20f, new Color(1f, 0.95f, 0.84f, 1f));

            var marker = canvasObject.AddComponent<LockOnMarker>();
            marker._lock = lockOn ?? throw new ArgumentNullException(nameof(lockOn));
            marker._group = group;
            marker._mark = mark;
            marker._halo = halo;
            return marker;
        }

        void LateUpdate()
        {
            bool locked = _lock.IsLocked;
            if (locked && !_wasLocked)
            {
                _lockedAt = Time.time;
            }

            _wasLocked = locked;
            bool onScreen = false;
            if (locked)
            {
                if (_camera == null || !_camera.isActiveAndEnabled)
                {
                    _camera = Camera.main;
                }

                if (_camera != null)
                {
                    WorldPoint focus = _lock.Focus;
                    Vector3 screen = _camera.WorldToScreenPoint(new Vector3(focus.X, focus.Y + Lift, focus.Z));
                    if (screen.z > 0.1f)
                    {
                        _mark.position = new Vector3(screen.x, screen.y, 0f);
                        onScreen = true;
                    }
                }
            }

            float target = locked && onScreen ? 1f : 0f;
            float rate = target > _shown ? 1f / AppearSeconds : 1f / FadeSeconds;
            _shown = Mathf.MoveTowards(_shown, target, rate * Time.deltaTime);
            _group.alpha = _shown;

            float grow = Mathf.Clamp01((Time.time - _lockedAt) / AppearSeconds);
            float scale = Mathf.Lerp(1.8f, 1f, 1f - ((1f - grow) * (1f - grow)));
            _mark.localScale = Vector3.one * scale;
            Color halo = _halo.color;
            halo.a = 0.28f + (0.12f * Mathf.Sin(Time.time * 2f * Mathf.PI * 0.8f));
            _halo.color = halo;
        }

        static Image Dot(Transform parent, Sprite sprite, float size, Color color)
        {
            var item = new GameObject("Dot");
            item.transform.SetParent(parent, false);
            var image = item.AddComponent<Image>();
            image.sprite = sprite;
            image.color = color;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.sizeDelta = new Vector2(size, size);
            rect.anchoredPosition = Vector2.zero;
            return image;
        }

        static Sprite GlowSprite()
        {
            const int Size = 64;
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            float centre = (Size - 1) * 0.5f;
            for (int y = 0; y < Size; y++)
            {
                for (int x = 0; x < Size; x++)
                {
                    float dx = (x - centre) / centre;
                    float dy = (y - centre) / centre;
                    float r = Mathf.Sqrt((dx * dx) + (dy * dy));
                    float core = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.25f, 0.45f, r));
                    float glow = Mathf.Pow(Mathf.Clamp01(1f - r), 2.2f) * 0.6f;
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(core + glow)));
                }
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, Size, Size), new Vector2(0.5f, 0.5f), 100f);
        }
    }
}
