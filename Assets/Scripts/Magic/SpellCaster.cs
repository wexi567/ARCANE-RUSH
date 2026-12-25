using UnityEngine;
using System.Collections;
using System.Collections.Generic;

namespace ArcaneRush
{
    public enum SpellElement { Fire, Frost, Lightning, Wind, Stone, Toxic }

    public sealed class SpellCaster : MonoBehaviour
    {
        [Header("Ready-made spell models")]
        [SerializeField] private GameObject[] projectileModels = new GameObject[6];
        [SerializeField] private GameObject toxicCloudModel;
        [SerializeField] private GameObject stoneWallModel;
        [Header("Ready-made particle textures")]
        [SerializeField] private Texture2D[] particleTextures = new Texture2D[8];
        [Header("Combat")]
        [SerializeField] private Camera aimCamera;
        [SerializeField] private Transform castPoint;
        [SerializeField] private float projectileSpeed = 25f;
        [SerializeField] private float primaryCooldown = 0.42f;
        [SerializeField] private float secondaryCooldown = 2.2f;
        [SerializeField] private float blinkDistance = 8f;

        private float primaryTimer;
        private float secondaryTimer;
        private float reactionTimer;
        public string ActiveReactionLabel { get; private set; } = string.Empty;
        private static readonly Dictionary<int, Material> ParticleMaterialCache = new Dictionary<int, Material>();
        public SpellElement SelectedElement { get; private set; } = SpellElement.Fire;
        public SpellElement SecondaryElement { get; private set; } = SpellElement.Fire;
        public float PrimaryCooldownRemaining => Mathf.Max(0f, primaryTimer);
        public float SecondaryCooldownRemaining => Mathf.Max(0f, secondaryTimer);

        private static readonly Color[] ElementColors =
        {
            new Color(1f, .29f, .055f),
            new Color(.25f, .78f, 1f),
            new Color(.48f, .68f, 1f),
            new Color(.72f, .9f, 1f),
            new Color(.82f, .65f, .4f),
            new Color(.22f, .92f, .28f)
        };

        public void ConfigureReadyAssets(GameObject[] models, GameObject wall, Texture2D[] textures, GameObject toxicCloud)
        {
            projectileModels = models;
            stoneWallModel = wall;
            particleTextures = textures;
            toxicCloudModel = toxicCloud;
        }

        public void SetSelectedElement(SpellElement element) => SelectedElement = element;
        public void SetSecondaryElement(SpellElement element) => SecondaryElement = element;

        public void ConfigureAim(Camera camera, Transform point)
        {
            aimCamera = camera;
            castPoint = point;
        }

        private void Awake()
        {
            if (aimCamera == null) aimCamera = Camera.main;
            if (castPoint == null) castPoint = transform;
        }

        private void Update()
        {
            if (Time.timeScale <= 0f || PauseMenu.GameplayInputBlocked) return;
            if (primaryTimer > 0f) primaryTimer -= Time.deltaTime;
            if (secondaryTimer > 0f) secondaryTimer -= Time.deltaTime;
            if (reactionTimer > 0f) reactionTimer -= Time.deltaTime;
            else ActiveReactionLabel = string.Empty;
            if (Input.GetKey(GameKeyBindings.Get(GameAction.SpellWheel))) return;

            KeyCode primaryKey = GameKeyBindings.Get(GameAction.PrimarySpell);
            KeyCode secondaryKey = GameKeyBindings.Get(GameAction.SecondarySpell);
            bool primaryPressed = primaryKey == KeyCode.Mouse0 ? Input.GetMouseButtonDown(0) : Input.GetKeyDown(primaryKey);
            bool secondaryPressed = secondaryKey == KeyCode.Mouse1 ? Input.GetMouseButtonDown(1) : Input.GetKeyDown(secondaryKey);
            if (primaryPressed) CastPrimary();
            if (secondaryPressed) CastSecondary();
        }

