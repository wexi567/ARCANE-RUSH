using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ArcaneRush
{
    public sealed class MainMenuController : MonoBehaviour
    {
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite buttonSprite;
        [SerializeField] private Transform showcaseCharacter;
        private GameObject mainPanel;
        private GameObject controlsPanel;
        private GameObject settingsPanel;

        public void Configure(Sprite panel, Sprite button, Transform character)
        {
            panelSprite = panel;
            buttonSprite = button;
            showcaseCharacter = character;
        }

        private void Start()
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            Time.timeScale = 1f;
            GameSettings.Apply();
            CreateUi();
        }

        private void Update()
        {
            if (showcaseCharacter != null)
                showcaseCharacter.Rotate(Vector3.up, 12f * Time.deltaTime, Space.World);
            if (Input.GetKeyDown(KeyCode.Escape) && ((controlsPanel != null && controlsPanel.activeSelf) || (settingsPanel != null && settingsPanel.activeSelf)))
                ShowMainPanel();
        }

        private void CreateUi()
        {
            if (FindObjectOfType<EventSystem>() == null)
            {
                GameObject eventObject = new GameObject("EventSystem");
                eventObject.AddComponent<EventSystem>();
                eventObject.AddComponent<StandaloneInputModule>();
            }

            GameObject canvasObject = new GameObject("ARCANE RUSH | Main Menu UI");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObject.AddComponent<GraphicRaycaster>();

            mainPanel = CreateCard(canvas.transform, new Vector2(.24f, .5f), new Vector2(600, 720), "Main menu panel");
            AddText(mainPanel.transform, "ARCANE RUSH", 52, new Vector2(0, 255), new Vector2(520, 90), Color.white);
            AddText(mainPanel.transform, "ELEMENTAL COMBAT ARENA", 18, new Vector2(0, 195), new Vector2(500, 35), new Color(.42f, .78f, 1f));
            AddButton(mainPanel.transform, "PLAY", new Vector2(0, 105), Play);
            AddButton(mainPanel.transform, "CONTROLS", new Vector2(0, 25), ShowControls);
            AddButton(mainPanel.transform, "SETTINGS", new Vector2(0, -55), ShowSettings);
            AddButton(mainPanel.transform, "QUIT", new Vector2(0, -135), Quit);
            settingsPanel = SettingsPanelUI.Create(canvas.transform, panelSprite, buttonSprite, ShowMainPanel);

            controlsPanel = CreateCard(canvas.transform, new Vector2(.24f, .5f), new Vector2(600, 720), "Controls panel");
            AddText(controlsPanel.transform, "CONTROLS", 42, new Vector2(0, 255), new Vector2(520, 80), Color.white);
            AddText(controlsPanel.transform,
                "W A S D     MOVE\nSHIFT       SPRINT\nSPACE       JUMP / DOUBLE JUMP\nCTRL        DODGE ROLL\nMOUSE       AIM / CAMERA\nLMB         PRIMARY SPELL\nRMB         SECONDARY SPELL\nQ + WHEEL   PRIMARY GAUNTLET\nALT + Q      SECONDARY GAUNTLET\n1-5          QUICK PRIMARY SELECT\nF1-F5        QUICK SECONDARY SELECT\nB            BLINK\nESC         PAUSE MENU",
                22, new Vector2(0, 30), new Vector2(520, 360), new Color(.8f, .88f, .98f));
            AddButton(controlsPanel.transform, "BACK", new Vector2(0, -230), ShowMainPanel);
            controlsPanel.SetActive(false);
        }

        private GameObject CreateCard(Transform parent, Vector2 anchor, Vector2 size, string name)
        {
            GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = anchor;
            rect.anchorMax = anchor;
            rect.pivot = new Vector2(.5f, .5f);
            rect.anchoredPosition = Vector2.zero;
            rect.sizeDelta = size;
            Image image = card.GetComponent<Image>();
            image.sprite = panelSprite;
            image.type = Image.Type.Sliced;
            image.color = new Color(.035f, .06f, .1f, .94f);
            return card;
        }

        private void AddText(Transform parent, string value, int size, Vector2 position, Vector2 dimensions, Color color)
        {
            GameObject textObject = new GameObject("Text | " + value, typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(parent, false);
            RectTransform rect = textObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.5f, .5f);
            rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = dimensions;
            Text text = textObject.GetComponent<Text>();
            text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = value;
            text.fontSize = size;
            text.color = color;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap;
            text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private void AddButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = new GameObject("Button | " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.5f, .5f);
            rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(430, 66);
            Image image = buttonObject.GetComponent<Image>();
            image.sprite = buttonSprite;
            image.color = new Color(.1f, .34f, .56f, .98f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(.12f, .35f, .58f);
            colors.highlightedColor = new Color(.22f, .56f, .82f);
            colors.pressedColor = new Color(.06f, .18f, .32f);
            button.colors = colors;
            button.onClick.AddListener(action);
            AddText(buttonObject.transform, label, 22, Vector2.zero, new Vector2(410, 62), Color.white);
        }

        private void ShowControls()
        {
            mainPanel.SetActive(false);
            controlsPanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
        }

        private void ShowSettings()
        {
            mainPanel.SetActive(false);
            controlsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
        }

        private void ShowMainPanel()
        {
            GameSettings.Save();
            controlsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            mainPanel.SetActive(true);
        }

        private static void Play()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("PrototypeArena");
        }

        private static void Quit() => Application.Quit();
    }
}
