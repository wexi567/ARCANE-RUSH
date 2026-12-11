using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using Unity.Netcode;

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
        private GameObject keyBindingsPanel;
        private bool paused;
        private bool initialized;
        public static bool GameplayInputBlocked { get; private set; }

        public void ConfigureUiAssets(Sprite panel, Sprite button) { panelSprite = panel; buttonSprite = button; }

        private void Start()
        {
            // Network players initialize this menu only after ownership is known.
            if (GetComponent<NetworkObject>() != null) return;
            InitializeForLocalPlayer();
        }

        public void InitializeForLocalPlayer()
        {
            if (initialized) return;
            initialized = true;
            GameSettings.Apply();
            CreateUi();
            SetPaused(false);
        }

        private void OnEnable()
        {
            if (!initialized && ShouldInitializeForLocalPlayer())
                InitializeForLocalPlayer();
        }

        private bool ShouldInitializeForLocalPlayer()
        {
            NetworkObject networkObject = GetComponent<NetworkObject>();
            if (networkObject == null) return true;

            NetworkManager manager = NetworkManager.Singleton;
            return networkObject.IsOwner ||
                (manager != null && manager.IsHost && networkObject.OwnerClientId == manager.LocalClientId);
        }

        private void Update()
        {
            if (!initialized && ShouldInitializeForLocalPlayer())
                InitializeForLocalPlayer();
            if (!initialized) return;

            if (Input.GetKeyDown(KeyCode.Escape))
            {
                if (!paused) SetPaused(true);
                else if ((controlsPanel != null && controlsPanel.activeSelf) ||
                         (settingsPanel != null && settingsPanel.activeSelf) ||
                         (keyBindingsPanel != null && keyBindingsPanel.activeSelf))
                    ShowMainPanel();
                else SetPaused(false);
            }
        }

        private void OnDestroy()
        {
            if (!paused) return;
            GameplayInputBlocked = false;
            Time.timeScale = 1f;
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
            overlayRect.anchorMin = Vector2.zero; overlayRect.anchorMax = Vector2.one;
            overlayRect.offsetMin = Vector2.zero; overlayRect.offsetMax = Vector2.zero;
            overlay.GetComponent<Image>().color = new Color(.015f, .025f, .045f, .88f);

            mainPanel = CreateCard(overlay.transform, "Pause panel");
            AddText(mainPanel.transform, "GAME MENU", 38, new Vector2(0, 220), new Vector2(540, 70), Color.white);
            AddButton(mainPanel.transform, "RESUME", new Vector2(0, 145), () => SetPaused(false));
            AddButton(mainPanel.transform, "CONTROLS", new Vector2(0, 75), ShowControls);
            AddButton(mainPanel.transform, "KEY BINDINGS", new Vector2(0, 5), ShowKeyBindings);
            AddButton(mainPanel.transform, "SETTINGS", new Vector2(0, -65), ShowSettings);
            AddButton(mainPanel.transform, "RETURN TO MAIN MENU", new Vector2(0, -135), ReturnToMenu);
            AddButton(mainPanel.transform, "QUIT GAME", new Vector2(0, -205), QuitGame);

            settingsPanel = SettingsPanelUI.Create(overlay.transform, panelSprite, buttonSprite, ShowMainPanel);
            keyBindingsPanel = KeyBindingsPanelUI.Create(overlay.transform, panelSprite, buttonSprite, ShowMainPanel);
            controlsPanel = CreateCard(overlay.transform, "Controls panel");
            AddText(controlsPanel.transform, "CONTROLS", 38, new Vector2(0, 205), new Vector2(540, 70), Color.white);
            AddText(controlsPanel.transform,
                "W A S D     MOVE\nSHIFT       SPRINT\nSPACE       JUMP / DOUBLE JUMP\nCTRL        DODGE ROLL\nMOUSE       AIM / CAMERA\nSCROLL UP   FIRST PERSON\nSCROLL DOWN THIRD PERSON\nCENTER DOT  SPELL AIM\nLMB         PRIMARY SPELL\nRMB         SECONDARY SPELL\nQ + WHEEL   PRIMARY GAUNTLET\nALT + Q     SECONDARY GAUNTLET\n1-6         QUICK PRIMARY SELECT\nF1-F6       QUICK SECONDARY SELECT\nB           BLINK",
                19, new Vector2(0, 15), new Vector2(540, 340), new Color(.78f, .87f, .98f));
            AddButton(controlsPanel.transform, "BACK", new Vector2(0, -205), ShowMainPanel);
            controlsPanel.SetActive(false);
            overlay.SetActive(false);
        }

        private GameObject CreateCard(Transform parent, string name)
        {
            GameObject card = new GameObject(name, typeof(RectTransform), typeof(Image));
            card.transform.SetParent(parent, false);
            RectTransform rect = card.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f);
            rect.pivot = new Vector2(.5f, .5f); rect.sizeDelta = new Vector2(650, 620);
            Image image = card.GetComponent<Image>();
            image.sprite = panelSprite; image.color = new Color(.055f, .085f, .13f, .98f); image.type = Image.Type.Sliced;
            return card;
        }

        private void AddText(Transform parent, string value, int size, Vector2 position, Vector2 dimensions, Color color)
        {
            GameObject root = new GameObject("Text | " + value, typeof(RectTransform), typeof(Text));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = dimensions;
            Text text = root.GetComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = value; text.fontSize = size; text.color = color; text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Wrap; text.verticalOverflow = VerticalWrapMode.Overflow;
        }

        private void AddButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            GameObject root = new GameObject("Button | " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            root.transform.SetParent(parent, false);
            RectTransform rect = root.GetComponent<RectTransform>();
            rect.anchorMin = rect.anchorMax = new Vector2(.5f, .5f); rect.anchoredPosition = position; rect.sizeDelta = new Vector2(420, 58);
            Image image = root.GetComponent<Image>(); image.sprite = buttonSprite; image.color = new Color(.12f, .34f, .55f, .96f);
            Button button = root.GetComponent<Button>(); button.targetGraphic = image; button.transition = Selectable.Transition.ColorTint;
            ColorBlock colors = button.colors; colors.normalColor = new Color(.15f, .38f, .61f);
            colors.highlightedColor = new Color(.25f, .58f, .82f); colors.pressedColor = new Color(.06f, .2f, .36f);
            button.colors = colors; button.onClick.AddListener(action);
            GameObject textObject = new GameObject("Label", typeof(RectTransform), typeof(Text));
            textObject.transform.SetParent(root.transform, false);
            RectTransform textRect = textObject.GetComponent<RectTransform>();
            textRect.anchorMin = Vector2.zero; textRect.anchorMax = Vector2.one; textRect.offsetMin = Vector2.zero; textRect.offsetMax = Vector2.zero;
            Text text = textObject.GetComponent<Text>(); text.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            text.text = label; text.fontSize = 19; text.color = Color.white; text.alignment = TextAnchor.MiddleCenter; text.raycastTarget = false;
        }

        private void ShowControls() { mainPanel.SetActive(false); controlsPanel.SetActive(true); settingsPanel.SetActive(false); keyBindingsPanel.SetActive(false); }
        private void ShowKeyBindings() { mainPanel.SetActive(false); controlsPanel.SetActive(false); settingsPanel.SetActive(false); keyBindingsPanel.SetActive(true); }
        private void ShowSettings() { mainPanel.SetActive(false); controlsPanel.SetActive(false); settingsPanel.SetActive(true); keyBindingsPanel.SetActive(false); }
        private void ShowMainPanel()
        {
            GameSettings.Save();
            controlsPanel.SetActive(false); settingsPanel.SetActive(false); keyBindingsPanel.SetActive(false); mainPanel.SetActive(true);
        }

        private void SetPaused(bool value)
        {
            paused = value;
            GameplayInputBlocked = value;
            if (overlay != null) overlay.SetActive(value);
            bool multiplayerSession = NetworkManager.Singleton != null && NetworkManager.Singleton.IsListening;
            // In a hosted session the server must keep simulating every player. Only local input is blocked.
            Time.timeScale = multiplayerSession ? 1f : (value ? 0f : 1f);
            Cursor.lockState = value ? CursorLockMode.None : CursorLockMode.Locked;
            Cursor.visible = value;
            if (value) ShowMainPanel();
        }

        private void ReturnToMenu()
        {
            GameplayInputBlocked = false; Time.timeScale = 1f;
            ArcaneMultiplayerManager manager = ArcaneMultiplayerManager.Instance;
            if (manager != null) manager.LeaveSession();
            SceneManager.LoadScene("MainMenu");
        }
        private static void QuitGame() { GameplayInputBlocked = false; Time.timeScale = 1f; Application.Quit(); }

        private static void EnsureEventSystem()
        {
            EventSystem current = FindObjectOfType<EventSystem>();
            if (current != null) return;
            GameObject root = new GameObject("EventSystem");
            root.AddComponent<EventSystem>();
            root.AddComponent<StandaloneInputModule>();
        }
    }
}