using Unity.Netcode;
using Unity.Collections;
using UnityEngine;
using System.Collections;

namespace ArcaneRush
{
    [RequireComponent(typeof(NetworkObject))]
    public sealed class NetworkPlayerSetup : NetworkBehaviour
    {
        private readonly NetworkVariable<int> selectedCharacter = new NetworkVariable<int>(
            0, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);
        private readonly NetworkVariable<FixedString64Bytes> playerNickname = new NetworkVariable<FixedString64Bytes>(
            new FixedString64Bytes("Player"), NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public override void OnNetworkSpawn()
        {
            selectedCharacter.OnValueChanged += OnCharacterChanged;
            playerNickname.OnValueChanged += OnNicknameChanged;

            bool local = IsOwner || (IsServer && OwnerClientId == NetworkManager.ServerClientId);
            ThirdPersonMotor motor = GetComponent<ThirdPersonMotor>();
            SpellCaster caster = GetComponent<SpellCaster>();
            SpellWheel wheel = GetComponent<SpellWheel>();
            PauseMenu pause = GetComponent<PauseMenu>();
            ArcaneRushUpdater updater = GetComponent<ArcaneRushUpdater>();

            CharacterController characterController = GetComponent<CharacterController>();
            if (characterController != null) characterController.enabled = local || IsServer;
            if (motor != null) motor.enabled = local;
            if (caster != null) caster.enabled = local;
            if (wheel != null) wheel.enabled = local;
            if (pause != null)
            {
                pause.enabled = local;
                if (local) pause.InitializeForLocalPlayer();
            }
            if (updater != null) updater.enabled = local;

            ApplyAppearance();
            if (!local) return;

            transform.position = OwnerClientId == NetworkManager.ServerClientId
                ? new Vector3(0f, 2f, -5f)
                : new Vector3(((int)(OwnerClientId % 3) - 1) * 4f, 2f, 5f + ((int)(OwnerClientId / 3)) * 3f);

            PlayerAppearance appearance = GetComponent<PlayerAppearance>();
            if (appearance != null) appearance.PlaceOnGround();

            int characterIndex = Mathf.Clamp(PlayerPrefs.GetInt(PlayerAppearance.CharacterPreferenceKey, 0), 0, 1);
            string nickname = PlayerAppearance.SanitizeNickname(
                PlayerPrefs.GetString(PlayerAppearance.NicknamePreferenceKey, "Player"));

            if (IsServer)
            {
                selectedCharacter.Value = characterIndex;
                playerNickname.Value = new FixedString64Bytes(nickname);
                ApplyAppearance();
            }
            else
            {
                SetAppearanceServerRpc(characterIndex, new FixedString64Bytes(nickname));
            }

            StartCoroutine(AttachLocalCamera());
            Debug.Log("ARCANE RUSH multiplayer: local player spawned. Client ID: " + OwnerClientId);
        }

        public override void OnNetworkDespawn()
        {
            selectedCharacter.OnValueChanged -= OnCharacterChanged;
            playerNickname.OnValueChanged -= OnNicknameChanged;
        }

        [ServerRpc]
        private void SetAppearanceServerRpc(int characterIndex, FixedString64Bytes nickname, ServerRpcParams rpcParams = default)
        {
            if (rpcParams.Receive.SenderClientId != OwnerClientId) return;
            selectedCharacter.Value = Mathf.Clamp(characterIndex, 0, 1);
            playerNickname.Value = new FixedString64Bytes(PlayerAppearance.SanitizeNickname(nickname.ToString()));
        }

        private void OnCharacterChanged(int previousValue, int newValue) => ApplyAppearance();

        private void OnNicknameChanged(FixedString64Bytes previousValue, FixedString64Bytes newValue) => ApplyAppearance();

        private void ApplyAppearance()
        {
            PlayerAppearance appearance = GetComponent<PlayerAppearance>();
            if (appearance != null)
                appearance.Apply(selectedCharacter.Value, playerNickname.Value.ToString());
        }

        private IEnumerator AttachLocalCamera()
        {
            for (int attempt = 0; attempt < 600; attempt++)
            {
                Camera camera = Camera.main;
                OrbitCamera orbit = camera != null ? camera.GetComponent<OrbitCamera>() : null;
                if (camera != null && orbit != null)
                {
                    orbit.SetTarget(transform);
                    SpellCaster spellCaster = GetComponent<SpellCaster>();
                    Transform castPoint = transform.Find("Spell cast point");
                    if (spellCaster != null) spellCaster.ConfigureAim(camera, castPoint != null ? castPoint : transform);
                    yield break;
                }
                yield return null;
            }
            Debug.LogWarning("ARCANE RUSH multiplayer: main camera was not found for the local player.");
        }
    }
}
