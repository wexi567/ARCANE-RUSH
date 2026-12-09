using UnityEngine;

namespace ArcaneRush
{
    [RequireComponent(typeof(Rigidbody))]
    public sealed class TrainingDummy : MonoBehaviour
    {
        [SerializeField] private float maxHealth = 100f;
        [SerializeField] private bool infiniteHealth;
        private float health;
        private Renderer bodyRenderer;
        private Rigidbody body;
        private Color baseColor;
        private Vector3 spawnPosition;
        private Quaternion spawnRotation;
        private float flashTimer;

        private void Awake()
        {
            health = maxHealth;
            spawnPosition = transform.position;
            spawnRotation = transform.rotation;
            body = GetComponent<Rigidbody>();
            body.mass = 2f;
            body.constraints = RigidbodyConstraints.FreezeRotation;
            body.interpolation = RigidbodyInterpolation.Interpolate;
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
            if (body != null) body.AddForce(impulse, ForceMode.Impulse);
            if (health <= 0f) ResetDummy();
        }

        public void ResetDummy()
        {
            health = maxHealth;
            if (body != null)
            {
                body.linearVelocity = Vector3.zero;
                body.angularVelocity = Vector3.zero;
                body.position = spawnPosition;
                body.rotation = spawnRotation;
            }
            else transform.SetPositionAndRotation(spawnPosition, spawnRotation);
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
