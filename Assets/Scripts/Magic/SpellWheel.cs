using UnityEngine;

namespace ArcaneRush
{
    [RequireComponent(typeof(SpellCaster))]
    public sealed class SpellWheel : MonoBehaviour
    {
        private static readonly SpellElement[] Elements =
        {
            SpellElement.Fire, SpellElement.Frost, SpellElement.Lightning, SpellElement.Wind, SpellElement.Stone
        };

        private SpellCaster caster;
        private int selectedIndex;
        private bool isOpen;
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
            if (Time.timeScale <= 0f) return;
            if (Input.GetKeyDown(KeyCode.Q)) isOpen = true;

            if (isOpen)
            {
                float scroll = Input.mouseScrollDelta.y;
                if (scroll > 0f) Select(selectedIndex - 1);
                if (scroll < 0f) Select(selectedIndex + 1);
                if (Input.GetKeyUp(KeyCode.Q)) isOpen = false;
                return;
            }

            if (Input.GetKeyDown(KeyCode.Alpha1)) Select(0);
            if (Input.GetKeyDown(KeyCode.Alpha2)) Select(1);
            if (Input.GetKeyDown(KeyCode.Alpha3)) Select(2);
            if (Input.GetKeyDown(KeyCode.Alpha4)) Select(3);
            if (Input.GetKeyDown(KeyCode.Alpha5)) Select(4);
            if (Input.GetKeyDown(KeyCode.B)) caster.Blink();
        }

        private void Select(int index)
        {
            selectedIndex = (index + Elements.Length) % Elements.Length;
            caster.SetSelectedElement(Elements[selectedIndex]);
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
                GUI.Label(new Rect(cx - 190f, cy - 165f, 380f, 38f), "CHOOSE YOUR GAUNTLET", titleStyle);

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

                GUI.Label(new Rect(cx - 195f, cy + 112f, 390f, 24f), "LMB  PRIMARY SPELL     RMB  SECONDARY SPELL", hintStyle);
                GUI.Label(new Rect(cx - 195f, cy + 139f, 390f, 24f), "1-5 or mouse wheel to change gauntlet  •  Release Q to close", hintStyle);
                return;
            }

            if (crosshairTexture != null)
                GUI.DrawTexture(new Rect(Screen.width * .5f - 10f, Screen.height * .5f - 10f, 20f, 20f), crosshairTexture, ScaleMode.ScaleToFit, true);
            GUI.Label(new Rect(24f, Screen.height - 72f, 380f, 24f),
                "GAUNTLET  " + caster.SelectedElement.ToString().ToUpperInvariant(), itemStyle);
            GUI.Label(new Rect(24f, Screen.height - 45f, 480f, 22f),
                "LMB  PRIMARY     RMB  SECONDARY     Q  GAUNTLET     B  BLINK", hintStyle);
        }
    }
}
