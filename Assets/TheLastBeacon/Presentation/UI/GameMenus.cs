using System;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// The title over the live scene at start and the pause menu on Escape. While either
    /// is up, gameplay input reads as released. Pausing stops time and audio; it is not
    /// offered while the player is dead. Menus run on unscaled time.
    /// </summary>
    public sealed class GameMenus : MonoBehaviour
    {
        const float LeaveSeconds = 1.2f;

        static readonly Color Idle = new Color(0.78f, 0.74f, 0.66f, 0.55f);
        static readonly Color Lit = new Color(1f, 0.86f, 0.58f, 1f);

        enum Mode
        {
            Playing,
            Title,
            Leaving,
            Paused
        }

        IPlayerInput _input;
        CombatActor _player;
        CanvasGroup _group;
        Image _veil;
        Text _heading;
        Text _subtitle;
        Text[] _items;
        Text _hint;
        Mode _mode;
        int _selected;
        int _lastStep;
        float _leaveAt;

        public bool IsPaused
        {
            get { return _mode == Mode.Paused; }
        }

        public bool IsTitleUp
        {
            get { return _mode == Mode.Title || _mode == Mode.Leaving; }
        }

        public static GameMenus Create(Transform parent, IPlayerInput input, CombatActor player, bool showTitle)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var canvasObject = new GameObject("GameMenus");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 130;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            var group = canvasObject.AddComponent<CanvasGroup>();
            group.interactable = false;
            group.blocksRaycasts = false;

            Font font = Resources.Load<Font>("Fonts/Cinzel-Regular");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            var menus = canvasObject.AddComponent<GameMenus>();
            menus._input = input ?? throw new ArgumentNullException(nameof(input));
            menus._player = player ?? throw new ArgumentNullException(nameof(player));
            menus._group = group;
            menus._veil = Veil(canvasObject.transform);
            menus._heading = Label(canvasObject.transform, font, 128, 0.6f, 0.74f);
            menus._subtitle = Label(canvasObject.transform, font, 34, 0.53f, 0.6f);
            menus._items = new[]
            {
                Label(canvasObject.transform, font, 40, 0.33f, 0.39f),
                Label(canvasObject.transform, font, 40, 0.26f, 0.32f)
            };
            menus._hint = Label(canvasObject.transform, font, 22, 0.04f, 0.09f);
            menus._hint.text = "W / S  choose        Enter  confirm";
            menus._hint.color = new Color(0.7f, 0.66f, 0.6f, 0.6f);
            if (showTitle)
            {
                menus.ShowTitle();
            }
            else
            {
                menus.Hide();
            }

            return menus;
        }

        void Update()
        {
            switch (_mode)
            {
                case Mode.Title:
                    Navigate();
                    if (_input.ConfirmPressed)
                    {
                        if (_selected == 0)
                        {
                            _mode = Mode.Leaving;
                            _leaveAt = Time.unscaledTime;
                        }
                        else
                        {
                            Quit();
                        }
                    }

                    break;
                case Mode.Leaving:
                    float t = (Time.unscaledTime - _leaveAt) / LeaveSeconds;
                    _group.alpha = 1f - Mathf.SmoothStep(0f, 1f, t);
                    if (t >= 1f)
                    {
                        Hide();
                    }

                    break;
                case Mode.Paused:
                    Navigate();
                    if (_input.PausePressed || (_input.ConfirmPressed && _selected == 0))
                    {
                        Resume();
                    }
                    else if (_input.ConfirmPressed)
                    {
                        Quit();
                    }

                    break;
                default:
                    if (_input.PausePressed && !_player.IsDead)
                    {
                        Pause();
                    }

                    break;
            }
        }

        void OnDestroy()
        {
            if (_mode == Mode.Paused)
            {
                Time.timeScale = 1f;
                AudioListener.pause = false;
            }
        }

        void ShowTitle()
        {
            _mode = Mode.Title;
            _input.Suspended = true;
            _selected = 0;
            _veil.color = new Color(0f, 0f, 0f, 0.5f);
            _heading.text = "THE LAST BEACON";
            _heading.color = new Color(0.94f, 0.89f, 0.8f, 1f);
            _subtitle.text = "The Forgotten Shore";
            _subtitle.color = new Color(0.8f, 0.72f, 0.6f, 0.75f);
            SetItems("Begin", "Quit");
            _group.alpha = 1f;
            _group.gameObject.SetActive(true);
        }

        void Pause()
        {
            _mode = Mode.Paused;
            _input.Suspended = true;
            _selected = 0;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            _veil.color = new Color(0f, 0f, 0f, 0.62f);
            _heading.text = "Paused";
            _heading.color = new Color(0.9f, 0.85f, 0.76f, 1f);
            _subtitle.text = string.Empty;
            SetItems("Resume", "Quit");
            _group.alpha = 1f;
            Show(true);
        }

        void Resume()
        {
            Time.timeScale = 1f;
            AudioListener.pause = false;
            Hide();
        }

        void Hide()
        {
            _mode = Mode.Playing;
            _input.Suspended = false;
            Show(false);
        }

        void Show(bool visible)
        {
            _veil.enabled = visible;
            _heading.enabled = visible;
            _subtitle.enabled = visible;
            _hint.enabled = visible;
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i].enabled = visible;
            }
        }

        void SetItems(string first, string second)
        {
            _items[0].text = first;
            _items[1].text = second;
            Show(true);
            Highlight();
        }

        void Navigate()
        {
            float y = _input.Navigate.Y;
            int step = y > 0.5f ? -1 : (y < -0.5f ? 1 : 0);
            if (step != 0 && step != _lastStep)
            {
                _selected = Mathf.Clamp(_selected + step, 0, _items.Length - 1);
                Highlight();
            }

            _lastStep = step;
        }

        void Highlight()
        {
            for (int i = 0; i < _items.Length; i++)
            {
                bool lit = i == _selected;
                _items[i].color = lit ? Lit : Idle;
                _items[i].rectTransform.localScale = Vector3.one * (lit ? 1.06f : 1f);
            }
        }

        static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            UnityEngine.Application.Quit();
#endif
        }

        static Image Veil(Transform parent)
        {
            var item = new GameObject("Veil");
            item.transform.SetParent(parent, false);
            var image = item.AddComponent<Image>();
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            image.sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        static Text Label(Transform parent, Font font, int size, float bottom, float top)
        {
            var item = new GameObject("Label");
            item.transform.SetParent(parent, false);
            var text = item.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, bottom);
            rect.anchorMax = new Vector2(1f, top);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var shadow = item.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.75f);
            shadow.effectDistance = new Vector2(3f, -3f);
            return text;
        }
    }
}
