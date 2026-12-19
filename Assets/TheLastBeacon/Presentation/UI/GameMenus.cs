using System;
using System.Collections.Generic;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.Audio;
using TheLastBeacon.Presentation.Player;
using TheLastBeacon.Presentation.World;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// The title over the live scene at start and the pause menu on Escape. While either
    /// is up, gameplay input reads as released. Pausing stops time and audio; it is not
    /// offered while the player is dead. Menus run on unscaled time, and their own sounds
    /// ignore the listener pause. Under the title the other overlay canvases are hidden,
    /// except those that fade themselves through their own CanvasGroup. The pause menu
    /// holds the saved volume and mouse sensitivity; both are applied when the menus are created.
    /// </summary>
    public sealed class GameMenus : MonoBehaviour
    {
        const float LeaveSeconds = 1.2f;
        const float DawnSeconds = 1.6f;
        const float QuitSeconds = 0.9f;
        const float RepeatDelay = 0.35f;
        const float RepeatGap = 0.07f;
        const string ChooseHint = "W / S  choose        Enter  confirm";
        const string BackHint = "W / S  choose        Enter  confirm        Esc  back";
        const string AdjustHint = "W / S  choose        A / D  adjust        Esc  back";
        const int SettingsItems = 9;
        const int BackItem = 8;
        const int HintsItem = 7;
        const int FlashesItem = 6;
        const int ShakeItem = 5;
        const int InvertItem = 4;

        static readonly Color Idle = new Color(0.78f, 0.74f, 0.66f, 0.55f);
        static readonly Color Lit = new Color(1f, 0.86f, 0.58f, 1f);

        enum Mode
        {
            Playing,
            Title,
            ConfirmNew,
            Leaving,
            Paused,
            Settings,
            Quitting
        }

        readonly List<CanvasGroup> _hud = new List<CanvasGroup>();
        IPlayerInput _input;
        CombatActor _player;
        ThirdPersonCameraRig _rig;
        ControlHints _hints;
        BonfireMenu _bonfire;
        ProgressKeeper _keeper;
        bool _mixRefreshed;
        CanvasGroup _group;
        Image _veil;
        Image _fader;
        Text _heading;
        Text _subtitle;
        Text[] _items;
        Text _hint;
        AudioSource _audio;
        AudioClip _moveClip;
        AudioClip _confirmClip;
        Mode _mode;
        int _selected;
        int _count;
        int _lastStep;
        int _lastSide;
        float _repeatAt;
        float _leaveAt;
        float _dawnAt = -DawnSeconds;
        float _quitAt;
        float _quitFrom;
        bool _hudHidden;

        public bool IsPaused
        {
            get { return _mode == Mode.Paused || _mode == Mode.Settings; }
        }

        public bool IsTitleUp
        {
            get { return _mode == Mode.Title || _mode == Mode.ConfirmNew || _mode == Mode.Leaving; }
        }

        public static GameMenus Create(
            Transform parent,
            IPlayerInput input,
            CombatActor player,
            ThirdPersonCameraRig rig,
            bool showTitle)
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
            menus._rig = rig;
            menus._group = group;
            menus._veil = Fill(canvasObject.transform, "Veil");
            menus._heading = Label(canvasObject.transform, font, 128, 0.6f, 0.74f);
            menus._subtitle = Label(canvasObject.transform, font, 34, 0.53f, 0.6f);
            menus._items = new Text[SettingsItems];
            for (int i = 0; i < SettingsItems; i++)
            {
                menus._items[i] = Label(canvasObject.transform, font, 40, 0f, 0f);
            }
            menus._hint = Label(canvasObject.transform, font, 22, 0.04f, 0.09f);
            menus._hint.color = new Color(0.7f, 0.66f, 0.6f, 0.6f);
            menus._fader = Fill(canvasObject.transform, "Fader");
            menus._fader.color = Color.clear;
            menus._audio = canvasObject.AddComponent<AudioSource>();
            menus._audio.playOnAwake = false;
            menus._audio.spatialBlend = 0f;
            menus._audio.ignoreListenerPause = true;
            menus._moveClip = Resources.Load<AudioClip>("UIAudio/MenuMove");
            menus._confirmClip = Resources.Load<AudioClip>("UIAudio/MenuConfirm");
            menus.ApplySettings();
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

        /// <summary>
        /// Lets the settings page replay the first-run hints.
        /// </summary>
        public void BindHints(ControlHints hints)
        {
            _hints = hints;
        }

        /// <summary>
        /// While the bonfire page is open, Escape belongs to it.
        /// </summary>
        public void BindBonfire(BonfireMenu bonfire)
        {
            _bonfire = bonfire;
        }

        /// <summary>
        /// With a keeper the title offers Continue and New game when a save exists, and the
        /// keeper starts writing once the player chooses.
        /// </summary>
        public void BindSave(ProgressKeeper keeper)
        {
            _keeper = keeper;
            if (_mode == Mode.Title)
            {
                ShowTitleItems(0);
            }
        }

        void Update()
        {
            if (!_mixRefreshed)
            {
                _mixRefreshed = true;
                SoundMix.Refresh();
            }

            if (_hudHidden && _hud.Count == 0)
            {
                CollectHud();
            }

            float dawn = Mathf.Clamp01((Time.unscaledTime - _dawnAt) / DawnSeconds);
            if (_mode != Mode.Quitting && dawn < 1f)
            {
                _fader.color = new Color(0f, 0f, 0f, 1f - Mathf.SmoothStep(0f, 1f, dawn));
            }
            else if (_mode != Mode.Quitting && _fader.color.a > 0f)
            {
                _fader.color = Color.clear;
            }

            switch (_mode)
            {
                case Mode.Title:
                    Navigate();
                    if (_input.ConfirmPressed)
                    {
                        bool saved = OffersContinue();
                        if (_selected == 0)
                        {
                            Play(_confirmClip, 0.7f);
                            if (saved)
                            {
                                _keeper.Continue();
                            }
                            else if (_keeper != null)
                            {
                                _keeper.StartNew();
                            }

                            Leave();
                        }
                        else if (saved && _selected == 1)
                        {
                            Play(_moveClip, 0.6f);
                            ShowConfirmNew();
                        }
                        else
                        {
                            Play(_confirmClip, 0.7f);
                            BeginQuit();
                        }
                    }

                    break;
                case Mode.ConfirmNew:
                    Navigate();
                    if (_input.ConfirmPressed && _selected == 0)
                    {
                        Play(_confirmClip, 0.7f);
                        _keeper.StartNew();
                        Leave();
                    }
                    else if (_input.PausePressed || _input.ConfirmPressed)
                    {
                        Play(_moveClip, 0.6f);
                        _mode = Mode.Title;
                        _subtitle.text = "The Forgotten Shore";
                        _hint.text = ChooseHint;
                        ShowTitleItems(1);
                    }

                    break;
                case Mode.Leaving:
                    float t = Mathf.SmoothStep(0f, 1f, (Time.unscaledTime - _leaveAt) / LeaveSeconds);
                    _group.alpha = 1f - t;
                    SetHudAlpha(t);
                    if (t >= 1f)
                    {
                        _group.alpha = 1f;
                        Hide();
                    }

                    break;
                case Mode.Paused:
                    Navigate();
                    if (_input.PausePressed || (_input.ConfirmPressed && _selected == 0))
                    {
                        Play(_moveClip, 0.6f);
                        Resume();
                    }
                    else if (_input.ConfirmPressed && _selected == 1)
                    {
                        Play(_moveClip, 0.6f);
                        ShowSettings();
                    }
                    else if (_input.ConfirmPressed)
                    {
                        Play(_confirmClip, 0.7f);
                        BeginQuit();
                    }

                    break;
                case Mode.Settings:
                    Navigate();
                    int side = Side();
                    if (side != 0 && _selected <= FlashesItem)
                    {
                        Adjust(side);
                    }
                    else if (_input.ConfirmPressed && _selected >= InvertItem && _selected <= FlashesItem)
                    {
                        Adjust(1);
                    }
                    else if (_input.ConfirmPressed && _selected == HintsItem)
                    {
                        ReplayHints();
                    }

                    if (_input.PausePressed || (_input.ConfirmPressed && _selected == BackItem))
                    {
                        Play(_moveClip, 0.6f);
                        PlayerSettings.Save();
                        ShowPausePage(1);
                    }

                    break;
                case Mode.Quitting:
                    float q = Mathf.Clamp01((Time.unscaledTime - _quitAt) / QuitSeconds);
                    _fader.color = new Color(0f, 0f, 0f, Mathf.Lerp(_quitFrom, 1f, Mathf.SmoothStep(0f, 1f, q)));
                    if (q >= 1f)
                    {
                        Quit();
                    }

                    break;
                default:
                    if (_input.PausePressed && !_player.IsDead && (_bonfire == null || !_bonfire.OwnsEscape))
                    {
                        Play(_moveClip, 0.6f);
                        Pause();
                    }

                    break;
            }
        }

        void OnDestroy()
        {
            if (_mode == Mode.Paused || _mode == Mode.Settings || _mode == Mode.Quitting)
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
            _dawnAt = Time.unscaledTime;
            _hudHidden = true;
            _fader.color = Color.black;
            _veil.color = new Color(0f, 0f, 0f, 0.5f);
            _heading.text = "THE LAST BEACON";
            _heading.color = new Color(0.94f, 0.89f, 0.8f, 1f);
            _subtitle.text = "The Forgotten Shore";
            _subtitle.color = new Color(0.8f, 0.72f, 0.6f, 0.75f);
            _hint.text = ChooseHint;
            ShowTitleItems(0);
            _group.alpha = 1f;
        }

        bool OffersContinue()
        {
            return _keeper != null && ProgressKeeper.HasSave;
        }

        void ShowTitleItems(int selected)
        {
            _selected = selected;
            if (OffersContinue())
            {
                SetItems("Continue", "New game", "Quit");
            }
            else
            {
                SetItems("Begin", "Quit");
            }
        }

        void ShowConfirmNew()
        {
            _mode = Mode.ConfirmNew;
            _selected = 1;
            _subtitle.text = "Your progress will be lost";
            _hint.text = BackHint;
            SetItems("Start anew", "Back");
        }

        void Leave()
        {
            _mode = Mode.Leaving;
            _leaveAt = Time.unscaledTime;
        }

        void Pause()
        {
            _input.Suspended = true;
            Time.timeScale = 0f;
            AudioListener.pause = true;
            _veil.color = new Color(0f, 0f, 0f, 0.62f);
            _heading.color = new Color(0.9f, 0.85f, 0.76f, 1f);
            _subtitle.text = string.Empty;
            _group.alpha = 1f;
            ShowPausePage(0);
        }

        void ShowPausePage(int selected)
        {
            _mode = Mode.Paused;
            _selected = selected;
            _heading.text = "Paused";
            _hint.text = ChooseHint;
            SetItems("Resume", "Settings", "Quit");
        }

        void ShowSettings()
        {
            _mode = Mode.Settings;
            _selected = 0;
            _lastSide = 0;
            _heading.text = "Settings";
            _hint.text = AdjustHint;
            SetItems(SettingLabels());
        }

        void Adjust(int side)
        {
            switch (_selected)
            {
                case 0:
                    PlayerSettings.Volume = Step(PlayerSettings.Volume, side, 0.05f);
                    break;
                case 1:
                    PlayerSettings.MusicVolume = Step(PlayerSettings.MusicVolume, side, 0.05f);
                    break;
                case 2:
                    PlayerSettings.EffectsVolume = Step(PlayerSettings.EffectsVolume, side, 0.05f);
                    break;
                case 3:
                    PlayerSettings.LookScale = Step(PlayerSettings.LookScale, side, 0.1f);
                    break;
                case InvertItem:
                    PlayerSettings.InvertY = !PlayerSettings.InvertY;
                    break;
                case ShakeItem:
                    PlayerSettings.CameraShake = !PlayerSettings.CameraShake;
                    break;
                case FlashesItem:
                    PlayerSettings.ScreenFlashes = !PlayerSettings.ScreenFlashes;
                    break;
            }

            _items[_selected].text = SettingLabels()[_selected];
            ApplySettings();
            Play(_moveClip, 0.45f);
        }

        void ReplayHints()
        {
            if (_hints != null)
            {
                _hints.Replay();
            }

            _items[HintsItem].text = "Hints will replay";
            Play(_moveClip, 0.6f);
        }

        void ApplySettings()
        {
            AudioListener.volume = PlayerSettings.Volume;
            SoundMix.Set(PlayerSettings.MusicVolume, PlayerSettings.EffectsVolume);
            if (_rig != null)
            {
                _rig.LookScale = PlayerSettings.LookScale;
                _rig.InvertY = PlayerSettings.InvertY;
            }
        }

        static float Step(float value, int side, float step)
        {
            return Mathf.Round((value + (side * step)) / step) * step;
        }

        static string[] SettingLabels()
        {
            return new[]
            {
                Slider("Volume", Percent(PlayerSettings.Volume)),
                Slider("Music", Percent(PlayerSettings.MusicVolume)),
                Slider("Effects", Percent(PlayerSettings.EffectsVolume)),
                Slider("Mouse", PlayerSettings.LookScale.ToString("0.0", System.Globalization.CultureInfo.InvariantCulture)),
                Slider("Invert Y", OnOff(PlayerSettings.InvertY)),
                Slider("Camera shake", OnOff(PlayerSettings.CameraShake)),
                Slider("Screen flashes", OnOff(PlayerSettings.ScreenFlashes)),
                "Replay hints",
                "Back"
            };
        }

        static string Slider(string name, string value)
        {
            return name + "   <  " + value + "  >";
        }

        static string OnOff(bool value)
        {
            return value ? "On" : "Off";
        }

        static string Percent(float value)
        {
            return Mathf.RoundToInt(value * 100f) + "%";
        }

        int Side()
        {
            float x = _input.Navigate.X;
            int side = x > 0.5f ? 1 : (x < -0.5f ? -1 : 0);
            int fire = 0;
            if (side != 0 && side != _lastSide)
            {
                fire = side;
                _repeatAt = Time.unscaledTime + RepeatDelay;
            }
            else if (side != 0 && Time.unscaledTime >= _repeatAt)
            {
                fire = side;
                _repeatAt = Time.unscaledTime + RepeatGap;
            }

            _lastSide = side;
            return fire;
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
            if (_hudHidden)
            {
                SetHudAlpha(1f);
                _hudHidden = false;
            }

            Show(false);
        }

        void BeginQuit()
        {
            _mode = Mode.Quitting;
            _quitAt = Time.unscaledTime;
            _quitFrom = _fader.color.a;
        }

        void Show(bool visible)
        {
            _veil.enabled = visible;
            _heading.enabled = visible;
            _subtitle.enabled = visible;
            _hint.enabled = visible;
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i].enabled = visible && i < _count;
            }
        }

        void SetItems(params string[] labels)
        {
            _count = Mathf.Min(labels.Length, _items.Length);
            bool tall = _count > 3;
            bool crowded = _count > 7;
            float top = crowded ? 0.56f : (tall ? 0.5f : 0.39f);
            float step = crowded ? 0.05f : (tall ? 0.056f : 0.07f);
            int size = crowded ? 32 : (tall ? 34 : 40);
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i].text = i < _count ? labels[i] : string.Empty;
                _items[i].fontSize = size;
                RectTransform rect = _items[i].rectTransform;
                rect.anchorMin = new Vector2(0f, top - ((i + 1) * step) + 0.005f);
                rect.anchorMax = new Vector2(1f, top - (i * step));
            }

            Show(true);
            Highlight();
        }

        void Navigate()
        {
            float y = _input.Navigate.Y;
            int step = y > 0.5f ? -1 : (y < -0.5f ? 1 : 0);
            if (step != 0 && step != _lastStep)
            {
                int next = Mathf.Clamp(_selected + step, 0, _count - 1);
                if (next != _selected)
                {
                    _selected = next;
                    Highlight();
                    Play(_moveClip, 0.45f);
                }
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

        void Play(AudioClip clip, float volume)
        {
            if (clip != null)
            {
                _audio.PlayOneShot(clip, volume);
            }
        }

        void CollectHud()
        {
            Canvas own = GetComponent<Canvas>();
            foreach (Canvas canvas in transform.parent.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas == own || !canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                {
                    continue;
                }

                if (canvas.GetComponent<CanvasGroup>() != null)
                {
                    continue;
                }

                var group = canvas.gameObject.AddComponent<CanvasGroup>();
                group.interactable = false;
                group.blocksRaycasts = false;
                group.alpha = 0f;
                _hud.Add(group);
            }
        }

        void SetHudAlpha(float alpha)
        {
            for (int i = 0; i < _hud.Count; i++)
            {
                if (_hud[i] != null)
                {
                    _hud[i].alpha = alpha;
                }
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

        static Image Fill(Transform parent, string name)
        {
            var item = new GameObject(name);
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
