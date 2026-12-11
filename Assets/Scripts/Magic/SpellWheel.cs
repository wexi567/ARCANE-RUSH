using UnityEngine;

namespace ArcaneRush
{
    [RequireComponent(typeof(SpellCaster))]
    public sealed class SpellWheel : MonoBehaviour
    {
        private static readonly SpellElement[] Elements =
        {
            SpellElement.Fire, SpellElement.Frost, SpellElement.Lightning, SpellElement.Wind, SpellElement.Stone, SpellElement.Toxic
        };

        private SpellCaster caster;
        private int selectedIndex;
        private bool isOpen;
        private bool editingSecondary;
        private Texture2D panelTexture;
        private Texture2D buttonTexture;
        private Texture2D crosshairTexture;
        private Texture2D[] elementIcons;
        private GUIStyle titleStyle;
        private GUIStyle itemStyle;
        private GUIStyle hintStyle;

        private void Awake()
        {
            caster = GetComponent<SpellCaster>();
            selectedIndex = (int)caster.SelectedElement;
        }

        public void ConfigureUiAssets(Texture2D panel, Texture2D button, Texture2D[] icons, Texture2D crosshair)
        {
            panelTexture = panel;
            buttonTexture = button;
            elementIcons = icons;
            crosshairTexture = crosshair;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || PauseMenu.GameplayInputBlocked) return;
            if (Input.GetKeyDown(GameKeyBindings.Get(GameAction.SpellWheel)))
            {
                isOpen = true;
                editingSecondary = Input.GetKey(KeyCode.LeftAlt);
                selectedIndex = (int)(editingSecondary ? caster.SecondaryElement : caster.SelectedElement);
            }

            if (isOpen)
            {
                bool wantsSecondary = Input.GetKey(KeyCode.LeftAlt);
                if (wantsSecondary != editingSecondary)
                {
                    editingSecondary = wantsSecondary;
                    selectedIndex = (int)(editingSecondary ? caster.SecondaryElement : caster.SelectedElement);
                }
                float scroll = Input.mouseScrollDelta.y;
                if (scroll > 0f) Select(selectedIndex - 1, editingSecondary);
                if (scroll < 0f) Select(selectedIndex + 1, editingSecondary);
                if (Input.GetKeyUp(GameKeyBindings.Get(GameAction.SpellWheel))) isOpen = false;
                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) Select(0, false);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Select(1, false);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Select(2, false);
            if (Input.GetKeyDown(KeyCode.Alpha4)) Select(3, false);
            if (Input.GetKeyDown(KeyCode.Alpha5)) Select(4, false);
            if (Input.GetKeyDown(KeyCode.Alpha6)) Select(5, false);
            if (Input.GetKeyDown(KeyCode.F1)) Select(0, true);
            if (Input.GetKeyDown(KeyCode.F2)) Select(1, true);
            if (Input.GetKeyDown(KeyCode.F3)) Select(2, true);
            if (Input.GetKeyDown(KeyCode.F4)) Select(3, true);
            if (Input.GetKeyDown(KeyCode.F5)) Select(4, true);
            if (Input.GetKeyDown(KeyCode.F6)) Select(5, true);
            if (Input.GetKeyDown(GameKeyBindings.Get(GameAction.Blink))) caster.Blink();
        }

        private void Select(int index, bool secondary)
        {
            selectedIndex = (index + Elements.Length) % Elements.Length;
            if (secondary) caster.SetSecondaryElement(Elements[selectedIndex]);
            else caster.SetSelectedElement(Elements[selectedIndex]);
        }

