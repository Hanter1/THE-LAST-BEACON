using System;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Domain.World;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// The page that opens after a rest: spend souls to strengthen the flask, level up vigor or
    /// endurance, or leave.
    /// Time keeps running; gameplay input reads as released while it is open. Escape
    /// leaves it, and the pause menu ignores that same press.
    /// </summary>
    public sealed class BonfireMenu : MonoBehaviour
    {
        const string Hint = "W / S  choose        Enter  confirm        Esc  leave";
        const float RefuseSeconds = 0.6f;
        const int FlaskItem = 0;
        const int VigorItem = 1;
        const int EnduranceItem = 2;
        const int LeaveItem = 3;

        static readonly Color Idle = new Color(0.78f, 0.74f, 0.66f, 0.55f);
        static readonly Color Lit = new Color(1f, 0.86f, 0.58f, 1f);
        static readonly Color Refused = new Color(0.9f, 0.35f, 0.28f, 1f);

        IPlayerInput _input;
        SoulPurse _purse;
        HealingFlask _flask;
        FlaskStrengthening _shop;
        SoulLevel _level;
        CombatActor _actor;
        Image _veil;
        Text _heading;
        Text _souls;
        Text[] _items;
        Text _hint;
        AudioSource _audio;
        AudioClip _moveClip;
        AudioClip _confirmClip;
        int _selected;
        int _lastStep;
        int _closedFrame = -1;
        int _refusedItem = -1;
        float _refusedAt = -1f;

        public bool IsOpen { get; private set; }

        /// <summary>True while open and on the frame it closed, so Escape is not read twice.</summary>
        public bool OwnsEscape
        {
            get { return IsOpen || Time.frameCount == _closedFrame; }
        }

        public string FlaskLine
        {
            get { return _items[FlaskItem].text; }
        }

        public string VigorLine
        {
            get { return _items[VigorItem].text; }
        }

        public string EnduranceLine
        {
            get { return _items[EnduranceItem].text; }
        }

        public static BonfireMenu Create(
            Transform parent,
            IPlayerInput input,
            SoulPurse purse,
            HealingFlask flask,
            FlaskStrengthening shop,
            SoulLevel level,
            CombatActor actor)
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

            var canvasObject = new GameObject("BonfireMenu");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 125;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var menu = canvasObject.AddComponent<BonfireMenu>();
            menu._input = input ?? throw new ArgumentNullException(nameof(input));
            menu._purse = purse ?? throw new ArgumentNullException(nameof(purse));
            menu._flask = flask ?? throw new ArgumentNullException(nameof(flask));
            menu._shop = shop ?? throw new ArgumentNullException(nameof(shop));
            menu._level = level ?? throw new ArgumentNullException(nameof(level));
            menu._actor = actor ?? throw new ArgumentNullException(nameof(actor));
            menu._veil = Veil(canvasObject.transform);
            menu._heading = Label(canvasObject.transform, font, 84, 0.62f, 0.74f);
            menu._heading.text = "Bonfire";
            menu._heading.color = new Color(1f, 0.82f, 0.55f, 1f);
            menu._souls = Label(canvasObject.transform, font, 30, 0.55f, 0.61f);
            menu._souls.color = new Color(0.8f, 0.95f, 0.9f, 0.85f);
            menu._items = new[]
            {
                Label(canvasObject.transform, font, 38, 0.43f, 0.50f),
                Label(canvasObject.transform, font, 38, 0.36f, 0.43f),
                Label(canvasObject.transform, font, 38, 0.29f, 0.36f),
                Label(canvasObject.transform, font, 38, 0.22f, 0.29f)
            };
            menu._hint = Label(canvasObject.transform, font, 22, 0.04f, 0.09f);
            menu._hint.color = new Color(0.7f, 0.66f, 0.6f, 0.6f);
            menu._hint.text = Hint;
            menu._audio = canvasObject.AddComponent<AudioSource>();
            menu._audio.playOnAwake = false;
            menu._audio.spatialBlend = 0f;
            menu._moveClip = Resources.Load<AudioClip>("UIAudio/MenuMove");
            menu._confirmClip = Resources.Load<AudioClip>("UIAudio/MenuConfirm");
            menu.Show(false);
            return menu;
        }

        public void Open()
        {
            if (IsOpen)
            {
                return;
            }

            IsOpen = true;
            _input.Suspended = true;
            _selected = 0;
            _lastStep = 0;
            _refusedAt = -1f;
            _refusedItem = -1;
            Refresh();
            Show(true);
        }

        public void Close()
        {
            if (!IsOpen)
            {
                return;
            }

            IsOpen = false;
            _closedFrame = Time.frameCount;
            _input.Suspended = false;
            Show(false);
        }

        /// <summary>The same as confirming the flask line.</summary>
        public bool Buy()
        {
            return Settle(_shop.TryBuy(_purse, _flask), FlaskItem);
        }

        /// <summary>The same as confirming the vigor line.</summary>
        public bool LevelVigor()
        {
            return Settle(_level.TryBuyVigor(_purse, _actor), VigorItem);
        }

        /// <summary>The same as confirming the endurance line.</summary>
        public bool LevelEndurance()
        {
            return Settle(_level.TryBuyEndurance(_purse, _actor), EnduranceItem);
        }

        bool Settle(bool bought, int item)
        {
            if (bought)
            {
                Play(_confirmClip, 0.7f);
            }
            else
            {
                _refusedAt = Time.unscaledTime;
                _refusedItem = item;
                Play(_moveClip, 0.3f);
            }

            Refresh();
            return bought;
        }

        void Update()
        {
            if (!IsOpen)
            {
                return;
            }

            Navigate();
            if (_input.PausePressed || (_input.ConfirmPressed && _selected == LeaveItem))
            {
                Play(_moveClip, 0.6f);
                Close();
                return;
            }

            if (_input.ConfirmPressed && _selected == FlaskItem)
            {
                Buy();
            }
            else if (_input.ConfirmPressed && _selected == VigorItem)
            {
                LevelVigor();
            }
            else if (_input.ConfirmPressed && _selected == EnduranceItem)
            {
                LevelEndurance();
            }

            Refresh();
        }

        void Refresh()
        {
            _souls.text = "Souls   " + _purse.Carried + "        Level   " + _level.Level;
            _items[FlaskItem].text = _shop.IsMaxed(_flask)
                ? "Flask at full strength   (" + _flask.MaxCharges + " sips)"
                : "Strengthen flask   " + _flask.MaxCharges + " > " + (_flask.MaxCharges + 1) + " sips   -   " + _shop.Price(_flask) + " souls";
            int health = Mathf.RoundToInt(_actor.Health.Maximum);
            _items[VigorItem].text = _level.IsMaxed
                ? "Vigor at its peak   (" + health + " health)"
                : "Level up vigor   " + health + " > " + (health + Mathf.RoundToInt(SoulLevel.HealthPerVigor)) + " health   -   " + _level.Price + " souls";
            int stamina = Mathf.RoundToInt(_actor.Stamina.Maximum);
            _items[EnduranceItem].text = _level.IsMaxed
                ? "Endurance at its peak   (" + stamina + " stamina)"
                : "Level up endurance   " + stamina + " > " + (stamina + Mathf.RoundToInt(SoulLevel.StaminaPerEndurance)) + " stamina   -   " + _level.Price + " souls";
            _items[LeaveItem].text = "Leave";
            bool refusing = _refusedAt >= 0f && Time.unscaledTime - _refusedAt < RefuseSeconds;
            for (int i = 0; i < _items.Length; i++)
            {
                bool lit = i == _selected;
                _items[i].color = lit ? (refusing && i == _refusedItem ? Refused : Lit) : Idle;
                _items[i].rectTransform.localScale = Vector3.one * (lit ? 1.06f : 1f);
            }
        }

        void Navigate()
        {
            float y = _input.Navigate.Y;
            int step = y > 0.5f ? -1 : (y < -0.5f ? 1 : 0);
            if (step != 0 && step != _lastStep)
            {
                int next = Mathf.Clamp(_selected + step, 0, _items.Length - 1);
                if (next != _selected)
                {
                    _selected = next;
                    Play(_moveClip, 0.45f);
                }
            }

            _lastStep = step;
        }

        void Show(bool visible)
        {
            _veil.enabled = visible;
            _heading.enabled = visible;
            _souls.enabled = visible;
            _hint.enabled = visible;
            for (int i = 0; i < _items.Length; i++)
            {
                _items[i].enabled = visible;
            }
        }

        void Play(AudioClip clip, float volume)
        {
            if (clip != null)
            {
                _audio.PlayOneShot(clip, volume);
            }
        }

        static Image Veil(Transform parent)
        {
            var item = new GameObject("Veil");
            item.transform.SetParent(parent, false);
            var image = item.AddComponent<Image>();
            image.color = new Color(0.03f, 0.015f, 0f, 0.5f);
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