        public bool CastPrimary()
        {
            if (primaryTimer > 0f) return false;
            primaryTimer = primaryCooldown;
            PlayCastAnimation();

            Vector3 origin = GetCastOrigin();
            Vector3 direction = GetAimDirection();
            SpellElement element = SelectedElement;
            GameObject model = GetProjectileModel(element);
            Texture2D texture = GetTexture(element);
            float damage = element == SpellElement.Stone ? 34f : element == SpellElement.Toxic ? 18f : 24f;
            float speed = element == SpellElement.Stone ? 18f : element == SpellElement.Toxic ? 17f : projectileSpeed;
            NetworkCombatRelay networkCombat = GetComponent<NetworkCombatRelay>();
            if (networkCombat != null && networkCombat.IsSpawned)
                networkCombat.RequestPrimary(origin, direction, element, damage, speed);
            else if (element == SpellElement.Fire)
            {
                Vector3 point = origin + direction * 11f;
                if (Physics.Raycast(origin, direction, out RaycastHit hit, 42f)) point = hit.point;
                SpawnTornadoField(point, direction, 3.8f, 20f, 4.5f);
            }
            else
                SpawnProjectile(model, texture, origin, direction, damage, speed, ElementColors[(int)element], element == SpellElement.Toxic ? .14f : .48f, element);
            return true;
        }

        public bool CastSecondary()
        {
            if (secondaryTimer > 0f) return false;
            secondaryTimer = secondaryCooldown;
            PlayCastAnimation();

            SpellElement element = SpellElement.Fire;
            Vector3 origin = GetCastOrigin();
            Vector3 direction = GetAimDirection();
            Vector3 point = origin + direction * 11f;
            if (Physics.Raycast(origin, direction, out RaycastHit hit, 42f)) point = hit.point;

            NetworkCombatRelay networkCombat = GetComponent<NetworkCombatRelay>();
            if (networkCombat != null && networkCombat.IsSpawned)
            {
                networkCombat.RequestSecondary(origin, direction, element);
                return true;
            }

            switch (element)
            {
                case SpellElement.Fire:
                    SpawnTornadoField(point, direction, 4.4f, 22f, 5f);
                    break;
                case SpellElement.Frost:
                    SpawnField(point, element, 4.6f, 10f, 4f, GetTexture(element));
                    break;
                case SpellElement.Lightning:
                    SpawnField(point, element, 3.6f, 22f, 1.5f, GetTexture(element));
                    break;
                case SpellElement.Wind:
                    SpawnField(point, element, 5.2f, 8f, 3.4f, GetTexture(element));
                    break;
                case SpellElement.Stone:
                    SpawnStoneWall(point, direction);
                    break;
                case SpellElement.Toxic:
                    SpawnToxicField(point, 5.2f, 18f, 5.2f);
                    break;
            }
            return true;
        }

        public void Blink()
        {
            Vector3 destination = transform.position + GetAimDirection() * blinkDistance;
            if (Physics.Raycast(destination + Vector3.up * 4f, Vector3.down, out RaycastHit ground, 9f))
                destination.y = ground.point.y;
            CharacterController controller = GetComponent<CharacterController>();
            if (controller != null) controller.enabled = false;
            transform.position = destination;
            if (controller != null) controller.enabled = true;
            SpawnParticleBurst(transform.position, GetTexture(SpellElement.Wind), ElementColors[(int)SpellElement.Wind], 22, .45f);
        }

        public void SpawnNetworkProjectileVisual(Vector3 origin, Vector3 direction, SpellElement element, float speed)
        {
            GameObject root = new GameObject("Network spell visual | " + element);
            root.transform.SetPositionAndRotation(origin + direction * 1.1f, Quaternion.LookRotation(direction));
            GameObject model = GetProjectileModel(element);
            if (element == SpellElement.Fire)
                CreateTornadoVisual(root.transform, direction, 5f);
            else if (model != null)
            {
                GameObject visual = Instantiate(model, root.transform, false);
                visual.name = "Imported replicated spell mesh";
                if (element == SpellElement.Toxic) PlayerAppearance.EnsureImportedMaterialColors(visual);
                visual.transform.localScale = Vector3.one * (element == SpellElement.Toxic ? .14f : .48f);
                if (element == SpellElement.Toxic) ApplyToxicTint(visual);
            }
            Texture2D texture = GetTexture(element);
            if (element != SpellElement.Fire && texture != null) CreateParticleEmitter(root.transform, texture, ElementColors[(int)element], true, 42f, .28f, .42f);
            root.AddComponent<NetworkSpellVisual>().Initialize(direction, speed, 5f);
        }

