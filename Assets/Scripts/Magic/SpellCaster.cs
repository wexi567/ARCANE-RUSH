using UnityEngine;

namespace ArcaneRush
{
    public enum SpellType { Fireball, StoneWall, Tornado, Lightning, IceShard, IceFloor, WindBlast, Blink }

    public sealed class SpellCaster : MonoBehaviour
    {
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform castPoint;
        [SerializeField] private float castCooldown = 0.22f;
        [SerializeField] private float projectileSpeed = 24f;
        [SerializeField] private float blinkDistance = 8f;
        private float cooldownTimer;

        private void Awake()
        {
            if (aimCamera == null) aimCamera = Camera.main;
            if (castPoint == null) castPoint = transform;
        }

        private void Update() { if (cooldownTimer > 0f) cooldownTimer -= Time.deltaTime; }

        public bool Cast(SpellType spell)
        {
            if (cooldownTimer > 0f) return false;
            cooldownTimer = castCooldown;
            if (aimCamera == null) aimCamera = Camera.main;
            Vector3 origin = castPoint != null ? castPoint.position : transform.position + Vector3.up;
            Vector3 direction = aimCamera != null ? aimCamera.transform.forward : transform.forward;
            Vector3 point = origin + direction * 12f;
            if (Physics.Raycast(origin, direction, out RaycastHit hit, 60f)) point = hit.point;

            switch (spell)
            {
                case SpellType.Fireball: SpawnProjectile(origin, direction, 18f, new Color(1f, 0.28f, 0.05f), 1.2f); break;
                case SpellType.IceShard: SpawnProjectile(origin, direction, 22f, new Color(0.35f, 0.8f, 1f), 0.8f); break;
                case SpellType.StoneWall: SpawnBlock(point, new Vector3(5f, 3f, 0.8f), new Color(0.38f, 0.39f, 0.42f)); break;
                case SpellType.Tornado: SpawnZone(point, new Vector3(2f, 4f, 2f), new Color(0.55f, 0.8f, 0.9f), 3f); break;
                case SpellType.Lightning: DamageInRadius(point, 3f, 35f); break;
                case SpellType.IceFloor: SpawnBlock(point, new Vector3(5f, 0.12f, 5f), new Color(0.45f, 0.85f, 1f)); break;
                case SpellType.WindBlast: PushInRadius(point, 5f, 18f); break;
                case SpellType.Blink:
                    Vector3 destination = transform.position + direction.normalized * blinkDistance;
                    if (Physics.Raycast(destination + Vector3.up * 4f, Vector3.down, out RaycastHit ground, 8f)) destination.y = ground.point.y + 0.1f;
                    transform.position = destination;
                    break;
            }
            return true;
        }

        private void SpawnProjectile(Vector3 origin, Vector3 direction, float damage, Color color, float scale)
        {
            GameObject projectile = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            projectile.name = "Magic Projectile";
            projectile.transform.position = origin + direction * 1.2f;
            projectile.transform.localScale = Vector3.one * scale;
            projectile.GetComponent<Renderer>().material.color = color;
            SphereCollider collider = projectile.GetComponent<SphereCollider>();
            collider.isTrigger = true;
            Rigidbody body = projectile.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = direction.normalized * projectileSpeed;
            MagicProjectile hitLogic = projectile.AddComponent<MagicProjectile>();
            hitLogic.Initialize(damage, 5f);
        }

        private static void SpawnBlock(Vector3 point, Vector3 size, Color color)
        {
            GameObject block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Temporary Spell Construct";
            block.transform.position = point + Vector3.up * (size.y * 0.5f);
            block.transform.localScale = size;
            block.GetComponent<Renderer>().material.color = color;
            Destroy(block, 8f);
        }

        private static void SpawnZone(Vector3 point, Vector3 size, Color color, float duration)
        {
            GameObject zone = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            zone.name = "Tornado Zone";
            zone.transform.position = point + Vector3.up * (size.y * 0.5f);
            zone.transform.localScale = new Vector3(size.x, size.y * 0.5f, size.z);
            zone.GetComponent<Renderer>().material.color = color;
            Destroy(zone, duration);
        }

        private static void DamageInRadius(Vector3 point, float radius, float damage)
        {
            foreach (Collider col in Physics.OverlapSphere(point, radius))
                if (col.TryGetComponent(out TrainingDummy dummy)) dummy.ApplyDamage(damage, (col.transform.position - point).normalized * 5f);
        }

        private static void PushInRadius(Vector3 point, float radius, float force)
        {
            foreach (Collider col in Physics.OverlapSphere(point, radius))
                if (col.attachedRigidbody != null) col.attachedRigidbody.AddExplosionForce(force, point, radius, 1f, ForceMode.Impulse);
        }
    }

    public sealed class MagicProjectile : MonoBehaviour
    {
        private float damage;
        private float lifetime;
        public void Initialize(float amount, float seconds) { damage = amount; lifetime = seconds; }
        private void Update() { lifetime -= Time.deltaTime; if (lifetime <= 0f) Destroy(gameObject); }
        private void OnTriggerEnter(Collider other)
        {
            if (other.TryGetComponent(out TrainingDummy dummy)) dummy.ApplyDamage(damage, GetComponent<Rigidbody>().linearVelocity.normalized * 4f);
            if (!other.isTrigger) Destroy(gameObject);
        }
    }
}
