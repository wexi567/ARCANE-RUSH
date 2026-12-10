using Unity.Netcode;
using UnityEngine;

namespace ArcaneRush
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkPlayerSetup : NetworkBehaviour
    {
        public override void OnNetworkSpawn()
        {
            bool local = IsOwner;
            ThirdPersonMotor motor = GetComponent<ThirdPersonMotor>();
            SpellCaster caster = GetComponent<SpellCaster>();
            SpellWheel wheel = GetComponent<SpellWheel>();
            PauseMenu pause = GetComponent<PauseMenu>();
            ArcaneRushUpdater updater = GetComponent<ArcaneRushUpdater>();

            if (motor != null) motor.enabled = local;
            if (caster != null) caster.enabled = local;
            if (wheel != null) wheel.enabled = local;
            if (pause != null) pause.enabled = local;
            if (updater != null) updater.enabled = local;

            if (!local) return;

            transform.position = OwnerClientId == NetworkManager.ServerClientId
                ? new Vector3(0f, 2f, -5f)
                : new Vector3(((int)(OwnerClientId % 3) - 1) * 4f, 2f, 5f + ((int)(OwnerClientId / 3)) * 3f);

            Camera camera = Camera.main;
            if (camera != null)
            {
                OrbitCamera orbit = camera.GetComponent<OrbitCamera>();
                if (orbit != null) orbit.SetTarget(transform);
                SpellCaster spellCaster = GetComponent<SpellCaster>();
                Transform castPoint = transform.Find("Spell cast point");
                if (spellCaster != null) spellCaster.ConfigureAim(camera, castPoint != null ? castPoint : transform);
            }

            Debug.Log("ARCANE RUSH multiplayer: local player spawned. Client ID: " + OwnerClientId);
        }
    }
}