        public void SpawnNetworkFieldVisual(Vector3 point, SpellElement element, float radius, float duration)
        {
            GameObject field = new GameObject("Network elemental field visual | " + element);
            field.transform.position = point + Vector3.up * .15f;
            if (element == SpellElement.Fire)
            {
                CreateTornadoVisual(field.transform, transform.forward, duration);
                Destroy(field, duration);
                return;
            }
            if (element == SpellElement.Toxic) CreateToxicCloudVisual(field.transform, radius);
            Texture2D texture = GetTexture(element);
            if (texture != null) CreateParticleEmitter(field.transform, texture, ElementColors[(int)element], true, 18f, .9f, radius * .55f);
            Texture2D secondary = particleTextures != null && particleTextures.Length > 6 ? particleTextures[6] : texture;
            if (secondary != null) CreateParticleEmitter(field.transform, secondary, ElementColors[(int)element], true, 8f, 1.2f, radius * .75f);
            Destroy(field, duration);
        }

        public void SpawnNetworkImpactVisual(Vector3 point, SpellElement element)
        {
            if (element == SpellElement.Fire) SpawnFireballImpact(point);
            else if (element == SpellElement.Toxic) SpawnToxicImpactCloud(point);
            else SpawnParticleBurst(point, GetTexture(element), ElementColors[(int)element], 32, .8f);
        }

        private Vector3 GetCastOrigin()
        {
            if (castPoint != null) return castPoint.position + Vector3.up * 1.1f + transform.forward * .45f;
            return transform.position + Vector3.up * 1.45f + transform.forward * .65f;
        }

        private Vector3 GetAimDirection()
        {
            if (aimCamera == null) aimCamera = Camera.main;
            return aimCamera != null ? aimCamera.transform.forward.normalized : transform.forward;
        }

        private GameObject GetProjectileModel(SpellElement element)
        {
            int index = (int)element;
            return projectileModels != null && index < projectileModels.Length ? projectileModels[index] : null;
        }

        private Texture2D GetTexture(SpellElement element)
        {
            int index = (int)element;
            return particleTextures != null && index < particleTextures.Length ? particleTextures[index] : null;
        }

        private void SpawnProjectile(GameObject model, Texture2D texture, Vector3 origin, Vector3 direction, float damage, float speed, Color tint, float scale, SpellElement element)
        {
            GameObject root = new GameObject("Spell projectile | " + element);
            root.transform.SetPositionAndRotation(origin + direction * 1.1f, Quaternion.LookRotation(direction));
            SphereCollider hitbox = root.AddComponent<SphereCollider>();
            hitbox.isTrigger = true;
            hitbox.radius = element == SpellElement.Fire ? .78f : element == SpellElement.Toxic ? .22f : .62f;
            Rigidbody body = root.AddComponent<Rigidbody>();
            body.useGravity = false;
            body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            body.linearVelocity = direction * speed;

            if (model != null)
            {
                GameObject visual = Instantiate(model, root.transform, false);
                visual.name = "Imported spell mesh";
                if (element == SpellElement.Toxic) PlayerAppearance.EnsureImportedMaterialColors(visual);
                visual.transform.localPosition = Vector3.zero;
                visual.transform.localRotation = Quaternion.identity;
                visual.transform.localScale = Vector3.one * scale;
                if (element == SpellElement.Toxic) ApplyToxicTint(visual);
                if (element == SpellElement.Fire) PlayImportedSpellAnimation(visual);
            }

            MagicProjectile projectile = root.AddComponent<MagicProjectile>();
            projectile.Initialize(this, damage, element, 5f);
            if (element == SpellElement.Fire) CreateFireballTrail(root.transform);
            else if (element != SpellElement.Toxic)
            {
                if (texture != null) CreateParticleEmitter(root.transform, texture, tint, true, 42f, .28f, .42f);
                if (particleTextures != null && particleTextures.Length > 7 && particleTextures[7] != null)
                    CreateParticleEmitter(root.transform, particleTextures[7], Color.white, true, 16f, .18f, .18f);
            }
        }

        private void SpawnTornadoField(Vector3 point, Vector3 direction, float radius, float damage, float duration)
        {
            GameObject field = new GameObject("Ogniste Tornado | FireTornado package field");
            field.transform.position = point + Vector3.up * .15f;
            SphereCollider trigger = field.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = radius;
            Rigidbody body = field.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            field.AddComponent<ElementalField>().Initialize(this, SpellElement.Fire, radius, damage, duration);
            CreateTornadoVisual(field.transform, direction, duration);
            Destroy(field, duration);
        }

