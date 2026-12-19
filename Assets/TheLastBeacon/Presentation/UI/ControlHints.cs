using System;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.Enemy;
using TheLastBeacon.Presentation.Enemy;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// First-run control hints in three steps: moving once the title is gone, attacking
    /// after that, and guarding, dodging and locking on when the guard first engages. Each
    /// step leaves once the player has tried it or after a while. When the last step is done
    /// the run is remembered in PlayerPrefs and the hints are not shown again.
    /// It only reads input; it never consumes it.
    /// </summary>
    public sealed class ControlHints : MonoBehaviour
    {
        public const string SeenKey = "TheLastBeacon.HintsSeen";

        const float FadeIn = 0.6f;
        const float FadeOut = 0.8f;
        const float StartDelay = 1.2f;

        static readonly Step[] Steps =
        {
            new Step(new[] { "W A S D", "Shift", "Space" }, new[] { "move", "run", "jump" }, 12f, false),
            new Step(new[] { "Left mouse", "Right mouse", "R" }, new[] { "light attack", "heavy attack", "drink from flask" }, 14f, false),
            new Step(new[] { "Q", "Alt", "Middle mouse" }, new[] { "block", "dodge", "lock on" }, 16f, true)
        };

        IPlayerInput _input;
        EnemyBrain _guard;
        GameMenus _menus;
        CanvasGroup _group;
        Text _keys;
        Text _actions;
        int _step = -1;
        float _shownFor;
        float _progress;
        float _readyAt = -1f;
        bool _leaving;

        public int CurrentStep
        {
            get { return _step; }
        }

        public bool Visible
        {
            get { return _group != null && _group.alpha > 0.01f; }
        }

        public static ControlHints Create(Transform parent, IPlayerInput input, EnemyBrain guard, GameMenus menus)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var canvasObject = new GameObject("ControlHints");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 108;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var group = canvasObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.interactable = false;
            group.blocksRaycasts = false;

            Font font = Resources.Load<Font>("Fonts/Cinzel-Regular");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            Plate(canvasObject.transform);
            var hints = canvasObject.AddComponent<ControlHints>();
            hints._input = input ?? throw new ArgumentNullException(nameof(input));
            hints._guard = guard ?? throw new ArgumentNullException(nameof(guard));
            hints._menus = menus;
            hints._group = group;
            hints._keys = Column(canvasObject.transform, font, 64f, 230f, TextAnchor.UpperRight, new Color(0.93f, 0.76f, 0.46f, 1f));
            hints._actions = Column(canvasObject.transform, font, 318f, 300f, TextAnchor.UpperLeft, new Color(0.92f, 0.88f, 0.8f, 0.92f));
            if (PlayerPrefs.GetInt(SeenKey, 0) == 1)
            {
                hints.enabled = false;
            }

            return hints;
        }

        /// <summary>
        /// Forgets that the hints were seen and starts them again from the first step.
        /// </summary>
        public void Replay()
        {
            PlayerPrefs.DeleteKey(SeenKey);
            PlayerPrefs.Save();
            _step = -1;
            _readyAt = -1f;
            _leaving = false;
            _group.alpha = 0f;
            enabled = true;
        }

        void Update()
        {
            bool blocked = _menus != null && (_menus.IsTitleUp || _menus.IsPaused);
            if (blocked)
            {
                _readyAt = -1f;
                return;
            }

            if (_readyAt < 0f)
            {
                _readyAt = Time.time + StartDelay;
            }

            if (_step < 0)
            {
                if (Time.time >= _readyAt)
                {
                    Begin(0);
                }

                return;
            }

            if (_step >= Steps.Length)
            {
                return;
            }

            Step step = Steps[_step];
            if (step.WaitsForFight && _shownFor <= 0f && !_leaving)
            {
                if (!EnemyEngagement.IsEngaged(_guard))
                {
                    return;
                }
            }

            _shownFor += Time.deltaTime;
            if (!_leaving)
            {
                _progress += Tried(_step);
                if (_progress >= 1f || _shownFor >= step.Seconds)
                {
                    _leaving = true;
                    _shownFor = 0f;
                }

                _group.alpha = Mathf.MoveTowards(_group.alpha, 1f, Time.deltaTime / FadeIn);
                return;
            }

            _group.alpha = Mathf.MoveTowards(_group.alpha, 0f, Time.deltaTime / FadeOut);
            if (_group.alpha <= 0f)
            {
                Begin(_step + 1);
            }
        }

        void Begin(int index)
        {
            _step = index;
            _shownFor = 0f;
            _progress = 0f;
            _leaving = false;
            if (index >= Steps.Length)
            {
                PlayerPrefs.SetInt(SeenKey, 1);
                PlayerPrefs.Save();
                enabled = false;
                return;
            }

            _keys.text = string.Join("\n", Steps[index].Keys);
            _actions.text = string.Join("\n", Steps[index].Actions);
        }

        float Tried(int index)
        {
            switch (index)
            {
                case 0:
                    InputVector2 move = _input.Move;
                    bool moving = (move.X * move.X) + (move.Y * move.Y) > 0.25f;
                    return moving ? Time.deltaTime / 2f : 0f;
                case 1:
                    return _input.LightAttackPressed || _input.HeavyAttackPressed ? 0.5f : 0f;
                default:
                    bool guard = _input.DodgePressed || _input.LockOnPressed || (_input.BlockHeld && _progress < 0.5f);
                    return guard ? 0.5f : 0f;
            }
        }

        static void Plate(Transform parent)
        {
            const int Width = 64;
            const int Height = 32;
            var texture = new Texture2D(Width, Height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < Height; y++)
            {
                float v = y / (float)(Height - 1);
                float across = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0f, 0.3f, v))
                    * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(1f, 0.7f, v));
                for (int x = 0; x < Width; x++)
                {
                    float u = x / (float)(Width - 1);
                    float along = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 1f, u));
                    texture.SetPixel(x, y, new Color(1f, 1f, 1f, along * across));
                }
            }

            texture.Apply();
            var item = new GameObject("Plate");
            item.transform.SetParent(parent, false);
            var image = item.AddComponent<Image>();
            image.sprite = Sprite.Create(texture, new Rect(0f, 0f, Width, Height), new Vector2(0f, 0.5f), 1f);
            image.color = new Color(0f, 0f, 0f, 0.85f);
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = Vector2.zero;
            rect.anchoredPosition = new Vector2(0f, 190f);
            rect.sizeDelta = new Vector2(760f, 200f);
        }

        static Text Column(Transform parent, Font font, float left, float width, TextAnchor anchor, Color color)
        {
            var item = new GameObject("Column");
            item.transform.SetParent(parent, false);
            var text = item.AddComponent<Text>();
            text.font = font;
            text.fontSize = 28;
            text.lineSpacing = 1.15f;
            text.alignment = anchor;
            text.color = color;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.zero;
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(left, 340f);
            rect.sizeDelta = new Vector2(width, 130f);
            var shadow = item.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.8f);
            shadow.effectDistance = new Vector2(2f, -2f);
            return text;
        }

        readonly struct Step
        {
            public Step(string[] keys, string[] actions, float seconds, bool waitsForFight)
            {
                Keys = keys;
                Actions = actions;
                Seconds = seconds;
                WaitsForFight = waitsForFight;
            }

            public string[] Keys { get; }

            public string[] Actions { get; }

            public float Seconds { get; }

            public bool WaitsForFight { get; }
        }
    }
}
