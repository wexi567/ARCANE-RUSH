using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace ArcaneRush
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkCombatRelay : NetworkBehaviour
    {
        private struct ProjectileState
        {
            public Vector3 Position;
            public Vector3 Direction;
            public float Speed;
            public float Damage;
            public float Remaining;
            public int Element;
        }

        private struct FieldState
        {
            public Vector3 Position;
            public float Radius;
            public float Damage;
            public float Remaining;
            public float Tick;
            public int Element;
        }

        private readonly List<ProjectileState> projectiles = new List<ProjectileState>();
        private readonly List<FieldState> fields = new List<FieldState>();

        public void RequestPrimary(Vector3 origin, Vector3 direction, SpellElement element, float damage, float speed)
        {
            if (IsOwner && IsSpawned)
                CastPrimaryServerRpc(origin, direction.normalized, (int)element, damage, speed);
        }

        public void RequestSecondary(Vector3 origin, Vector3 direction, SpellElement element)
        {
            if (IsOwner && IsSpawned)
                CastSecondaryServerRpc(origin, direction.normalized, (int)element);
        }

        [ServerRpc]
        private void CastPrimaryServerRpc(Vector3 origin, Vector3 direction, int element, float damage, float speed)
        {
            if (Vector3.Distance(origin, transform.position + Vector3.up * 1.4f) > 5f) return;
            direction = direction.sqrMagnitude > .01f ? direction.normalized : transform.forward;
            int safeElement = Mathf.Clamp(element, 0, 5);
            projectiles.Add(new ProjectileState
            {
                Position = origin + direction * 1.1f,
                Direction = direction,
                Speed = Mathf.Clamp(speed, 5f, 45f),
                Damage = Mathf.Clamp(damage, 1f, 80f),
                Remaining = 5f,
                Element = safeElement
            });
            SpawnProjectileClientRpc(origin, direction, safeElement, speed);
        }

        [ServerRpc]
        private void CastSecondaryServerRpc(Vector3 origin, Vector3 direction, int element)
        {
            if (Vector3.Distance(origin, transform.position + Vector3.up * 1.4f) > 5f) return;
            direction = direction.sqrMagnitude > .01f ? direction.normalized : transform.forward;
            Vector3 point = origin + direction * 11f;
            if (Physics.Raycast(origin, direction, out RaycastHit hit, 42f)) point = hit.point;

            int safeElement = Mathf.Clamp(element, 0, 5);
            SpellElement safeSpell = (SpellElement)safeElement;
            float radius = safeSpell == SpellElement.Toxic ? 5.2f :
                safeSpell == SpellElement.Stone ? 2.6f :
                safeSpell == SpellElement.Lightning ? 3.6f : 4.2f;
            float damage = safeSpell == SpellElement.Toxic ? 18f :
                safeSpell == SpellElement.Lightning ? 18f : 12f;
            float duration = safeSpell == SpellElement.Toxic ? 5.2f :
                safeSpell == SpellElement.Stone ? 2f : 3.5f;
            fields.Add(new FieldState
            {
                Position = point,
                Radius = radius,
                Damage = damage,
                Remaining = duration,
                Tick = .1f,
                Element = safeElement
            });
            SpawnFieldClientRpc(point, safeElement, radius, duration);
        }

        private void Update()
        {
            if (!IsServer || !IsSpawned) return;
            SimulateProjectiles();
            SimulateFields();
        }

        private void SimulateProjectiles()
        {
            float delta = Time.deltaTime;
            for (int i = projectiles.Count - 1; i >= 0; i--)
            {
                ProjectileState p = projectiles[i];
                float distance = p.Speed * delta;
                float hitRadius = p.Element == (int)SpellElement.Fire ? .62f : .42f;
                RaycastHit[] hits = Physics.SphereCastAll(p.Position, hitRadius, p.Direction, distance, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                bool impacted = false;
                System.Array.Sort(hits, (a, b) => a.distance.CompareTo(b.distance));
                foreach (RaycastHit hit in hits)
                {
                    NetworkHealth target = hit.collider.GetComponentInParent<NetworkHealth>();
                    if (target != null && target.OwnerClientId == OwnerClientId) continue;
                    if (target != null) target.ApplyServerDamage(p.Damage);
                    ImpactClientRpc(hit.point, p.Element);
                    impacted = true;
                    break;
                }

                p.Position += p.Direction * distance;
                p.Remaining -= delta;
                if (impacted || p.Remaining <= 0f) projectiles.RemoveAt(i);
                else projectiles[i] = p;
            }
        }

        private void SimulateFields()
        {
            float delta = Time.deltaTime;
            for (int i = fields.Count - 1; i >= 0; i--)
            {
                FieldState field = fields[i];
                field.Remaining -= delta;
                field.Tick -= delta;
                if (field.Tick <= 0f)
                {
                    field.Tick = .55f;
                    Collider[] hits = Physics.OverlapSphere(field.Position, field.Radius, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Ignore);
                    foreach (Collider hit in hits)
                    {
                        NetworkHealth target = hit.GetComponentInParent<NetworkHealth>();
                        if (target != null && target.OwnerClientId != OwnerClientId)
                            target.ApplyServerDamage(field.Damage);
                    }
                }
                if (field.Remaining <= 0f) fields.RemoveAt(i);
                else fields[i] = field;
            }
        }

        [ClientRpc]
        private void SpawnProjectileClientRpc(Vector3 origin, Vector3 direction, int element, float speed)
        {
            SpellCaster caster = GetComponent<SpellCaster>();
            if (caster != null) caster.SpawnNetworkProjectileVisual(origin, direction, (SpellElement)element, speed);
        }

        [ClientRpc]
        private void SpawnFieldClientRpc(Vector3 point, int element, float radius, float duration)
        {
            SpellCaster caster = GetComponent<SpellCaster>();
            if (caster != null) caster.SpawnNetworkFieldVisual(point, (SpellElement)element, radius, duration);
        }

        [ClientRpc]
        private void ImpactClientRpc(Vector3 point, int element)
        {
            SpellCaster caster = GetComponent<SpellCaster>();
            if (caster != null) caster.SpawnNetworkImpactVisual(point, (SpellElement)element);
        }
    }
}
