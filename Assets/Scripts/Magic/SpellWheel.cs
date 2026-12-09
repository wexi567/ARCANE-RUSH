using UnityEngine;

namespace ArcaneRush
{
    [RequireComponent(typeof(SpellCaster))]
    public sealed class SpellWheel : MonoBehaviour
    {
        private static readonly SpellType[] Spells = (SpellType[])System.Enum.GetValues(typeof(SpellType));
        private SpellCaster caster;
        private int selectedIndex;
        private bool isOpen;
        private GUIStyle titleStyle;
        private GUIStyle itemStyle;

        private void Awake() { caster = GetComponent<SpellCaster>(); }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.Q)) isOpen = true;
            if (isOpen)
            {
                float scroll = Input.mouseScrollDelta.y;
                if (scroll > 0f) selectedIndex = (selectedIndex - 1 + Spells.Length) % Spells.Length;
                if (scroll < 0f) selectedIndex = (selectedIndex + 1) % Spells.Length;
                if (Input.GetKeyUp(KeyCode.Q))
                {
                    caster.Cast(Spells[selectedIndex]);
                    isOpen = false;
                }
            }
        }

        private void OnGUI()
        {
            if (!isOpen) return;
            if (titleStyle == null)
            {
                titleStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 22, fontStyle = FontStyle.Bold, normal = { textColor = Color.white } };
                itemStyle = new GUIStyle(GUI.skin.label) { alignment = TextAnchor.MiddleCenter, fontSize = 16, normal = { textColor = Color.white } };
            }
            float centerX = Screen.width * 0.5f;
            float centerY = Screen.height * 0.5f;
            GUI.Box(new Rect(centerX - 175f, centerY - 150f, 350f, 300f), "SPELL WHEEL");
            GUI.Label(new Rect(centerX - 150f, centerY - 125f, 300f, 35f), Spells[selectedIndex].ToString(), titleStyle);
            for (int i = 0; i < Spells.Length; i++)
            {
                float angle = (i / (float)Spells.Length) * Mathf.PI * 2f - Mathf.PI * 0.5f;
                float x = centerX + Mathf.Cos(angle) * 112f - 55f;
                float y = centerY + Mathf.Sin(angle) * 92f - 12f;
                if (i == selectedIndex) GUI.Box(new Rect(x - 5f, y - 3f, 120f, 28f), "");
                GUI.Label(new Rect(x, y, 110f, 22f), Spells[i].ToString(), itemStyle);
            }
            GUI.Label(new Rect(centerX - 160f, centerY + 120f, 320f, 24f), "Mouse wheel: select  |  Release Q: cast", itemStyle);
        }
    }
}