        private void CreateTornadoVisual(Transform parent, Vector3 direction, float duration)
        {
            GameObject prefab = Resources.Load<GameObject>("Spells/OgnisteTornado");
            GameObject visual = prefab != null ? Instantiate(prefab, parent, false) : null;
            if (visual == null)
            {
                GameObject model = GetProjectileModel(SpellElement.Fire);
                if (model == null) return;
                visual = Instantiate(model, parent, false);
                PlayImportedSpellAnimation(visual);
            }
            visual.name = "Ogniste Tornado | imported GLB + volumetric FireTornado";
            visual.transform.localPosition = Vector3.zero;
            visual.transform.localRotation = Quaternion.identity;
            visual.transform.localScale = Vector3.one;
            System.Type effectType = System.Type.GetType("FireTornado, Assembly-CSharp");
            if (effectType == null)
            {
                Debug.LogError("FireTornado package component is missing. Ensure FireTornado.unitypackage is imported.");
                return;
            }
            Component effect = visual.GetComponent(effectType);
            if (effect == null) effect = visual.AddComponent(effectType);
            SetFireTornadoField(effect, "playOnStart", false);
            SetFireTornadoField(effect, "loop", false);
            SetFireTornadoField(effect, "destroyWhenDone", false);
            SetFireTornadoField(effect, "speed", 0f);
            SetFireTornadoField(effect, "duration", duration);
            SetFireTornadoField(effect, "size", 1.15f);
            System.Reflection.MethodInfo cast = effectType.GetMethod("Cast", new[] { typeof(Vector3), typeof(Vector3) });
            if (cast == null) throw new System.MissingMethodException("FireTornado.Cast(Vector3, Vector3) was not found.");
            cast.Invoke(effect, new object[] { parent.position, direction });
        }

        private static void PlayImportedSpellAnimation(GameObject visual)
        {
            if (visual == null) return;
            Animation animation = visual.GetComponentInChildren<Animation>(true);
            if (animation == null) animation = visual.AddComponent<Animation>();
            List<string> clipNames = new List<string>();
            foreach (AnimationState state in animation)
            {
                state.wrapMode = WrapMode.Once;
                clipNames.Add(state.name);
            }
            if (clipNames.Count > 0)
                visual.AddComponent<SpellAnimationSequence>().Initialize(animation, clipNames.ToArray());
        }

        private static void SetFireTornadoField(Component component, string fieldName, object value)
        {
            System.Reflection.FieldInfo field = component.GetType().GetField(fieldName);
            if (field == null) throw new System.MissingFieldException("FireTornado field not found: " + fieldName);
            field.SetValue(component, value);
        }
        private void SpawnToxicField(Vector3 point, float radius, float damage, float duration)
        {
            GameObject field = new GameObject("Toxic cloud field | imported model");
            field.transform.position = point + Vector3.up * .15f;
            SphereCollider trigger = field.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = radius;
            Rigidbody body = field.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            ElementalField fieldLogic = field.AddComponent<ElementalField>();
            fieldLogic.Initialize(this, SpellElement.Toxic, radius, damage, duration);
            CreateToxicCloudVisual(field.transform, radius);
            Destroy(field, duration);
        }

        private void CreateToxicCloudVisual(Transform parent, float radius)
        {
            if (toxicCloudModel != null)
            {
                GameObject cloud = Instantiate(toxicCloudModel, parent, false);
                cloud.name = "Imported toxic cloud mesh";
                PlayerAppearance.EnsureImportedMaterialColors(cloud);
                cloud.transform.localPosition = Vector3.zero;
                cloud.transform.localRotation = Quaternion.identity;
                Renderer[] renderers = cloud.GetComponentsInChildren<Renderer>(true);
                if (renderers.Length > 0)
                {
                    Bounds bounds = renderers[0].bounds;
                    for (int i = 1; i < renderers.Length; i++)
                        if (renderers[i] != null) bounds.Encapsulate(renderers[i].bounds);
                    float diameter = Mathf.Max(bounds.size.x, bounds.size.z, .01f);
                    cloud.transform.localScale *= (radius * 1.8f) / diameter;
                }
                ApplyToxicTint(cloud);
            }

            Texture2D texture = GetTexture(SpellElement.Toxic);
            if (texture != null)
                CreateParticleEmitter(parent, texture, ElementColors[(int)SpellElement.Toxic], true, 18f, .9f, radius * .55f);
        }

