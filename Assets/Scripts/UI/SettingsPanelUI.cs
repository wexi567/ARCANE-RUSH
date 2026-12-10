using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Events;

namespace ArcaneRush
{
    public static class SettingsPanelUI
    {
        public static GameObject Create(Transform parent, Sprite panelSprite, Sprite buttonSprite, UnityAction backAction)
        {
            GameObject panel = new GameObject("Settings panel", typeof(RectTransform), typeof(Image));
            panel.transform.SetParent(parent, false);
            RectTransform panelRect = panel.GetComponent<RectTransform>();
            panelRect.anchorMin = new Vector2(.5f, .5f);
            panelRect.anchorMax = new Vector2(.5f, .5f);
            panelRect.pivot = new Vector2(.5f, .5f);
            panelRect.sizeDelta = new Vector2(620f, 590f);
            Image panelImage = panel.GetComponent<Image>();
            panelImage.sprite = panelSprite;
            panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(.035f, .06f, .1f, .97f);

            AddText(panel.transform, "SETTINGS", 38, new Vector2(0f, 235f), new Vector2(520f, 64f));
            AddText(panel.transform, "MASTER VOLUME", 18, new Vector2(-125f, 145f), new Vector2(260f, 34f));
            Slider volume = AddSlider(panel.transform, new Vector2(0f, 105f), GameSettings.MasterVolume, 0f, 1f);
            volume.onValueChanged.AddListener(GameSettings.SetMasterVolume);

            AddText(panel.transform, "MOUSE SENSITIVITY", 18, new Vector2(-105f, 40f), new Vector2(300f, 34f));
            Slider sensitivity = AddSlider(panel.transform, new Vector2(0f, 0f), GameSettings.MouseSensitivity, .5f, 8f);
            sensitivity.onValueChanged.AddListener(GameSettings.SetMouseSensitivity);

            Button fullscreen = AddButton(panel.transform, buttonSprite, "FULLSCREEN: " + (GameSettings.Fullscreen ? "ON" : "OFF"), new Vector2(0f, -85f));
            fullscreen.onClick.AddListener(() =>
            {
                bool enabled = GameSettings.ToggleFullscreen();
                SetButtonText(fullscreen, "FULLSCREEN: " + (enabled ? "ON" : "OFF"));
            });

            Button resolution = AddButton(panel.transform, buttonSprite, "RESOLUTION: " + GameSettings.ResolutionLabel, new Vector2(0f, -155f));
            resolution.onClick.AddListener(() => SetButtonText(resolution, "RESOLUTION: " + GameSettings.CycleResolution()));

            AddText(panel.transform, "Changes are saved automatically.", 14, new Vector2(0f, -215f), new Vector2(480f, 28f));
            Button back = AddButton(panel.transform, buttonSprite, "BACK", new Vector2(0f, -260f));
            back.onClick.AddListener(() => { GameSettings.Save(); backAction?.Invoke(); });
            panel.SetActive(false);
            return panel;
        }

        private static Slider AddSlider(Transform parent, Vector2 position, float value, float min, float max)
        {
            GameObject root = new GameObject("Settings slider", typeof(RectTransform), typeof(Image), typeof(Slider));
            root.transform.SetParent(parent, false);
            Image hitArea = root.GetComponent<Image>();
            hitArea.color = new Color(0f, 0f, 0f, 0f);
            RectTransform rootRect = root.GetComponent<RectTransform>();
            rootRect.anchorMin = new Vector2(.5f, .5f);
            rootRect.anchorMax = new Vector2(.5f, .5f);
            rootRect.anchoredPosition = position;
            rootRect.sizeDelta = new Vector2(380f, 26f);

            GameObject background = CreateImage(root.transform, "Slider background", new Color(.015f, .025f, .045f, .95f));
            background.GetComponent<Image>().raycastTarget = false;
            RectTransform bg = background.GetComponent<RectTransform>();
            bg.anchorMin = new Vector2(0f, .35f);
            bg.anchorMax = new Vector2(1f, .65f);
            bg.offsetMin = Vector2.zero;
            bg.offsetMax = Vector2.zero;

            GameObject fill = CreateImage(root.transform, "Slider fill", new Color(.18f, .62f, .95f, 1f));
            fill.GetComponent<Image>().raycastTarget = false;
            RectTransform fillRect = fill.GetComponent<RectTransform>();
            fillRect.anchorMin = new Vector2(0f, .35f);
            fillRect.anchorMax = new Vector2(1f, .65f);
            fillRect.offsetMin = Vector2.zero;
            fillRect.offsetMax = Vector2.zero;

            GameObject handle = CreateImage(root.transform, "Slider handle", Color.white);
            handle.GetComponent<Image>().raycastTarget = false;
            RectTransform handleRect = handle.GetComponent<RectTransform>();
            handleRect.sizeDelta = new Vector2(20f, 30f);

            Slider slider = root.GetComponent<Slider>();
            slider.minValue = min;
            slider.maxValue = max;
            slider.value = value;
            slider.fillRect = fillRect;
            slider.handleRect = handleRect;
            slider.targetGraphic = handle.GetComponent<Image>();
            slider.direction = Slider.Direction.LeftToRight;
            return slider;
        }

        private static GameObject CreateImage(Transform parent, string name, Color color)
        {
            GameObject imageObject = new GameObject(name, typeof(RectTransform), typeof(Image));
            imageObject.transform.SetParent(parent, false);
            imageObject.GetComponent<Image>().color = color;
            return imageObject;
        }

        private static Button AddButton(Transform parent, Sprite sprite, string label, Vector2 position)
        {
            GameObject root = new GameObject("Settings | " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.5f, .5f);
            rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(410f, 52f);
            Image image = root.GetComponent<Image>();
            image.sprite = sprite;
            image.type = Image.Type.Sliced;
            image.color = new Color(.12f, .35f, .58f, .98f);
            Button button = root.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(.12f, .35f, .58f);
            colors.highlightedColor = new Color(.22f, .56f, .82f);
            colors.pressedColor = new Color(.06f, .18f, .32f);
            button.colors = colors;
            AddText(root.transform, label, 17, Vector2.zero, new Vector2(390f, 48f));
            return button;
        }

        private static void SetButtonText(Button button, string value)
        {
            Text label = button.GetComponentInChildren<Text>();
            if (label != null) label.text = value;
        }

        private static void AddText(Transform parent, string value, int size, Vector2 position, Vector2 dimensions)
        {
            GameObject root = new GameObject("Text | " + value, typeof(RectTransform), typeof(Text));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.5f, .5f);
            rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            Text text = root.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = value;
            text.fontSize = size;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
        }
    }
}
