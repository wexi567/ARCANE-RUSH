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
                case SpellType.Lightning: SpawnLightning(origin, point); DamageInRadius(point, 3f, 35f); break;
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
            Renderer projectileRenderer = projectile.GetComponent<Renderer>();
            projectileRenderer.sharedMaterial = MagicMaterial(color, 2.8f);
            TrailRenderer trail = projectile.AddComponent<TrailRenderer>();
            trail.time = 0.22f;
            trail.startWidth = scale * 0.55f;
            trail.endWidth = 0.015f;
            trail.material = MagicMaterial(color, 2f);
            trail.startColor = color;
            trail.endColor = new Color(color.r, color.g, color.b, 0f);
            Light glow = projectile.AddComponent<Light>();
            glow.color = color;
            glow.intensity = 2.2f;
            glow.range = 5f;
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
            block.GetComponent<Renderer>().sharedMaterial = MagicMaterial(color, 1.1f);
            Destroy(block, 8f);
        }

        private static void SpawnZone(Vector3 point, Vector3 size, Color color, float duration)
        {
            GameObject root = new GameObject("Arcane Vortex");
            root.transform.position = point;
            for (int i = 0; i < 5; i++)
            {
                GameObject ring = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                ring.name = "Vortex energy ring";
                ring.transform.SetParent(root.transform, false);
                ring.transform.localPosition = Vector3.up * (0.45f + i * 0.62f);
                ring.transform.localScale = new Vector3(size.x * (1f + i * 0.12f), 0.035f, size.z * (1f + i * 0.12f));
                ring.GetComponent<Renderer>().sharedMaterial = MagicMaterial(color, 2f);
                Object.Destroy(ring.GetComponent<Collider>());
            }
            GameObject core = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            core.name = "Vortex core";
            core.transform.SetParent(root.transform, false);
            core.transform.localPosition = Vector3.up * (size.y * 0.5f);
            core.transform.localScale = new Vector3(size.x * 0.35f, size.y * 0.5f, size.z * 0.35f);
            core.GetComponent<Renderer>().sharedMaterial = MagicMaterial(new Color(0.08f, 0.25f, 0.42f), 1.3f);
            Object.Destroy(core.GetComponent<Collider>());
            root.AddComponent<MagicVortexMotion>();
            Destroy(root, duration);
        }

        private static void SpawnLightning(Vector3 origin, Vector3 point)
        {
            GameObject bolt = new GameObject("Lightning strike");
            LineRenderer line = bolt.AddComponent<LineRenderer>();
            line.positionCount = 7;
            line.startWidth = 0.16f;
            line.endWidth = 0.035f;
            line.material = MagicMaterial(new Color(0.35f, 0.82f, 1f), 4f);
            line.startColor = Color.white;
            line.endColor = new Color(0.2f, 0.65f, 1f, 0.1f);
            for (int i = 0; i < 7; i++)
            {
                float t = i / 6f;
                Vector3 p = Vector3.Lerp(origin, point, t);
                if (i > 0 && i < 6) p += new Vector3(Random.Range(-0.65f, 0.65f), Random.Range(-0.25f, 0.25f), Random.Range(-0.65f, 0.65f));
                line.SetPosition(i, p);
            }
            GameObject flash = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            flash.name = "Lightning impact flash";
            flash.transform.position = point;
            flash.transform.localScale = Vector3.one * 1.1f;
            flash.GetComponent<Renderer>().sharedMaterial = MagicMaterial(new Color(0.35f, 0.82f, 1f), 4f);
            Object.Destroy(flash.GetComponent<Collider>());
            Light light = flash.AddComponent<Light>();
            light.color = new Color(0.25f, 0.7f, 1f);
            light.intensity = 4f;
            light.range = 8f;
            Destroy(bolt, 0.18f);
            Destroy(flash, 0.22f);
        }

        private static Material MagicMaterial(Color color, float intensity)
        {
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            Material material = new Material(shader);
            material.color = color;
            material.EnableKeyword("_EMISSION");
            if (material.HasProperty("_EmissionColor")) material.SetColor("_EmissionColor", color * intensity);
            return material;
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

    public sealed class MagicVortexMotion : MonoBehaviour
    {
        private void Update()
        {
            transform.Rotate(Vector3.up, 110f * Time.deltaTime, Space.World);
            for (int i = 0; i < transform.childCount; i++)
            {
                Transform ring = transform.GetChild(i);
                ring.Rotate(Vector3.up, (i % 2 == 0 ? 1f : -1f) * (180f + i * 35f) * Time.deltaTime, Space.Self);
            }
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
