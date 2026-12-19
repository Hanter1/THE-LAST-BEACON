using System;
using System.Collections.Generic;
using TheLastBeacon.Application.Input;
using TheLastBeacon.Domain.Combat;
using TheLastBeacon.Presentation.World;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// The close of the level once the beacon is kindled: the player's input is held, the
    /// camera drifts back and up toward the lantern, the HUD fades, the screen goes black
    /// under the closing titles, and the scene loads again onto the title. A player who dies
    /// before the screen goes black cancels it and gets the camera and input back.
    /// </summary>
    public sealed class ShoreEnding : MonoBehaviour
    {
        public const float CameraAt = 2.5f;
        public const float HudFadeAt = 7f;
        public const float BlackAt = 11f;
        public const float TitlesAt = 13f;
        public const float ReloadAt = 19.5f;
        const float CameraSeconds = 10f;
        const float BlackSeconds = 2f;

        readonly List<CanvasGroup> _hud = new List<CanvasGroup>();
        IPlayerInput _input;
        CombatActor _player;
        Transform _body;
        CinemachineCamera _camera;
        Transform _lantern;
        Vector3 _from;
        Vector3 _to;
        Image _black;
        Text _heading;
        Text _line;
        Text _end;
        float _startedAt = -1f;
        float _volume;
        bool _reloading;

        public bool IsPlaying
        {
            get { return _startedAt >= 0f; }
        }

        public float Elapsed
        {
            get { return IsPlaying ? Time.time - _startedAt : 0f; }
        }

        public static ShoreEnding Create(
            Transform parent,
            BeaconKindling beacon,
            Transform lighthouse,
            IPlayerInput input,
            CombatActor player,
            Transform body)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (beacon == null)
            {
                throw new ArgumentNullException(nameof(beacon));
            }

            if (lighthouse == null)
            {
                throw new ArgumentNullException(nameof(lighthouse));
            }

            var canvasObject = new GameObject("ShoreEnding");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 135;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Font font = Resources.Load<Font>("Fonts/Cinzel-Regular");
            if (font == null)
            {
                font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            }

            var ending = canvasObject.AddComponent<ShoreEnding>();
            ending._input = input ?? throw new ArgumentNullException(nameof(input));
            ending._player = player ?? throw new ArgumentNullException(nameof(player));
            ending._body = body ?? throw new ArgumentNullException(nameof(body));
            ending._black = Black(canvasObject.transform);
            ending._heading = Label(canvasObject.transform, font, 96, 0.52f, 0.64f, new Color(0.94f, 0.89f, 0.8f, 1f));
            ending._heading.text = "THE FORGOTTEN SHORE";
            ending._line = Label(canvasObject.transform, font, 34, 0.45f, 0.51f, new Color(1f, 0.78f, 0.5f, 1f));
            ending._line.text = "The beacon burns again";
            ending._end = Label(canvasObject.transform, font, 26, 0.36f, 0.41f, new Color(0.8f, 0.72f, 0.6f, 1f));
            ending._end.text = "End";
            Transform lantern = lighthouse.Find("Lantern");
            ending._lantern = lantern != null ? lantern : lighthouse;
            ending._camera = CreateCamera(canvasObject.transform);
            ending.SetTitles(0f);
            ending.SetBlack(0f);
            beacon.Kindled += ending.Begin;
            return ending;
        }

        public void Begin()
        {
            if (IsPlaying || _player.IsDead)
            {
                return;
            }

            _startedAt = Time.time;
            _input.Suspended = true;
            _volume = AudioListener.volume;
            Vector3 lantern = _lantern.position;
            Vector3 away = _body.position - lantern;
            away.y = 0f;
            away = away.sqrMagnitude > 0.01f ? away.normalized : Vector3.back;
            Vector3 ground = new Vector3(lantern.x, _body.position.y, lantern.z);
            _from = ground + (away * 14f) + (Vector3.up * 4f);
            _to = ground + (away * 24f) + (Vector3.up * 16f);
            foreach (CinemachineCamera other in FindObjectsByType<CinemachineCamera>(FindObjectsSortMode.None))
            {
                if (other != _camera)
                {
                    _camera.Lens = other.Lens;
                    break;
                }
            }
        }

        void Update()
        {
            if (!IsPlaying || _reloading)
            {
                return;
            }

            float t = Elapsed;
            if (_player.IsDead && t < BlackAt)
            {
                Cancel();
                return;
            }

            if (t >= CameraAt)
            {
                if (!_camera.gameObject.activeSelf)
                {
                    _camera.gameObject.SetActive(true);
                }

                float k = Mathf.SmoothStep(0f, 1f, (t - CameraAt) / CameraSeconds);
                _camera.transform.position = Vector3.Lerp(_from, _to, k);
                _camera.transform.rotation = Quaternion.LookRotation(_lantern.position + (Vector3.down * 6f * (1f - k)) - _camera.transform.position);
            }

            if (t >= HudFadeAt)
            {
                if (_hud.Count == 0)
                {
                    CollectHud();
                }

                SetHud(1f - Mathf.Clamp01(t - HudFadeAt));
            }

            float black = Mathf.SmoothStep(0f, 1f, (t - BlackAt) / BlackSeconds);
            SetBlack(black);
            AudioListener.volume = _volume * (1f - black);
            SetTitles(Mathf.SmoothStep(0f, 1f, (t - TitlesAt) / 1.5f) * (1f - Mathf.SmoothStep(0f, 1f, (t - (ReloadAt - 1f)) / 0.8f)));
            if (t >= ReloadAt)
            {
                Reload();
            }
        }

        void Cancel()
        {
            _startedAt = -1f;
            _input.Suspended = false;
            _camera.gameObject.SetActive(false);
            SetHud(1f);
            SetBlack(0f);
            SetTitles(0f);
            AudioListener.volume = _volume;
        }

        void Reload()
        {
            _reloading = true;
            AudioListener.volume = _volume;
            Scene scene = SceneManager.GetActiveScene();
            if (scene.buildIndex >= 0)
            {
                SceneManager.LoadScene(scene.buildIndex);
                return;
            }

#if UNITY_EDITOR
            UnityEditor.SceneManagement.EditorSceneManager.LoadSceneInPlayMode(
                scene.path,
                new LoadSceneParameters(LoadSceneMode.Single));
#endif
        }

        void CollectHud()
        {
            Canvas own = GetComponent<Canvas>();
            foreach (Canvas canvas in transform.parent.GetComponentsInChildren<Canvas>(true))
            {
                if (canvas == own || !canvas.isRootCanvas || canvas.renderMode != RenderMode.ScreenSpaceOverlay
                    || canvas.GetComponent<GameMenus>() != null)
                {
                    continue;
                }

                CanvasGroup group = canvas.GetComponent<CanvasGroup>();
                if (group == null)
                {
                    group = canvas.gameObject.AddComponent<CanvasGroup>();
                    group.interactable = false;
                    group.blocksRaycasts = false;
                }

                _hud.Add(group);
            }
        }

        void SetHud(float alpha)
        {
            for (int i = 0; i < _hud.Count; i++)
            {
                if (_hud[i] != null)
                {
                    _hud[i].alpha = alpha;
                }
            }
        }

        void SetBlack(float alpha)
        {
            _black.color = new Color(0f, 0f, 0f, alpha);
            _black.enabled = alpha > 0.001f;
        }

        void SetTitles(float alpha)
        {
            Fade(_heading, alpha);
            Fade(_line, alpha);
            Fade(_end, alpha * 0.8f);
        }

        static void Fade(Text text, float alpha)
        {
            Color color = text.color;
            color.a = alpha;
            text.color = color;
            text.enabled = alpha > 0.001f;
        }

        static CinemachineCamera CreateCamera(Transform parent)
        {
            var item = new GameObject("EndingCamera");
            item.transform.SetParent(parent, false);
            var camera = item.AddComponent<CinemachineCamera>();
            camera.Lens = LensSettings.Default;
            item.SetActive(false);
            return camera;
        }

        static Image Black(Transform parent)
        {
            var item = new GameObject("Black");
            item.transform.SetParent(parent, false);
            var image = item.AddComponent<Image>();
            image.raycastTarget = false;
            RectTransform rect = image.rectTransform;
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;
            return image;
        }

        static Text Label(Transform parent, Font font, int size, float bottom, float top, Color color)
        {
            var item = new GameObject("Label");
            item.transform.SetParent(parent, false);
            var text = item.AddComponent<Text>();
            text.font = font;
            text.fontSize = size;
            text.color = color;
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