        private void EnsureStyles()
        {
            if (titleStyle != null) return;
            titleStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 23,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            itemStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 17,
                fontStyle = FontStyle.Bold,
                normal = { textColor = Color.white }
            };
            hintStyle = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 13,
                normal = { textColor = new Color(.72f, .84f, .96f) }
            };
        }

        private static string CooldownLabel(float remaining) => remaining <= 0f ? "READY" : remaining.ToString("0.0") + "s";

        private void OnGUI()
        {
            EnsureStyles();
            if (isOpen)
            {
                float cx = Screen.width * .5f;
                float cy = Screen.height * .5f;
                Rect panel = new Rect(cx - 220f, cy - 190f, 440f, 380f);
                if (panelTexture != null) GUI.DrawTexture(panel, panelTexture, ScaleMode.StretchToFill);
                else GUI.Box(panel, string.Empty);
                GUI.Label(new Rect(cx - 190f, cy - 165f, 380f, 38f), editingSecondary ? "CHOOSE SECONDARY GAUNTLET" : "CHOOSE PRIMARY GAUNTLET", titleStyle);

                for (int i = 0; i < Elements.Length; i++)
                {
                    float angle = (i / (float)Elements.Length) * Mathf.PI * 2f - Mathf.PI * .5f;
                    float x = cx + Mathf.Cos(angle) * 125f;
                    float y = cy + Mathf.Sin(angle) * 95f;
                    Rect item = new Rect(x - 68f, y - 38f, 136f, 82f);
                    if (i == selectedIndex)
                    {
                        if (buttonTexture != null) GUI.DrawTexture(item, buttonTexture, ScaleMode.StretchToFill);
                        else GUI.Box(item, string.Empty);
                    }
                    if (elementIcons != null && i < elementIcons.Length && elementIcons[i] != null)
                        GUI.DrawTexture(new Rect(x - 23f, y - 34f, 46f, 46f), elementIcons[i], ScaleMode.ScaleToFit, true);
                    GUI.Label(new Rect(x - 65f, y + 11f, 130f, 24f), Elements[i].ToString().ToUpperInvariant(), itemStyle);
                }

                GUI.Label(new Rect(cx - 195f, cy + 112f, 390f, 24f),
                    GameKeyBindings.Get(GameAction.PrimarySpell) + "  PRIMARY SPELL     " +
                    GameKeyBindings.Get(GameAction.SecondarySpell) + "  SECONDARY SPELL", hintStyle);
                GUI.Label(new Rect(cx - 195f, cy + 139f, 390f, 24f), "Hold ALT + "+ GameKeyBindings.Get(GameAction.SpellWheel) +" for secondary  •  Release to close", hintStyle);
                return;
            }

            if (crosshairTexture != null)
                GUI.DrawTexture(new Rect(Screen.width * .5f - 10f, Screen.height * .5f - 10f, 20f, 20f), crosshairTexture, ScaleMode.ScaleToFit, true);
            if (!string.IsNullOrEmpty(caster.ActiveReactionLabel))
                GUI.Label(new Rect(Screen.width * .5f - 260f, Screen.height * .22f, 520f, 48f), caster.ActiveReactionLabel, titleStyle);
            GUI.Label(new Rect(24f, Screen.height - 88f, 520f, 24f),
                GameKeyBindings.Get(GameAction.PrimarySpell) + "  " + caster.SelectedElement.ToString().ToUpperInvariant() + "     " + CooldownLabel(caster.PrimaryCooldownRemaining), itemStyle);
            GUI.Label(new Rect(24f, Screen.height - 60f, 520f, 24f),
                GameKeyBindings.Get(GameAction.SecondarySpell) + "  " + caster.SecondaryElement.ToString().ToUpperInvariant() + "     " + CooldownLabel(caster.SecondaryCooldownRemaining), itemStyle);
            GUI.Label(new Rect(24f, Screen.height - 32f, 540f, 22f),
                GameKeyBindings.Get(GameAction.SpellWheel) + "  PRIMARY GAUNTLET  •  ALT+" + GameKeyBindings.Get(GameAction.SpellWheel) + "  SECONDARY  •  " + GameKeyBindings.Get(GameAction.Blink) + "  BLINK", hintStyle);
        }
    }
}
