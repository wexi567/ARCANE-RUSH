using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
namespace ArcaneRush
{
    public sealed class KeyBindingsPanelUI : MonoBehaviour
    {
        private GameAction? waitingFor;
        private float captureAfter;
        private Text status;
        private Action backAction;
        private readonly Dictionary<GameAction, Text> keyLabels = new Dictionary<GameAction, Text>();
        public static GameObject Create(Transform parent, Sprite panelSprite, Sprite buttonSprite, Action back)
        {
            GameObject root = new GameObject("Key bindings panel", typeof(RectTransform), typeof(Image));
            root.transform.SetParent(parent, false);
            RectTransform panelRect = root.GetComponent<RectTransform>();
            panelRect.anchorMin = panelRect.anchorMax = new Vector2(.5f, .5f);
            panelRect.sizeDelta = new Vector2(760f, 720f);
            Image panelImage = root.GetComponent<Image>();
            panelImage.sprite = panelSprite; panelImage.type = Image.Type.Sliced;
            panelImage.color = new Color(.035f, .06f, .1f, .98f);
            KeyBindingsPanelUI panel = root.AddComponent<KeyBindingsPanelUI>();
            panel.backAction = back;
            panel.AddText("KEY BINDINGS", 30, new Vector2(0, 315), new Vector2(600, 48));
            panel.status = panel.AddText("Select an action, then press a key.", 14, new Vector2(0, 275), new Vector2(600, 28));
            for (int i = 0; i < GameKeyBindings.Actions.Length; i++)
            {
                GameAction action = GameKeyBindings.Actions[i];
                float y = 225f - i * 42f;
                panel.AddText(GameKeyBindings.Label(action), 16, new Vector2(-145f, y), new Vector2(300f, 34f), TextAnchor.MiddleLeft);
                panel.AddBindButton(buttonSprite, action, new Vector2(190f, y));
            }
            panel.AddButton(buttonSprite, "RESET DEFAULTS", new Vector2(-125f, -285f), panel.ResetDefaults);
            panel.AddButton(buttonSprite, "BACK", new Vector2(125f, -285f), () => panel.backAction?.Invoke());
            root.SetActive(false);
            return root;
        }
        private void Update()
        {
            if (!waitingFor.HasValue || Time.unscaledTime < captureAfter) return;
            if (waitingFor.Value == GameAction.PrimarySpell && Input.GetMouseButtonDown(0))
            {
                GameKeyBindings.Set(waitingFor.Value, KeyCode.Mouse0);
                RefreshLabel(waitingFor.Value); waitingFor = null;
                if (status != null) status.text = "Binding saved.";
                return;
            }
            if (waitingFor.Value == GameAction.SecondarySpell && Input.GetMouseButtonDown(1))
            {
                GameKeyBindings.Set(waitingFor.Value, KeyCode.Mouse1);
                RefreshLabel(waitingFor.Value); waitingFor = null;
                if (status != null) status.text = "Binding saved.";
                return;
            }
            foreach (KeyCode key in Enum.GetValues(typeof(KeyCode)))
            {
                if (key == KeyCode.None || key == KeyCode.Escape || key == KeyCode.Print || key == KeyCode.Menu || key == KeyCode.Pause) continue;
                if (!Input.GetKeyDown(key)) continue;
                GameKeyBindings.Set(waitingFor.Value, key);
                RefreshLabel(waitingFor.Value);
                waitingFor = null;
                if (status != null) status.text = "Binding saved.";
                return;
            }
        }
        private void AddBindButton(Sprite sprite, GameAction action, Vector2 position)
        {
            GameObject root = new GameObject("Bind | " + action, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(transform, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position; rect.sizeDelta = new Vector2(190f, 34f);
            Image image = root.GetComponent<Image>(); image.sprite = sprite; image.type = Image.Type.Sliced;
            image.color = new Color(.12f, .35f, .58f, .98f);
            Button button = root.GetComponent<Button>(); button.targetGraphic = image;
            Text label = AddText(GameKeyBindings.Get(action).ToString(), 15, Vector2.zero, new Vector2(180f, 30f));
            label.transform.SetParent(root.transform, false); keyLabels[action] = label;
            button.onClick.AddListener(() => { waitingFor = action; captureAfter = Time.unscaledTime + .2f; if (status != null) status.text = "Press a key for " + GameKeyBindings.Label(action) + " (ESC cancels)."; });
        }
        private void ResetDefaults()
        {
            foreach (GameAction action in GameKeyBindings.Actions) { GameKeyBindings.Reset(action); RefreshLabel(action); }
            waitingFor = null; if (status != null) status.text = "Default bindings restored.";
        }
        private void RefreshLabel(GameAction action) { if (keyLabels.TryGetValue(action, out Text label) && label != null) label.text = GameKeyBindings.Get(action).ToString(); }
        private Text AddText(string value, int size, Vector2 position, Vector2 dimensions, TextAnchor alignment = TextAnchor.MiddleCenter)
        {
            GameObject root = new GameObject("Text | " + value, typeof(RectTransform), typeof(Text));
            root.transform.SetParent(transform, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = dimensions;
            Text text = root.GetComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = value; text.fontSize = size; text.color = Color.white; text.alignment = alignment;
            return text;
        }
        private void AddButton(Sprite sprite, string label, Vector2 position, Action action)
        {
            GameObject root = new GameObject("Button | " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(transform, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = new Vector2(220f, 48f);
            Image image = root.GetComponent<Image>(); image.sprite = sprite; image.type = Image.Type.Sliced; image.color = new Color(.12f, .35f, .58f, .98f);
            Button button = root.GetComponent<Button>(); button.targetGraphic = image; button.onClick.AddListener(() => action?.Invoke());
            Text labelText = AddText(label, 15, Vector2.zero, new Vector2(210f, 42f)); labelText.transform.SetParent(root.transform, false);
        }
    }
}