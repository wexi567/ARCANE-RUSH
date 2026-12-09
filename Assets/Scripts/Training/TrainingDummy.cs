using UnityEngine;

namespace ArcaneRush
{
    public sealed class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private bool infiniteHealth;
        private float health;
        private Renderer bodyRenderer;
        private Color baseColor;
        private float flashTimer;

        private void Awake()
        {
            health = maxHealth;
            bodyRenderer = GetComponentInChildren<Renderer>();
            if (bodyRenderer != null) baseColor = bodyRenderer.material.color;
        }

        private void Update()
        {
            if (flashTimer > 0f)
            {
                flashTimer -= Time.deltaTime;
                if (flashTimer <= 0f && bodyRenderer != null) bodyRenderer.material.color = baseColor;
            }
        }

        public void ApplyDamage(float amount, Vector3 impulse)
        {
            if (!infiniteHealth) health = Mathf.Max(0f, health - amount);
            if (bodyRenderer != null) bodyRenderer.material.color = Color.red;
            flashTimer = 0.12f;
            if (health <= 0f) ResetDummy();
        }

        public void ResetDummy()
        {
            health = maxHealth;
            transform.rotation = Quaternion.identity;
            if (bodyRenderer != null) bodyRenderer.material.color = baseColor;
        }

        private void OnGUI()
        {
            if (Camera.main == null) return;
            Vector3 screen = Camera.main.WorldToScreenPoint(transform.position + Vector3.up * 2.4f);
            if (screen.z <= 0f) return;
            Rect rect = new Rect(screen.x - 45f, Screen.height - screen.y, 90f, 20f);
            GUI.Label(rect, infiniteHealth ? "TRAINING DUMMY  ∞" : $"DUMMY  {health:0}/{maxHealth:0}");
        }
    }
}
