using System;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.World;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// The death and victory titles. On a player death the screen dims and the title
    /// rises out of a dark band, then the screen goes black just before the respawn and
    /// comes up again once the body is back on its feet, which hides the jump to the checkpoint. When the enemy falls a pale
    /// title holds for a few seconds. It only reads both actors.
    /// </summary>
    public sealed class EncounterScreens : MonoBehaviour
    {
        const float DeathDelay = 0.6f;
        const float VictoryDelay = 1.2f;
        const float VictoryHold = 3f;

        static readonly Color DeathColor = new Color(0.6f, 0.07f, 0.05f, 1f);
        static readonly Color VictoryColor = new Color(1f, 0.9f, 0.64f, 1f);

        CombatActor _player;
        CombatActor _enemy;
        Image _veil;
        Image _band;
        Text _title;
        bool _playerDead;
        bool _enemyDead;
        float _deathAt = -1f;
        float _victoryAt = -1f;
        float _riseAt = -1f;

        public string Title
        {
            get { return _title != null && _title.color.a > 0.01f ? _title.text : string.Empty; }
        }

        public static EncounterScreens Create(Transform parent, CombatActor player, CombatActor enemy)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            var canvasObject = new GameObject("EncounterScreens");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 120;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            var screens = canvasObject.AddComponent<EncounterScreens>();
            screens._player = player ?? throw new ArgumentNullException(nameof(player));
            screens._enemy = enemy;
            screens._veil = Stretch(canvasObject.transform, "Veil", Solid(), 0f, 1f);
            screens._band = Stretch(canvasObject.transform, "Band", Band(), 0.4f, 0.6f);
            screens._title = CreateTitle(canvasObject.transform);
            screens._playerDead = player.IsDead;
            screens._enemyDead = enemy != null && enemy.IsDead;
            screens.SetAlpha(0f, 0f, 0f);
            return screens;
        }

        void Update()
        {
            bool playerDead = _player.IsDead;
            if (playerDead && !_playerDead)
            {
                _deathAt = Time.time + DeathDelay;
                _victoryAt = -1f;
            }
            else if (!playerDead && _playerDead)
            {
                _deathAt = -1f;
                _riseAt = Time.time;
            }

            _playerDead = playerDead;

            bool enemyDead = _enemy != null && _enemy.IsDead;
            if (enemyDead && !_enemyDead && !playerDead)
            {
                _victoryAt = Time.time + VictoryDelay;
            }

            _enemyDead = enemyDead;

            if (_deathAt > 0f)
            {
                ShowDeath(Time.time - _deathAt);
            }
            else if (_riseAt > 0f)
            {
                ShowRise(Time.time - _riseAt);
            }
            else if (_victoryAt > 0f)
            {
                ShowVictory(Time.time - _victoryAt);
            }
            else
            {
                SetAlpha(0f, 0f, 0f);
            }
        }

        void ShowDeath(float t)
        {
            if (t < 0f)
            {
                SetAlpha(0f, 0f, 0f);
                return;
            }

            _title.text = "YOU DIED";
            _title.color = DeathColor;
            float fade = Smooth(t);
            float sinceDeath = t + DeathDelay;
            float dark = Smooth((sinceDeath - (PlayerDeathReturn.RespawnDelay - 1f)) / 0.9f);
            _title.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.97f, 1.06f, Mathf.Clamp01(t / 6f));
            SetAlpha(Mathf.Lerp(0.45f * fade, 1f, dark), 0.85f * fade, fade);
        }

        void ShowRise(float t)
        {
            const float seconds = 1.4f;
            if (t >= seconds)
            {
                _riseAt = -1f;
                SetAlpha(0f, 0f, 0f);
                return;
            }

            float veil = 1f - Smooth(t / seconds);
            float title = 1f - Smooth(t / 0.5f);
            SetAlpha(veil, 0.85f * title, title);
        }

        void ShowVictory(float t)
        {
            if (t < 0f)
            {
                SetAlpha(0f, 0f, 0f);
                return;
            }

            float total = 1f + VictoryHold + 1.5f;
            if (t >= total)
            {
                _victoryAt = -1f;
                SetAlpha(0f, 0f, 0f);
                return;
            }

            _title.text = "GUARD FELLED";
            _title.color = VictoryColor;
            float fade = t < 1f ? Smooth(t) : 1f - Smooth((t - 1f - VictoryHold) / 1.5f);
            _title.rectTransform.localScale = Vector3.one * Mathf.Lerp(0.98f, 1.03f, Mathf.Clamp01(t / total));
            SetAlpha(0f, 0.7f * fade, fade);
        }

        void SetAlpha(float veil, float band, float title)
        {
            _veil.color = new Color(0f, 0f, 0f, veil);
            _band.color = new Color(0f, 0f, 0f, band);
            Color color = _title.color;
            color.a = title;
            _title.color = color;
            _veil.enabled = veil > 0.001f;
            _band.enabled = band > 0.001f;
            _title.enabled = title > 0.001f;
        }

        static float Smooth(float x)
        {
            x = Mathf.Clamp01(x);
            return x * x * (3f - (2f * x));
        }

        static Image Stretch(Transform parent, string name, Sprite sprite, float bottom, float top)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            var image = item.AddComponent<Image>();
            image.sprite = sprite;
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = new Vector2(0f, bottom);
            rect.anchorMax = new Vector2(1f, top);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        static Text CreateTitle(Transform parent)
        {
            Font font = Resources.Load<Font>("Fonts/Cinzel-Regular");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            var item = new GameObject("Title");
            item.transform.SetParent(parent, false);
            var text = item.AddComponent<Text>();
            text.font = font;
            text.fontSize = 112;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.supportRichText = false;
            text.raycastTarget = false;
            RectTransform rect = text.rectTransform;
            rect.anchorMin = new Vector2(0f, 0.4f);
            rect.anchorMax = new Vector2(1f, 0.6f);
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            var shadow = item.AddComponent<Shadow>();
            shadow.effectColor = new Color(0f, 0f, 0f, 0.7f);
            shadow.effectDistance = new Vector2(3f, -3f);
            return text;
        }

        static Sprite Solid()
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
        }

        static Sprite Band()
        {
            const int height = 64;
            var texture = new Texture2D(1, height, TextureFormat.RGBA32, false);
            texture.wrapMode = TextureWrapMode.Clamp;
            for (int y = 0; y < height; y++)
            {
                float v = Mathf.Abs(((y + 0.5f) / height * 2f) - 1f);
                float a = 1f - Smooth(Mathf.InverseLerp(0.35f, 1f, v));
                texture.SetPixel(0, y, new Color(1f, 1f, 1f, a));
            }

            texture.Apply();
            return Sprite.Create(texture, new Rect(0f, 0f, 1f, height), new Vector2(0.5f, 0.5f), 1f);
        }
    }
}
