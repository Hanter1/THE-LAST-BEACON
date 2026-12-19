using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// Builds the overlay health and stamina bars in the top-left corner and binds them
    /// to the player. Called only from <see cref="Composition.PlayableWorldBuilder"/>.
    /// </summary>
    public static class ArenaVitals
    {
        const float Left = 48f;
        const float Top = 44f;
        const float HealthWidth = 440f;
        const float StaminaWidth = 340f;

        public static PlayerVitalsView Create(Transform parent, CombatActor player)
        {
            if (parent == null)
            {
                throw new ArgumentNullException(nameof(parent));
            }

            if (player == null)
            {
                throw new ArgumentNullException(nameof(player));
            }

            Sprite white = WhiteSprite();
            var canvasObject = new GameObject("VitalsCanvas");
            canvasObject.transform.SetParent(parent, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            Image[] health = CreateBar(
                canvasObject.transform,
                "Health",
                white,
                new Color(0.12f, 0.04f, 0.04f, 0.92f),
                new Color(0.86f, 0.68f, 0.32f, 1f),
                new Color(0.62f, 0.08f, 0.06f, 1f),
                Top,
                HealthWidth,
                12f);
            Image[] stamina = CreateBar(
                canvasObject.transform,
                "Stamina",
                white,
                new Color(0.05f, 0.08f, 0.04f, 0.92f),
                new Color(0.7f, 0.78f, 0.5f, 1f),
                new Color(0.34f, 0.52f, 0.22f, 1f),
                Top + 24f,
                StaminaWidth,
                8f);

            var view = canvasObject.AddComponent<PlayerVitalsView>();
            view.Initialize(player, health[1], health[0], stamina[1], stamina[0]);
            view.BindHealthLength(Parts(health), HealthWidth);
            view.BindStaminaLength(Parts(stamina), StaminaWidth);
            return view;
        }

        static RectTransform[] Parts(Image[] bar)
        {
            var parts = new RectTransform[bar.Length];
            for (int i = 0; i < bar.Length; i++)
            {
                parts[i] = bar[i].rectTransform;
            }

            return parts;
        }

        static Image[] CreateBar(
            Transform parent,
            string name,
            Sprite sprite,
            Color back,
            Color trail,
            Color fill,
            float y,
            float width,
            float height)
        {
            Image frameImage = CreateImage(parent, name + "Frame", sprite, new Color(0.01f, 0.01f, 0.01f, 0.8f), Left - 2f, y - 2f, width + 4f, height + 4f, false);
            Image backImage = CreateImage(parent, name + "Back", sprite, back, Left, y, width, height, false);
            Image trailImage = CreateImage(parent, name + "Trail", sprite, trail, Left, y, width, height, true);
            Image fillImage = CreateImage(parent, name + "Fill", sprite, fill, Left, y, width, height, true);
            return new[] { trailImage, fillImage, frameImage, backImage };
        }

        static Image CreateImage(
            Transform parent,
            string name,
            Sprite sprite,
            Color color,
            float x,
            float y,
            float width,
            float height,
            bool filled)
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

            RectTransform rect = item.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
            return image;
        }

        static Sprite WhiteSprite()
        {
            var texture = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            texture.name = "VitalsWhite";
            texture.SetPixel(0, 0, Color.white);
            texture.Apply();
            var sprite = Sprite.Create(texture, new Rect(0f, 0f, 1f, 1f), new Vector2(0.5f, 0.5f), 1f);
            sprite.name = "VitalsWhite";
            return sprite;
        }
    }
}