        private void SpawnStoneWall(Vector3 point, Vector3 direction)
        {
            if (stoneWallModel == null) return;
            Vector3 place = point + Vector3.up * 1.45f;
            GameObject wall = Instantiate(stoneWallModel, place, Quaternion.LookRotation(Vector3.Cross(Vector3.up, direction)));
            wall.name = "Stone gauntlet | imported wall";
            wall.transform.localScale = new Vector3(2.6f, 1.8f, 1.1f);
            if (wall.GetComponentInChildren<Collider>() == null)
            {
                BoxCollider collider = wall.AddComponent<BoxCollider>();
                collider.size = new Vector3(2f, 2f, .8f);
            }
            Destroy(wall, 8f);
            SpawnParticleBurst(place, GetTexture(SpellElement.Stone), ElementColors[(int)SpellElement.Stone], 26, .6f);
        }

        private void SpawnField(Vector3 point, SpellElement element, float radius, float damage, float duration, Texture2D texture)
        {
            GameObject field = new GameObject("Elemental field | " + element);
            field.transform.position = point + Vector3.up * .15f;
            SphereCollider trigger = field.AddComponent<SphereCollider>();
            trigger.isTrigger = true;
            trigger.radius = radius;
            Rigidbody body = field.AddComponent<Rigidbody>();
            body.isKinematic = true;
            body.useGravity = false;
            ElementalField fieldLogic = field.AddComponent<ElementalField>();
            fieldLogic.Initialize(this, element, radius, damage, duration);
            if (texture != null) CreateParticleEmitter(field.transform, texture, ElementColors[(int)element], true, 18f, .9f, radius * .55f);
            Texture2D secondary = particleTextures != null && particleTextures.Length > 6 ? particleTextures[6] : texture;
            if (secondary != null) CreateParticleEmitter(field.transform, secondary, ElementColors[(int)element], true, 8f, 1.2f, radius * .75f);
            Destroy(field, duration);
        }

        internal void ReactFields(ElementalField first, ElementalField second, Vector3 point)
        {
            SpellElement a = first.Element;
            SpellElement b = second.Element;
            Texture2D texture = particleTextures != null && particleTextures.Length > 3 ? particleTextures[3] : GetTexture(a);
            Color tint = Color.white;
            float damage = 38f;
            string reaction = "Elemental reaction";

            if ((a == SpellElement.Fire && b == SpellElement.Wind) || (b == SpellElement.Fire && a == SpellElement.Wind))
            {
                reaction = "Firestorm";
                tint = ElementColors[(int)SpellElement.Fire];
                texture = GetTexture(SpellElement.Fire);
                damage = 44f;
            }
            else if ((a == SpellElement.Frost && b == SpellElement.Lightning) || (b == SpellElement.Frost && a == SpellElement.Lightning))
            {
                reaction = "Shatterstorm";
                tint = new Color(.55f, .88f, 1f);
                texture = particleTextures != null && particleTextures.Length > 4 ? particleTextures[4] : GetTexture(SpellElement.Frost);
                damage = 42f;
            }
            else if ((a == SpellElement.Stone && b == SpellElement.Wind) || (b == SpellElement.Stone && a == SpellElement.Wind))
            {
                reaction = "Sandstorm";
                tint = new Color(.82f, .69f, .45f);
                texture = particleTextures != null && particleTextures.Length > 5 ? particleTextures[5] : GetTexture(SpellElement.Stone);
                damage = 36f;
            }
            else if ((a == SpellElement.Fire && b == SpellElement.Frost) || (b == SpellElement.Fire && a == SpellElement.Frost))
            {
                reaction = "Steam Burst";
                tint = new Color(.78f, .91f, 1f);
                texture = particleTextures != null && particleTextures.Length > 5 ? particleTextures[5] : GetTexture(SpellElement.Frost);
                damage = 32f;
            }
            else if ((a == SpellElement.Fire && b == SpellElement.Stone) || (b == SpellElement.Fire && a == SpellElement.Stone))
            {
                reaction = "Magma Burst";
                tint = new Color(1f, .24f, .035f);
                texture = GetTexture(SpellElement.Fire);
                damage = 48f;
            }
            else if ((a == SpellElement.Fire && b == SpellElement.Lightning) || (b == SpellElement.Fire && a == SpellElement.Lightning))
            {
                reaction = "Plasma Surge";
                tint = new Color(1f, .48f, .16f);
                texture = particleTextures != null && particleTextures.Length > 7 ? particleTextures[7] : GetTexture(SpellElement.Lightning);
                damage = 46f;
            }
            else if ((a == SpellElement.Frost && b == SpellElement.Wind) || (b == SpellElement.Frost && a == SpellElement.Wind))
            {
                reaction = "Blizzard";
                tint = new Color(.55f, .86f, 1f);
                texture = GetTexture(SpellElement.Frost);
                damage = 40f;
            }
            else if ((a == SpellElement.Lightning && b == SpellElement.Wind) || (b == SpellElement.Lightning && a == SpellElement.Wind))
            {
                reaction = "Thunderstorm";
                tint = new Color(.55f, .72f, 1f);
                texture = GetTexture(SpellElement.Lightning);
                damage = 45f;
            }
            else if ((a == SpellElement.Frost && b == SpellElement.Stone) || (b == SpellElement.Frost && a == SpellElement.Stone))
            {
                reaction = "Crystal Shatter";
                tint = new Color(.62f, .9f, 1f);
                texture = GetTexture(SpellElement.Frost);
                damage = 43f;
            }
            else if ((a == SpellElement.Lightning && b == SpellElement.Stone) || (b == SpellElement.Lightning && a == SpellElement.Stone))
            {
                reaction = "Seismic Charge";
                tint = new Color(.85f, .72f, .48f);
                texture = GetTexture(SpellElement.Stone);
                damage = 44f;
            }

            Debug.Log("ARCANE RUSH reaction: " + reaction);
            ActiveReactionLabel = reaction.ToUpperInvariant();
            reactionTimer = 2.2f;
            SpawnParticleBurst(point, texture, tint, 80, 2.1f);
            DamageInRadius(point, 5.5f, damage, 8f);
        }

