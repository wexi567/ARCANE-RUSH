using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.EventSystems;
using System;
using System.Globalization;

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
        private GameObject multiplayerPanel;
        private GameObject createRoomPanel;
        private GameObject joinRoomPanel;
        private GameObject characterSelectPanel;
        private InputField nicknameInput;
        private Text characterSelectionStatus;
        private Text selectedCharacterLabel;
        private int selectedCharacterIndex;
        private Action pendingStartAction;
        private Action characterSelectionBackAction;
        private InputField createNameInput;
        private InputField createPasswordInput;
        private InputField createMaxPlayersInput;
        private InputField joinNameInput;
        private InputField joinPasswordInput;
        private Text createStatus;
        private Text joinStatus;
        private ArcaneMultiplayerManager multiplayer;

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
            multiplayer = ArcaneMultiplayerManager.EnsureExists();
            multiplayer.StatusChanged += SetMultiplayerStatus;
            CreateUi();
            selectedCharacterIndex = Mathf.Clamp(PlayerPrefs.GetInt(PlayerAppearance.CharacterPreferenceKey, 0), 0, 1);
            UpdateCharacterPreview();
        }

        private void LateUpdate()
        {
            // Gameplay camera setup must never leave the menu with a locked or hidden cursor.
            if (Cursor.lockState != CursorLockMode.None) Cursor.lockState = CursorLockMode.None;
            if (!Cursor.visible) Cursor.visible = true;
        }

        private void Update()
        {
            if (showcaseCharacter != null)
                showcaseCharacter.Rotate(Vector3.up, 12f * Time.deltaTime, Space.World);
            if (Input.GetKeyDown(KeyCode.Escape) && characterSelectPanel != null && characterSelectPanel.activeSelf)
            {
                if (characterSelectionBackAction != null) characterSelectionBackAction.Invoke();
                else ShowMainPanel();
                return;
            }
            if (Input.GetKeyDown(KeyCode.Escape) &&
                ((controlsPanel != null && controlsPanel.activeSelf) ||
                 (settingsPanel != null && settingsPanel.activeSelf) ||
                 (multiplayerPanel != null && multiplayerPanel.activeSelf) ||
                 (createRoomPanel != null && createRoomPanel.activeSelf) ||
                 (joinRoomPanel != null && joinRoomPanel.activeSelf)))
                ShowMainPanel();
        }

        private void CreateUi()
        {
            EnsureUiInput();

            GameObject canvasObject = new GameObject("ARCANE RUSH | Main Menu UI");
            Canvas canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 20;
            canvas.enabled = true;
            CanvasScaler scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920, 1080);
            scaler.matchWidthOrHeight = .5f;
            GraphicRaycaster raycaster = canvasObject.AddComponent<GraphicRaycaster>();
            raycaster.enabled = true;
            canvasObject.SetActive(true);

            mainPanel = CreateCard(canvas.transform, new Vector2(.235f, .5f), new Vector2(680, 760), "Main menu panel");
            CreatePatchNotes(canvas.transform);
            AddText(mainPanel.transform, "ARCANE RUSH", 58, new Vector2(0, 285), new Vector2(600, 90), Color.white);
            AddText(mainPanel.transform, "ELEMENTAL COMBAT ARENA", 18, new Vector2(0, 225), new Vector2(560, 35), new Color(.42f, .78f, 1f));
            AddText(mainPanel.transform, "CHOOSE YOUR DESTINATION", 14, new Vector2(0, 175), new Vector2(520, 28), new Color(.55f, .67f, .8f));
            AddButton(mainPanel.transform, "PLAY SOLO", new Vector2(0, 95), Play);
            AddButton(mainPanel.transform, "MULTIPLAYER", new Vector2(0, 5), ShowMultiplayer);
            AddButton(mainPanel.transform, "CONTROLS", new Vector2(0, -85), ShowControls);
            AddButton(mainPanel.transform, "SETTINGS", new Vector2(0, -175), ShowSettings);
            AddButton(mainPanel.transform, "QUIT GAME", new Vector2(0, -265), Quit);
            settingsPanel = SettingsPanelUI.Create(canvas.transform, panelSprite, buttonSprite, ShowMainPanel);

            multiplayerPanel = CreateCard(canvas.transform, new Vector2(.24f, .5f), new Vector2(600, 720), "Multiplayer panel");
            AddText(multiplayerPanel.transform, "MULTIPLAYER", 42, new Vector2(0, 245), new Vector2(520, 80), Color.white);
            AddText(multiplayerPanel.transform, "HOST A ROOM OR JOIN A FRIEND", 17, new Vector2(0, 190), new Vector2(500, 35), new Color(.55f, .78f, 1f));
            AddButton(multiplayerPanel.transform, "CREATE ROOM", new Vector2(0, 75), ShowCreateRoom);
            AddButton(multiplayerPanel.transform, "JOIN ROOM", new Vector2(0, -15), ShowJoinRoom);
            AddButton(multiplayerPanel.transform, "BACK", new Vector2(0, -125), ShowMainPanel);
            multiplayerPanel.SetActive(false);

            createRoomPanel = CreateCard(canvas.transform, new Vector2(.24f, .5f), new Vector2(600, 720), "Create room panel");
            AddText(createRoomPanel.transform, "CREATE ROOM", 40, new Vector2(0, 245), new Vector2(520, 75), Color.white);
            AddText(createRoomPanel.transform, "ROOM NAME", 16, new Vector2(0, 165), new Vector2(440, 28), new Color(.68f, .8f, .94f));
            createNameInput = AddInputField(createRoomPanel.transform, "Room name", new Vector2(0, 120), false, false);
            AddText(createRoomPanel.transform, "PASSWORD", 16, new Vector2(0, 50), new Vector2(440, 28), new Color(.68f, .8f, .94f));
            createPasswordInput = AddInputField(createRoomPanel.transform, "Password", new Vector2(0, 5), true, false);
            AddText(createRoomPanel.transform, "MAX PLAYERS (2-8)", 16, new Vector2(0, -65), new Vector2(440, 28), new Color(.68f, .8f, .94f));
            createMaxPlayersInput = AddInputField(createRoomPanel.transform, "8", new Vector2(0, -110), false, true);
            createMaxPlayersInput.text = "8";
            createStatus = AddTextElement(createRoomPanel.transform, "", 15, new Vector2(0, -175), new Vector2(500, 55), new Color(.55f, .82f, 1f));
            AddButton(createRoomPanel.transform, "CREATE AND HOST", new Vector2(0, -245), CreateRoom);
            AddButton(createRoomPanel.transform, "BACK", new Vector2(0, -315), ShowMultiplayer);
            createRoomPanel.SetActive(false);

            joinRoomPanel = CreateCard(canvas.transform, new Vector2(.24f, .5f), new Vector2(600, 720), "Join room panel");
            AddText(joinRoomPanel.transform, "JOIN ROOM", 40, new Vector2(0, 245), new Vector2(520, 75), Color.white);
            AddText(joinRoomPanel.transform, "ROOM NAME", 16, new Vector2(0, 155), new Vector2(440, 28), new Color(.68f, .8f, .94f));
            joinNameInput = AddInputField(joinRoomPanel.transform, "Room name", new Vector2(0, 110), false, false);
            AddText(joinRoomPanel.transform, "PASSWORD", 16, new Vector2(0, 35), new Vector2(440, 28), new Color(.68f, .8f, .94f));
            joinPasswordInput = AddInputField(joinRoomPanel.transform, "Password", new Vector2(0, -10), true, false);
            joinStatus = AddTextElement(joinRoomPanel.transform, "", 15, new Vector2(0, -90), new Vector2(500, 55), new Color(.55f, .82f, 1f));
            AddButton(joinRoomPanel.transform, "JOIN", new Vector2(0, -175), JoinRoom);
            AddButton(joinRoomPanel.transform, "BACK", new Vector2(0, -255), ShowMultiplayer);
            joinRoomPanel.SetActive(false);

            controlsPanel = CreateCard(canvas.transform, new Vector2(.24f, .5f), new Vector2(600, 720), "Controls panel");
            AddText(controlsPanel.transform, "CONTROLS", 42, new Vector2(0, 255), new Vector2(520, 80), Color.white);
            AddText(controlsPanel.transform,
                "W A S D     MOVE\nSHIFT       SPRINT\nSPACE       JUMP / DOUBLE JUMP\nCTRL        DODGE ROLL\nMOUSE       AIM / CAMERA\nLMB         PRIMARY SPELL\nRMB         SECONDARY SPELL\nQ + WHEEL   PRIMARY GAUNTLET\nALT + Q      SECONDARY GAUNTLET\n1-5          QUICK PRIMARY SELECT\nF1-F5        QUICK SECONDARY SELECT\nB            BLINK\nESC         PAUSE MENU",
                22, new Vector2(0, 30), new Vector2(520, 360), new Color(.8f, .88f, .98f));
            AddButton(controlsPanel.transform, "BACK", new Vector2(0, -230), ShowMainPanel);
            controlsPanel.SetActive(false);

            characterSelectPanel = CreateCard(canvas.transform, new Vector2(.5f, .5f), new Vector2(700, 800), "Player setup panel");
            AddText(characterSelectPanel.transform, "PLAYER SETUP", 44, new Vector2(0, 305), new Vector2(600, 72), Color.white);
            AddText(characterSelectPanel.transform, "CREATE YOUR ARENA IDENTITY", 17, new Vector2(0, 255), new Vector2(560, 32), new Color(.42f, .78f, 1f));
            AddText(characterSelectPanel.transform, "YOUR NICKNAME", 16, new Vector2(0, 185), new Vector2(490, 28), new Color(.72f, .82f, .94f));
            nicknameInput = AddInputField(characterSelectPanel.transform, "Enter nickname", new Vector2(0, 130), false, false);
            nicknameInput.characterLimit = 16;
            AddText(characterSelectPanel.transform, "CHOOSE YOUR CHARACTER", 19, new Vector2(0, 48), new Vector2(540, 34), Color.white);
            AddText(characterSelectPanel.transform, "Select the appearance other players will see.", 14, new Vector2(0, 12), new Vector2(540, 26), new Color(.55f, .67f, .8f));
            AddButton(characterSelectPanel.transform, "MAIN CHARACTER", new Vector2(0, -65), () => SelectCharacter(0));
            AddButton(characterSelectPanel.transform, "ALTERNATIVE CHARACTER", new Vector2(0, -150), () => SelectCharacter(1));
            selectedCharacterLabel = AddTextElement(characterSelectPanel.transform, "SELECTED: MAIN CHARACTER", 17, new Vector2(0, -220), new Vector2(540, 30), new Color(.45f, .85f, 1f));
            characterSelectionStatus = AddTextElement(characterSelectPanel.transform, string.Empty, 15, new Vector2(0, -255), new Vector2(540, 28), new Color(1f, .42f, .38f));
            AddButton(characterSelectPanel.transform, "CONTINUE", new Vector2(0, -315), ConfirmCharacterSelection);
            AddButton(characterSelectPanel.transform, "BACK", new Vector2(0, -390), ShowMainPanel);
            characterSelectPanel.SetActive(false);
        }

        private void CreatePatchNotes(Transform canvas)
        {
            GameObject panel = CreateCard(canvas, new Vector2(.78f, .5f), new Vector2(600, 760), "Patch notes panel");
            AddText(panel.transform, "PATCH NOTES", 34, new Vector2(0f, 300f), new Vector2(500f, 58f), new Color(.55f, .82f, 1f));

            GameObject viewportObject = new GameObject("Patch notes | Scroll viewport", typeof(RectTransform), typeof(Image), typeof(Mask));
            viewportObject.transform.SetParent(panel.transform, false);
            RectTransform viewport = viewportObject.GetComponent<RectTransform>();
            viewport.anchorMin = new Vector2(.055f, .055f);
            viewport.anchorMax = new Vector2(.945f, .84f);
            viewport.offsetMin = Vector2.zero;
            viewport.offsetMax = Vector2.zero;
            viewportObject.GetComponent<Image>().color = new Color(.015f, .03f, .05f, .55f);
            viewportObject.GetComponent<Mask>().showMaskGraphic = false;

            GameObject contentObject = new GameObject("Patch notes | Scroll content", typeof(RectTransform));
            contentObject.transform.SetParent(viewportObject.transform, false);
            RectTransform content = contentObject.GetComponent<RectTransform>();
            content.anchorMin = new Vector2(0f, 1f);
            content.anchorMax = new Vector2(1f, 1f);
            content.pivot = new Vector2(.5f, 1f);
            content.anchoredPosition = Vector2.zero;
            content.sizeDelta = new Vector2(0f, 1320f);

            GameObject notesObject = new GameObject("Patch notes | Text", typeof(RectTransform), typeof(Text));
            notesObject.transform.SetParent(contentObject.transform, false);
            RectTransform notesRect = notesObject.GetComponent<RectTransform>();
            notesRect.anchorMin = new Vector2(.03f, 0f);
            notesRect.anchorMax = new Vector2(.97f, 1f);
            notesRect.offsetMin = new Vector2(0f, 12f);
            notesRect.offsetMax = new Vector2(0f, -12f);
            Text notes = notesObject.GetComponent<Text>();
            notes.font = Resources.GetBuiltinResource<Font>("Arial.ttf");
            notes.fontSize = 18;
            notes.color = new Color(.82f, .89f, .97f);
            notes.alignment = TextAnchor.UpperLeft;
            notes.horizontalOverflow = HorizontalWrapMode.Wrap;
            notes.verticalOverflow = VerticalWrapMode.Overflow;
            notes.raycastTarget = false;
            notes.text =
                "v140 — MAP, CHARACTERS & TOXIC MAGIC\n" +
                "• Added Breeze Island 2 as the playable terrain with mesh collision.\n" +
                "• Added main/alternative character selection and network-synced nicknames.\n" +
                "• Added the green toxic-cloud gauntlet and imported fireball model.\n" +
                "• Host and clients now initialize the same local pause menu.\n\n" +
                "v136 — GAMEPLAY\n" +
                "• Added health bars and floating damage numbers.\n" +
                "• Added configurable gameplay key bindings.\n" +
                "• ESC opens a local menu without pausing the hosted match.\n" +
                "• Camera mode switches: scroll up = first person, down = third person.\n\n" +
                "v131 — MENU & INPUT\n" +
                "• Improved menu EventSystem and button input setup.\n" +
                "• Added input diagnostics.\n\n" +
                "v125 — SPELLS & CAMERA\n" +
                "• Enlarged the 3D fireball and improved its impact/trail effects.\n" +
                "• Added the centered aiming reticle and camera mode switching.\n\n" +
                "ASSET CREDITS\n" +
                "Breeze Island 2 - Minecraft by cubical.xyz, based on the original map by xBayani.\n" +
                "Source: Sketchfab — https://sketchfab.com/3d-models/breeze-island-2-minecraft-0e3df03e900640788b3c2657d8bcddcb\n" +
                "License: Creative Commons Attribution (CC BY). The map was compressed for Unity import.\n\n" +
                "Use the mouse wheel over this panel to scroll through older notes.";

            ScrollRect scroll = panel.AddComponent<ScrollRect>();
            scroll.viewport = viewport;
            scroll.content = content;
            scroll.horizontal = false;
            scroll.vertical = true;
            scroll.movementType = ScrollRect.MovementType.Clamped;
            scroll.scrollSensitivity = 34f;
        }

        private static void EnsureUiInput()
        {
            EventSystem eventSystem = FindObjectOfType<EventSystem>();
            if (eventSystem == null)
            {
                GameObject eventObject = new GameObject("ARCANE RUSH | EventSystem");
                eventSystem = eventObject.AddComponent<EventSystem>();
            }

            eventSystem.gameObject.SetActive(true);
            eventSystem.enabled = true;
            eventSystem.sendNavigationEvents = true;

            StandaloneInputModule standalone = eventSystem.GetComponent<StandaloneInputModule>();
            BaseInputModule[] modules = eventSystem.GetComponents<BaseInputModule>();
            foreach (BaseInputModule module in modules)
            {
                if (module == null || module == standalone) continue;
                module.enabled = false;
                Destroy(module);
            }

            if (standalone == null)
                standalone = eventSystem.gameObject.AddComponent<StandaloneInputModule>();

            standalone.enabled = true;
            standalone.forceModuleActive = true;
            eventSystem.UpdateModules();

            Debug.Log("ARCANE RUSH UI INPUT: EventSystem=" + eventSystem.name +
                ", module=" + standalone.GetType().Name +
                ", enabled=" + standalone.enabled +
                ", inputBackend=Legacy Input Manager");
        }

        private InputField AddInputField(Transform parent, string placeholder, Vector2 position, bool password, bool integer)
        {
            GameObject fieldObject = new GameObject("Input | " + placeholder, typeof(RectTransform), typeof(Image), typeof(InputField));
            fieldObject.transform.SetParent(parent, false);
            RectTransform rect = fieldObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.5f, .5f);
            rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(430, 52);
            Image image = fieldObject.GetComponent<Image>();
            image.color = new Color(.035f, .07f, .11f, .98f);

            Text valueText = AddTextElement(fieldObject.transform, "", 19, Vector2.zero, new Vector2(400, 44), Color.white);
            RectTransform valueRect = valueText.rectTransform;
            valueRect.anchorMin = Vector2.zero;
            valueRect.anchorMax = Vector2.one;
            valueRect.offsetMin = new Vector2(14, 3);
            valueRect.offsetMax = new Vector2(-14, -3);
            valueText.alignment = TextAnchor.MiddleLeft;
            valueText.raycastTarget = false;

            Text placeholderText = AddTextElement(fieldObject.transform, placeholder, 18, Vector2.zero, new Vector2(400, 44), new Color(.48f, .57f, .68f));
            RectTransform placeholderRect = placeholderText.rectTransform;
            placeholderRect.anchorMin = Vector2.zero;
            placeholderRect.anchorMax = Vector2.one;
            placeholderRect.offsetMin = new Vector2(14, 3);
            placeholderRect.offsetMax = new Vector2(-14, -3);
            placeholderText.alignment = TextAnchor.MiddleLeft;
            placeholderText.raycastTarget = false;

            InputField input = fieldObject.GetComponent<InputField>();
            input.targetGraphic = image;
            input.textComponent = valueText;
            input.placeholder = placeholderText;
            input.contentType = password ? InputField.ContentType.Password :
                integer ? InputField.ContentType.IntegerNumber : InputField.ContentType.Standard;
            input.characterLimit = integer ? 1 : 64;
            return input;
        }

        private Text AddTextElement(Transform parent, string value, int size, Vector2 position, Vector2 dimensions, Color color)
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
            text.raycastTarget = false;
            return text;
        }

        private void SetMultiplayerStatus(string message)
        {
            if (createStatus != null) createStatus.text = message;
            if (joinStatus != null) joinStatus.text = message;
        }

        private void ShowMultiplayer()
        {
            if (characterSelectPanel != null) characterSelectPanel.SetActive(false);
            mainPanel.SetActive(false);
            controlsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            multiplayerPanel.SetActive(true);
            createRoomPanel.SetActive(false);
            joinRoomPanel.SetActive(false);
        }

        private void ShowCreateRoom()
        {
            if (characterSelectPanel != null) characterSelectPanel.SetActive(false);
            multiplayerPanel.SetActive(false);
            createRoomPanel.SetActive(true);
            joinRoomPanel.SetActive(false);
            SetMultiplayerStatus("Nazwa: 3-32 znaki. Hasło: 4-64 znaki. Limit: 2-8 graczy.");
        }

        private void ShowJoinRoom()
        {
            if (characterSelectPanel != null) characterSelectPanel.SetActive(false);
            multiplayerPanel.SetActive(false);
            createRoomPanel.SetActive(false);
            joinRoomPanel.SetActive(true);
            SetMultiplayerStatus("Wpisz dokładną nazwę pokoju i hasło hosta.");
        }

        private bool TryGetRoomSettings(out string roomName, out string password, out int maxPlayers)
        {
            roomName = createNameInput != null ? createNameInput.text.Trim() : string.Empty;
            password = createPasswordInput != null ? createPasswordInput.text : string.Empty;
            int.TryParse(createMaxPlayersInput != null ? createMaxPlayersInput.text : string.Empty,
                NumberStyles.Integer, CultureInfo.InvariantCulture, out maxPlayers);

            if (roomName.Length < 3 || roomName.Length > 32)
            {
                SetMultiplayerStatus("Nazwa pokoju musi mieć od 3 do 32 znaków.");
                return false;
            }
            if (password.Length < 4 || password.Length > 64)
            {
                SetMultiplayerStatus("Hasło musi mieć od 4 do 64 znaków.");
                return false;
            }
            if (maxPlayers < 2 || maxPlayers > 8)
            {
                SetMultiplayerStatus("Limit graczy musi wynosić od 2 do 8.");
                return false;
            }
            return true;
        }

        private void CreateRoom()
        {
            if (!TryGetRoomSettings(out _, out _, out _)) return;
            ShowCharacterSelection(CreateRoomAfterCharacterSelection, ShowCreateRoom);
        }

        private void CreateRoomAfterCharacterSelection()
        {
            if (!TryGetRoomSettings(out string roomName, out string password, out int maxPlayers))
            {
                ShowCreateRoom();
                return;
            }
            ShowCreateRoom();
            if (multiplayer == null)
            {
                multiplayer = ArcaneMultiplayerManager.EnsureExists();
                multiplayer.StatusChanged += SetMultiplayerStatus;
            }

            Debug.Log("ARCANE RUSH UI: CREATE AND HOST clicked.");
            SetMultiplayerStatus("Przyjęto żądanie. Przygotowywanie hosta...");
            multiplayer.CreateRoom(roomName, password, maxPlayers);
        }

        private void JoinRoom()
        {
            if (joinNameInput == null || joinNameInput.text.Trim().Length < 3 ||
                joinPasswordInput == null || joinPasswordInput.text.Length < 4)
            {
                SetMultiplayerStatus("Wpisz nazwę pokoju i hasło hosta.");
                return;
            }
            ShowCharacterSelection(JoinRoomAfterCharacterSelection, ShowJoinRoom);
        }

        private void JoinRoomAfterCharacterSelection()
        {
            ShowJoinRoom();
            if (multiplayer == null)
            {
                multiplayer = ArcaneMultiplayerManager.EnsureExists();
                multiplayer.StatusChanged += SetMultiplayerStatus;
            }
            multiplayer.JoinRoom(joinNameInput.text.Trim(), joinPasswordInput.text);
        }

        private void ShowCharacterSelection(Action startAction, Action backAction)
        {
            pendingStartAction = startAction;
            characterSelectionBackAction = backAction;
            mainPanel.SetActive(false);
            controlsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (multiplayerPanel != null) multiplayerPanel.SetActive(false);
            if (createRoomPanel != null) createRoomPanel.SetActive(false);
            if (joinRoomPanel != null) joinRoomPanel.SetActive(false);
            nicknameInput.text = PlayerPrefs.GetString(PlayerAppearance.NicknamePreferenceKey, "Player");
            characterSelectionStatus.text = string.Empty;
            selectedCharacterIndex = Mathf.Clamp(PlayerPrefs.GetInt(PlayerAppearance.CharacterPreferenceKey, selectedCharacterIndex), 0, 1);
            SelectCharacter(selectedCharacterIndex);
            characterSelectPanel.SetActive(true);
        }

        private void SelectCharacter(int index)
        {
            selectedCharacterIndex = Mathf.Clamp(index, 0, 1);
            if (selectedCharacterLabel != null)
                selectedCharacterLabel.text = selectedCharacterIndex == 1
                    ? "SELECTED: ALTERNATIVE CHARACTER"
                    : "SELECTED: MAIN CHARACTER";
            UpdateCharacterPreview();
        }

        private void ConfirmCharacterSelection()
        {
            string nickname = nicknameInput != null ? nicknameInput.text.Trim() : string.Empty;
            if (nickname.Length < 2 || nickname.Length > 16)
            {
                characterSelectionStatus.text = "Nickname must contain 2-16 characters.";
                return;
            }

            PlayerPrefs.SetInt(PlayerAppearance.CharacterPreferenceKey, selectedCharacterIndex);
            PlayerPrefs.SetString(PlayerAppearance.NicknamePreferenceKey, PlayerAppearance.SanitizeNickname(nickname));
            PlayerPrefs.Save();

            Action startAction = pendingStartAction;
            pendingStartAction = null;
            characterSelectionBackAction = null;
            characterSelectPanel.SetActive(false);
            if (startAction != null) startAction.Invoke();
        }

        private void UpdateCharacterPreview()
        {
            if (showcaseCharacter == null) return;
            foreach (Renderer renderer in showcaseCharacter.GetComponentsInChildren<Renderer>(true))
                if (renderer != null) renderer.enabled = false;

            Transform previous = showcaseCharacter.Find("Character selection preview");
            if (previous != null) Destroy(previous.gameObject);

            string resourcePath = selectedCharacterIndex == 1
                ? "Characters/AlternativeCharacter"
                : "Characters/MainCharacter";
            GameObject prefab = Resources.Load<GameObject>(resourcePath);
            if (prefab == null)
            {
                if (characterSelectionStatus != null)
                    characterSelectionStatus.text = "Character preview is unavailable; the model will be checked at build time.";
                return;
            }

            GameObject preview = Instantiate(prefab, showcaseCharacter, false);
            preview.name = "Character selection preview";
            preview.transform.localPosition = Vector3.zero;
            preview.transform.localRotation = Quaternion.identity;
            PlayerAppearance.NormalizeVisual(preview, 2.1f);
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
            text.raycastTarget = false;
        }

        private void AddButton(Transform parent, string label, Vector2 position, UnityEngine.Events.UnityAction action)
        {
            GameObject buttonObject = new GameObject("Button | " + label, typeof(RectTransform), typeof(Image), typeof(Button));
            buttonObject.transform.SetParent(parent, false);
            RectTransform rect = buttonObject.GetComponent<RectTransform>();
            rect.anchorMin = new Vector2(.5f, .5f);
            rect.anchorMax = new Vector2(.5f, .5f);
            rect.anchoredPosition = position;
            rect.sizeDelta = new Vector2(490, 72);
            Image image = buttonObject.GetComponent<Image>();
            image.sprite = buttonSprite;
            image.color = new Color(.055f, .22f, .38f, .99f);
            image.raycastTarget = true;
            Button button = buttonObject.GetComponent<Button>();
            button.interactable = true;
            button.targetGraphic = image;
            ColorBlock colors = button.colors;
            colors.normalColor = new Color(.08f, .27f, .43f);
            colors.highlightedColor = new Color(.16f, .48f, .7f);
            colors.pressedColor = new Color(.035f, .13f, .23f);
            colors.selectedColor = new Color(.16f, .48f, .7f);
            colors.fadeDuration = .08f;
            button.colors = colors;
            button.onClick.AddListener(() =>
            {
                Debug.Log("ARCANE RUSH UI: button clicked: " + label);
                action?.Invoke();
            });
            AddText(buttonObject.transform, label, 21, Vector2.zero, new Vector2(470, 68), Color.white);
        }

        private void ShowControls()
        {
            if (characterSelectPanel != null) characterSelectPanel.SetActive(false);
            mainPanel.SetActive(false);
            controlsPanel.SetActive(true);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (multiplayerPanel != null) multiplayerPanel.SetActive(false);
            if (createRoomPanel != null) createRoomPanel.SetActive(false);
            if (joinRoomPanel != null) joinRoomPanel.SetActive(false);
        }

        private void ShowSettings()
        {
            if (characterSelectPanel != null) characterSelectPanel.SetActive(false);
            mainPanel.SetActive(false);
            controlsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(true);
            if (multiplayerPanel != null) multiplayerPanel.SetActive(false);
            if (createRoomPanel != null) createRoomPanel.SetActive(false);
            if (joinRoomPanel != null) joinRoomPanel.SetActive(false);
        }

        private void ShowMainPanel()
        {
            GameSettings.Save();
            if (characterSelectPanel != null) characterSelectPanel.SetActive(false);
            pendingStartAction = null;
            characterSelectionBackAction = null;
            controlsPanel.SetActive(false);
            if (settingsPanel != null) settingsPanel.SetActive(false);
            if (multiplayerPanel != null) multiplayerPanel.SetActive(false);
            if (createRoomPanel != null) createRoomPanel.SetActive(false);
            if (joinRoomPanel != null) joinRoomPanel.SetActive(false);
            mainPanel.SetActive(true);
        }

        private void OnDestroy()
        {
            if (multiplayer != null) multiplayer.StatusChanged -= SetMultiplayerStatus;
        }

        private void Play()
        {
            ShowCharacterSelection(LoadSingleplayer, ShowMainPanel);
        }

        private void LoadSingleplayer()
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene("PrototypeArena");
        }

        private static void Quit() => Application.Quit();
    }
}
