using UnityEngine;

namespace ArcaneRush
{
    public sealed class AimReticleUI : MonoBehaviour
    {
        [SerializeField] private float lineLength = 8f;
        [SerializeField] private float centerGap = 5f;
        [SerializeField] private float thickness = 2f;
        [SerializeField] private Color reticleColor = new Color(.92f, .97f, 1f, .96f);

        private void OnGUI()
        {
            if (Time.timeScale <= 0f || Cursor.lockState != CursorLockMode.Locked) return;

            float x = Screen.width * .5f;
            float y = Screen.height * .5f;
            DrawSegment(new Rect(x - lineLength - centerGap, y - thickness * .5f, lineLength, thickness));
            DrawSegment(new Rect(x + centerGap, y - thickness * .5f, lineLength, thickness));
            DrawSegment(new Rect(x - thickness * .5f, y - lineLength - centerGap, thickness, lineLength));
            DrawSegment(new Rect(x - thickness * .5f, y + centerGap, thickness, lineLength));
            DrawSegment(new Rect(x - 1f, y - 1f, 2f, 2f));
        }

        private void DrawSegment(Rect rect)
        {
            Color previous = GUI.color;
            GUI.color = new Color(.015f, .025f, .045f, .9f);
            GUI.DrawTexture(new Rect(rect.x - 1f, rect.y - 1f, rect.width + 2f, rect.height + 2f), Texture2D.whiteTexture);
            GUI.color = reticleColor;
            GUI.DrawTexture(rect, Texture2D.whiteTexture);
            GUI.color = previous;
        }
    }
}