        internal void HandleProjectileImpact(Vector3 point, SpellElement element, float damage)
        {
            Texture2D texture = GetTexture(element);
            if (element == SpellElement.Fire) SpawnFireballImpact(point);
            else if (element == SpellElement.Toxic) SpawnToxicImpactCloud(point);
            else SpawnParticleBurst(point, texture, ElementColors[(int)element], 32, .8f);
            DamageInRadius(point, 2.1f, damage * .35f, 3f);
        }

        private void SpawnToxicImpactCloud(Vector3 point)
        {
            GameObject cloud = new GameObject("Toxic impact cloud | grows to 300 percent");
            cloud.transform.position = point + Vector3.up * .15f;
            CreateToxicCloudVisual(cloud.transform, 3f);
            cloud.AddComponent<ToxicCloudGrowth>().Initialize(8f, 3f, 5f);
            Destroy(cloud, 8f);
        }

        private static void ApplyToxicTint(GameObject visual)
        {
            if (visual == null) return;
            Color green = new Color(.16f, .95f, .24f, .96f);
            MaterialPropertyBlock block = new MaterialPropertyBlock();
            foreach (Renderer renderer in visual.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null) continue;
                renderer.GetPropertyBlock(block);
                block.SetColor("_BaseColor", green);
                block.SetColor("_BaseColorFactor", green);
                block.SetColor("_ColorFactor", green);
                block.SetColor("_Color", green);
                renderer.SetPropertyBlock(block);
            }
        }

        private void DamageInRadius(Vector3 point, float radius, float damage, float force)
        {
            foreach (Collider col in Physics.OverlapSphere(point, radius))
            {
                if (col.transform.IsChildOf(transform)) continue;
                if (col.TryGetComponent(out TrainingDummy dummy))
                {
                    Vector3 push = (col.transform.position - point).normalized * force;
                    dummy.ApplyDamage(damage, push);
                }
            }
        }

        private void PlayCastAnimation()
        {
            ThirdPersonMotor motor = GetComponent<ThirdPersonMotor>();
            if (motor != null) motor.PlayCastAnimation();
        }

        private void CreateFireballTrail(Transform root)
        {
            Texture2D flame = GetTexture(SpellElement.Fire);
            Texture2D energy = particleTextures != null && particleTextures.Length > 5 ? particleTextures[5] : flame;
            Texture2D smoke = particleTextures != null && particleTextures.Length > 4 ? particleTextures[4] : flame;
            Texture2D sparks = particleTextures != null && particleTextures.Length > 7 ? particleTextures[7] : flame;

            if (flame != null)
                CreateParticleEmitter(root, flame, new Color(1f, .2f, .025f, .96f), true, 58f, .38f, .62f, ParticleSystemSimulationSpace.World);
            if (energy != null)
                CreateParticleEmitter(root, energy, new Color(1f, .78f, .22f, .96f), true, 34f, .24f, .34f, ParticleSystemSimulationSpace.World);
            if (sparks != null)
                CreateParticleEmitter(root, sparks, new Color(1f, .88f, .48f, 1f), true, 26f, .34f, .2f, ParticleSystemSimulationSpace.World);
            if (smoke != null)
                CreateParticleEmitter(root, smoke, new Color(.24f, .075f, .025f, .58f), true, 9f, .72f, .3f, ParticleSystemSimulationSpace.World);
        }

