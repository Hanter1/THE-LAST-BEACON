using System;
using TheLastBeacon.Domain.Combat;
using UnityEngine;
using UnityEngine.UI;

namespace TheLastBeacon.Presentation.UI
{
    /// <summary>
    /// Builds the overlay health and stamina readout and binds it to the player.
    /// Called only from <see cref="Composition.PlayableWorldBuilder"/>.
    /// </summary>
    public static class ArenaVitals
    {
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

            Font font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (font == null)
            {
                throw new InvalidOperationException(
                    "Built-in font 'LegacyRuntime.ttf' was not found.");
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

            var panel = CreateImage(
                canvasObject.transform,
                "Panel",
                white,
                new Color(0.05f, 0.05f, 0.06f, 0.72f),
                24f,
                24f,
                360f,
                92f);
            var healthLabel = CreateLabel(panel.transform, "HealthLabel", font, 16, 12f, 8f, 336f, 22f);
            var healthFill = CreateBar(
                panel.transform,
                "Health",
                white,
                new Color(0.22f, 0.08f, 0.08f, 0.95f),
                new Color(0.74f, 0.18f, 0.16f, 1f),
                12f,
                34f,
                336f,
                16f);
            var staminaLabel = CreateLabel(panel.transform, "StaminaLabel", font, 16, 12f, 54f, 336f, 18f);
            var staminaFill = CreateBar(
                panel.transform,
                "Stamina",
                white,
                new Color(0.16f, 0.14f, 0.08f, 0.95f),
                new Color(0.78f, 0.62f, 0.22f, 1f),
                12f,
                74f,
                336f,
                12f);

            var view = canvasObject.AddComponent<PlayerVitalsView>();
            view.Initialize(player, healthFill, staminaFill, healthLabel, staminaLabel);
            return view;
        }

        static Image CreateBar(
            Transform parent,
            string name,
            Sprite sprite,
            Color back,
            Color fill,
            float x,
            float y,
            float width,
            float height)
        {
            CreateImage(parent, name + "Back", sprite, back, x, y, width, height);
            return CreateImage(parent, name + "Fill", sprite, fill, x, y, width, height, true);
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
            bool filled = false)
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

            Place(item.GetComponent<RectTransform>(), x, y, width, height);
            return image;
        }

        static Text CreateLabel(
            Transform parent,
            string name,
            Font font,
            int size,
            float x,
            float y,
            float width,
            float height)
        {
            var item = new GameObject(name);
            item.transform.SetParent(parent, false);
            var text = item.AddComponent<Text>();
            if (font.material == null)
            {
                throw new InvalidOperationException("Built-in font 'LegacyRuntime.ttf' has no material.");
            }

            text.font = font;
            text.material = font.material;
            text.fontSize = size;
            text.supportRichText = false;
            text.alignment = TextAnchor.MiddleLeft;
            text.color = new Color(0.93f, 0.9f, 0.84f, 1f);
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.raycastTarget = false;
            text.text = name;
            Place(item.GetComponent<RectTransform>(), x, y, width, height);
            return text;
        }

        static void Place(RectTransform rect, float x, float y, float width, float height)
        {
            rect.anchorMin = new Vector2(0f, 1f);
            rect.anchorMax = new Vector2(0f, 1f);
            rect.pivot = new Vector2(0f, 1f);
            rect.anchoredPosition = new Vector2(x, -y);
            rect.sizeDelta = new Vector2(width, height);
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
