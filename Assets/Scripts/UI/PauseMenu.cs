using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;

namespace ArcaneRush
{
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private Sprite panelSprite;
        [SerializeField] private Sprite buttonSprite;
        private GameObject overlay;
        private GameObject mainPanel;
        private GameObject controlsPanel;
        private GameObject settingsPanel;
        private bool paused;

        public void ConfigureUiAssets(Sprite panel, Sprite button)
        {
            panelSprite = panel;
            buttonSprite = button;
        }

        private void Start()
        {
            GameSettings.Apply();
            CreateUi();
            SetPaused(false);
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (!paused) SetPaused(true);
                else if ((controlsPanel != null && controlsPanel.activeSelf) || (settingsPanel != null && settingsPanel.activeSelf))
                    ShowMainPanel();
                else SetPaused(false);
            }
        }

        private void CreateUi()
        {
            EnsureEventSystem();
            GameObject canvasObject = new GameObject("ARCANE RUSH | Pause UI");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            canvasObject.AddComponent<GraphicRaycaster>();

            overlay = new GameObject("Pause overlay", typeof(RectTransform), typeof(Image));
            overlay.transform.SetParent(canvas.transform, false);
            RectTransform overlayRect = overlay.GetComponent<RectTransform>();
            overlayRect.anchorMin = Vector2.zero;
            overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero;
            overlayRect.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color(.015f, .025f, .045f, .88f);

            mainPanel = CreateCard(overlay.transform, "Pause panel");
            AddText(mainPanel.transform, "PAUSED", 38, new Vector2(0, 205), new Vector2(540, 70), Color.white);
            AddButton(mainPanel.transform, "RESUME", new Vector2(0, 125), () => SetPaused(false));
            AddButton(mainPanel.transform, "CONTROLS", new Vector2(0, 55), ShowControls);
            AddButton(mainPanel.transform, "SETTINGS", new Vector2(0, -15), ShowSettings);
            AddButton(mainPanel.transform, "RETURN TO MAIN MENU", new Vector2(0, -85), ReturnToMenu);
            AddButton(mainPanel.transform, "QUIT GAME", new Vector2(0, -155), QuitGame);
            settingsPanel = SettingsPanelUI.Create(overlay.transform, panelSprite, buttonSprite, ShowMainPanel);

            controlsPanel = CreateCard(overlay.transform, "Controls panel");
            AddText(controlsPanel.transform, "CONTROLS", 38, new Vector2(0, 205), new Vector2(540, 70), Color.white);
            AddText(controlsPanel.transform,
                "W A S D     MOVE\nSHIFT       SPRINT\nSPACE       JUMP / DOUBLE JUMP\nCTRL        DODGE ROLL\nMOUSE       AIM / CAMERA\nSCROLL DOWN FIRST PERSON\nSCROLL UP   THIRD PERSON\nCENTER DOT  SPELL AIM\nLMB         PRIMARY SPELL\nRMB         SECONDARY SPELL\nQ + WHEEL   PRIMARY GAUNTLET\nALT + Q      SECONDARY GAUNTLET\n1-5          QUICK PRIMARY SELECT\nF1-F5        QUICK SECONDARY SELECT\nB            BLINK",
                21, new Vector2(0, 25), new Vector2(520, 300), new Color(.78f, .87f, .98f));
            AddButton(controlsPanel.transform, "BACK", new Vector2(0, -175), ShowMainPanel);
            controlsPanel.SetActive(false);
            overlay.SetActive(false);
        }

        private GameObject CreateCard(Transform parent, string name)
        {
            GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.5f, .5f);
            rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f);
            rect.sizeDelta = new Vector2(620, 560);
            Image image = card.GetComponent<Image>();
            image.sprite = panelSprite;
            image.color = new Color(.055f, .085f, .13f, .98f);
            image.type = Image.Type.Sliced;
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
            rect.sizeDelta = new Vector2(420, 58);
            Image image = buttonObject.GetComponent<Image>();
            image.sprite = buttonSprite;
            image.color = new Color(.12f, .34f, .55f, .96f);
            Button button = buttonObject.GetComponent<Button>();
            button.targetGraphic = image;
            button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(.15f, .38f, .61f);
            colors.highlightedColor = new Color(.25f, .58f, .82f);
            colors.pressedColor = new Color(.06f, .2f, .36f);
            button.colors = colors;
            button.onClick.AddListener(action);
            AddText(buttonObject.transform, label, 19, Vector2.zero, new Vector2(400, 54), Color.white);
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

        private void SetPaused(bool value)
        {
            paused = value;
            if (overlay != null) overlay.SetActive(value);
            Time.timeScale = value ? 0f : 1f;
            Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = value;
            if (value) ShowMainPanel();
        }

        private void ReturnToMenu()
        {
            Time.timeScale = 1f;
            ArcaneMultiplayerManager manager = ArcaneMultiplayerManager.Instance;
            if (manager != null) manager.LeaveSession();
            SceneManager.LoadScene("MainMenu");
        }

        private static void QuitGame()
        {
            Time.timeScale = 1f;
            Application.Quit();
        }

        private static void EnsureEventSystem()
        {
            if (FindObjectOfType<EventSystem>() != null) return;
            GameObject eventObject = new GameObject("EventSystem");
            eventObject.AddComponent<EventSystem>();
            eventObject.AddComponent<StandaloneInputModule>();
        }
    }
}