        private void SpawnFireballImpact(Vector3 point)
        {
            Texture2D sparks = particleTextures != null && particleTextures.Length > 7 ? particleTextures[7] : GetTexture(SpellElement.Fire);
            Texture2D smoke = particleTextures != null && particleTextures.Length > 4 ? particleTextures[4] : GetTexture(SpellElement.Fire);
            SpawnParticleBurst(point, GetTexture(SpellElement.Fire), new Color(1f, .24f, .025f), 48, 1.15f);
            if (sparks != null) SpawnParticleBurst(point, sparks, new Color(1f, .82f, .34f), 42, .78f);
            if (smoke != null) SpawnParticleBurst(point, smoke, new Color(.28f, .1f, .045f, .82f), 20, .92f);
        }

        private static void CreateParticleEmitter(Transform parent, Texture2D texture, Color tint, bool loop, float rate, float lifetime, float size, ParticleSystemSimulationSpace simulationSpace = ParticleSystemSimulationSpace.Local)
        {
            GameObject effect = new GameObject("Imported particle texture effect");
            effect.transform.SetParent(parent, false);
            ParticleSystem system = effect.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.duration = loop ? 2f : .45f;
            main.loop = loop;
            main.startLifetime = lifetime;
            main.startSpeed = loop ? 0.8f : 3.5f;
            main.startSize = size;
            main.startColor = tint;
            main.maxParticles = 180;
            main.simulationSpace = simulationSpace;

            ParticleSystem.EmissionModule emission = system.emission;
            emission.rateOverTime = loop ? rate : 0f;
            if (!loop) emission.SetBursts(new[] { new ParticleSystem.Burst(0f, 18) });

            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .28f;

            ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = CreateParticleMaterial(texture, tint);
            system.Play();
        }

        private static void SpawnParticleBurst(Vector3 point, Texture2D texture, Color tint, short count, float size)
        {
            if (texture == null) return;
            GameObject effect = new GameObject("Imported VFX burst");
            effect.transform.position = point;
            ParticleSystem system = effect.AddComponent<ParticleSystem>();
            ParticleSystem.MainModule main = system.main;
            main.duration = .55f;
            main.loop = false;
            main.startLifetime = new ParticleSystem.MinMaxCurve(.25f, .8f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(2f, 7f);
            main.startSize = new ParticleSystem.MinMaxCurve(size * .45f, size);
            main.startColor = tint;
            main.maxParticles = Mathf.Max(40, count * 2);
            ParticleSystem.EmissionModule emission = system.emission;
            emission.SetBursts(new[] { new ParticleSystem.Burst(0f, count) });
            ParticleSystem.ShapeModule shape = system.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = .35f;
            ParticleSystemRenderer renderer = effect.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.material = CreateParticleMaterial(texture, tint);
            system.Play();
            Destroy(effect, 1.4f);
        }

        private static Material CreateParticleMaterial(Texture2D texture, Color tint)
        {
            int key = texture.GetInstanceID() * 397 ^ tint.GetHashCode();
            if (ParticleMaterialCache.TryGetValue(key, out Material cached) && cached != null)
                return cached;

            Shader shader = Shader.Find("Universal Render Pipeline/Particles/Unlit");
            if (shader == null) shader = Shader.Find("Particles/Standard Unlit");
            if (shader == null) shader = Shader.Find("Universal Render Pipeline/Unlit");
            if (shader == null) shader = Shader.Find("Sprites/Default");
            Material material = new Material(shader)
            {
                mainTexture = texture,
                color = tint
            };
            ParticleMaterialCache[key] = material;
            return material;
        }
    }

    public sealed class SpellAnimationSequence : MonoBehaviour
    {
        public void Initialize(Animation animation, string[] clipNames)
        {
            if (animation != null && clipNames != null && clipNames.Length > 0)
                StartCoroutine(PlayAll(animation, clipNames));
        }

        private static IEnumerator PlayAll(Animation animation, string[] clipNames)
        {
            while (animation != null)
            {
                for (int i = 0; i < clipNames.Length; i++)
                {
                    AnimationState state = animation[clipNames[i]];
                    if (state == null) continue;
                    animation.Play(clipNames[i]);
                    yield return new WaitForSeconds(Mathf.Max(.05f, state.length));
                }
            }
        }
    }

    public sealed class MagicProjectile : MonoBehaviour
    {
        private SpellCaster owner;
        private float damage;
        private float lifetime;
        private SpellElement element;

        public void Initialize(SpellCaster source, float amount, SpellElement type, float seconds)
        {
            owner = source;
            damage = amount;
            element = type;
            lifetime = seconds;
        }

        private void Update()
        {
            lifetime -= Time.deltaTime;
            if (lifetime <= 0f) Destroy(gameObject);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (owner != null && other.transform.IsChildOf(owner.transform)) return;
            if (element == SpellElement.Toxic && other.isTrigger) return;
            if (other.TryGetComponent(out TrainingDummy dummy))
                dummy.ApplyDamage(damage, GetComponent<Rigidbody>().linearVelocity.normalized * 5f);
            if (owner != null) owner.HandleProjectileImpact(transform.position, element, damage);
            if (!other.isTrigger) Destroy(gameObject);
        }
    }

    public sealed class ElementalField : MonoBehaviour
    {
        private SpellCaster owner;
        private float damage;
        private float lifetime;
        private float fieldRadius;
        private float tickTimer;
        public SpellElement Element { get; private set; }
        private bool reacted;

        public void Initialize(SpellCaster source, SpellElement element, float radius, float amount, float seconds)
        {
            owner = source;
            Element = element;
            fieldRadius = radius;
            damage = amount;
            lifetime = seconds;
        }

        private void Update()
        {
            lifetime -= Time.deltaTime;
            tickTimer -= Time.deltaTime;
            if (lifetime <= 0f) Destroy(gameObject);
            if (tickTimer <= 0f)
            {
                tickTimer = .55f;
                foreach (Collider hit in Physics.OverlapSphere(transform.position, fieldRadius))
                    if (!hit.transform.IsChildOf(owner != null ? owner.transform : transform) && hit.TryGetComponent(out TrainingDummy dummy))
                        dummy.ApplyDamage(damage * .22f, (hit.transform.position - transform.position).normalized * 1.5f);
            }
            if (owner != null && Element == SpellElement.Wind)
            {
                Collider[] hits = Physics.OverlapSphere(transform.position, 4f);
                foreach (Collider hit in hits)
                    if (hit.attachedRigidbody != null && !hit.transform.IsChildOf(owner.transform))
                        hit.attachedRigidbody.AddForce((transform.position - hit.transform.position).normalized * 2.5f, ForceMode.Acceleration);
            }
        }

        private void OnTriggerEnter(Collider other)
        {
            if (reacted || !other.TryGetComponent(out ElementalField field) || field == this || field.reacted) return;
            if (GetInstanceID() > field.GetInstanceID()) return;
            reacted = true;
            field.reacted = true;
            if (owner != null) owner.ReactFields(this, field, (transform.position + field.transform.position) * .5f);
            Destroy(field.gameObject);
            Destroy(gameObject);
        }
    }
}

namespace ArcaneRush
{
    public sealed class NetworkSpellVisual : MonoBehaviour
    {
        private Vector3 direction;
        private float speed;
        private float remaining;

        public void Initialize(Vector3 moveDirection, float moveSpeed, float lifetime)
        {
            direction = moveDirection.normalized;
            speed = Mathf.Clamp(moveSpeed, 5f, 45f);
            remaining = lifetime;
        }

        private void Update()
        {
            transform.position += direction * speed * Time.deltaTime;
            remaining -= Time.deltaTime;
            if (remaining <= 0f) Destroy(gameObject);
        }
    }

    public sealed class ToxicCloudGrowth : MonoBehaviour
    {
        private float growthDuration = 8f / 3f;
        private float initialScale = 3f;
        private float maximumScale = 5f;
        private float elapsed;

        public void Initialize(float lifetime, float startScale, float finalScale)
        {
            growthDuration = Mathf.Max(.01f, lifetime / 3f);
            initialScale = Mathf.Max(.01f, startScale);
            maximumScale = Mathf.Max(initialScale, finalScale);
            elapsed = 0f;
            transform.localScale = Vector3.one * initialScale;
        }

        private void Update()
        {
            elapsed += Time.deltaTime;
            float progress = Mathf.Clamp01(elapsed / growthDuration);
            float scale = Mathf.Lerp(initialScale, maximumScale, progress);
            transform.localScale = Vector3.one * scale;
        }
    }
}
