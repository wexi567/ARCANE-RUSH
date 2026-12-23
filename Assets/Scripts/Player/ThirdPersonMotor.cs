using UnityEngine;

namespace ArcaneRush
{
    [RequireComponent(typeof(CharacterController))]
    public sealed class ThirdPersonMotor : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 6f;
        [SerializeField] private float sprintSpeed = 18f; // 100% faster than the previous 9 m/s sprint speed
        [SerializeField] private float acceleration = 18f;
        [SerializeField] private float airControl = 0.55f;
        [SerializeField] private float jumpHeight = 3.3f; // 50% higher than the previous jump height
        [SerializeField] private float gravity = -24f;
        [SerializeField] private float rollSpeed = 12f;
        [SerializeField] private float rollDuration = 0.32f;
        [SerializeField] private float rollCooldown = 0.8f;

        private CharacterController controller;
        private Transform cameraTransform;
        private Vector3 planarVelocity;
        private float verticalVelocity;
        private int jumpsRemaining = 2;
        private float rollTimer;
        private float rollCooldownTimer;
        private Vector3 rollDirection;
        private Animation characterAnimation;
        private float castAnimationTimer;

        public void ConfigureAnimation(Animation animation) { characterAnimation = animation; }

        public void PlayCastAnimation()
        {
            string clip = FindAvailableClip("Cast", "Shoot_OneHanded");
            if (characterAnimation == null || string.IsNullOrEmpty(clip)) return;

            AnimationState state = characterAnimation[clip];
            if (state != null)
            {
                state.wrapMode = WrapMode.Once;
                state.speed = 1f;
                castAnimationTimer = Mathf.Max(.42f, state.length);
            }
            else castAnimationTimer = .42f;

            characterAnimation.CrossFade(clip, .08f);
        }

        private void Awake()
        {
            controller = GetComponent<CharacterController>();
            Camera mainCamera = Camera.main;
            if (mainCamera != null) cameraTransform = mainCamera.transform;
        }

        private void Update()
        {
            if (PauseMenu.GameplayInputBlocked)
            {
                planarVelocity = Vector3.zero;
                verticalVelocity += gravity * Time.deltaTime;
                controller.Move(Vector3.up * verticalVelocity * Time.deltaTime);
                return;
            }

            if (transform.position.y < -12f)
            {
                controller.enabled = false;
                transform.position = new Vector3(0f, 2f, -5f);
                controller.enabled = true;
                planarVelocity = Vector3.zero;
                verticalVelocity = 0f;
                rollTimer = 0f;
                jumpsRemaining = 2;
                Debug.LogWarning("ARCANE RUSH: player recovered after leaving the arena bounds.");
            }

            if (cameraTransform == null && Camera.main != null) cameraTransform = Camera.main.transform;
            if (rollCooldownTimer > 0f) rollCooldownTimer -= Time.deltaTime;
            if (castAnimationTimer > 0f) castAnimationTimer -= Time.deltaTime;

            bool grounded = controller.isGrounded;
            if (grounded)
            {
                if (verticalVelocity < 0f) verticalVelocity = -2f;
                jumpsRemaining = 2;
            }

            Vector2 input = new Vector2(GameKeyBindings.Horizontal(), GameKeyBindings.Vertical());
            input = Vector2.ClampMagnitude(input, 1f);
            Vector3 forward = cameraTransform != null ? cameraTransform.forward : transform.forward;
            Vector3 right = cameraTransform != null ? cameraTransform.right : transform.right;
            forward.y = 0f;
            right.y = 0f;
            forward.Normalize();
            right.Normalize();
            Vector3 desiredDirection = (forward * input.y + right * input.x).normalized;

            if (Input.GetKeyDown(GameKeyBindings.Get(GameAction.Dodge)) && rollCooldownTimer <= 0f && rollTimer <= 0f)
            {
                rollDirection = desiredDirection.sqrMagnitude > 0.01f ? desiredDirection : transform.forward;
                rollTimer = rollDuration;
                rollCooldownTimer = rollCooldown;
            }

            if (rollTimer > 0f)
            {
                rollTimer -= Time.deltaTime;
                planarVelocity = rollDirection * rollSpeed;
            }
            else
            {
                float speed = Input.GetKey(GameKeyBindings.Get(GameAction.Sprint)) ? sprintSpeed : walkSpeed;
                Vector3 targetVelocity = desiredDirection * speed;
                float control = grounded ? 1f : airControl;
                planarVelocity = Vector3.MoveTowards(planarVelocity, targetVelocity, acceleration * control * Time.deltaTime);
                OrbitCamera cameraMode = Camera.main != null ? Camera.main.GetComponent<OrbitCamera>() : null;
                Vector3 facingDirection = cameraMode != null && cameraMode.IsFirstPerson && cameraTransform != null
                    ? Vector3.ProjectOnPlane(cameraTransform.forward, Vector3.up).normalized
                    : desiredDirection;
                if (facingDirection.sqrMagnitude > 0.01f)
                {
                    Quaternion targetRotation = Quaternion.LookRotation(facingDirection, Vector3.up);
                    transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, 14f * Time.deltaTime);
                }
            }

            if (Input.GetKeyDown(GameKeyBindings.Get(GameAction.Jump)) && jumpsRemaining > 0)
            {
                verticalVelocity = Mathf.Sqrt(jumpHeight * -2f * gravity);
                jumpsRemaining--;
            }

            verticalVelocity += gravity * Time.deltaTime;
            Vector3 motion = planarVelocity + Vector3.up * verticalVelocity;
            controller.Move(motion * Time.deltaTime);
            UpdateAnimation(grounded, input.magnitude, Input.GetKey(GameKeyBindings.Get(GameAction.Sprint)), rollTimer > 0f);
        }

        private void UpdateAnimation(bool grounded, float inputAmount, bool sprinting, bool rolling)
        {
            if (characterAnimation == null || castAnimationTimer > 0f) return;

            // The supplied elemental warrior contains Idle, Run and Cast only.
            // Reuse Run for movement states that have no dedicated clip instead of
            // requesting missing Walk, Jump or Roll clips and leaving the model frozen.
            string clip = rolling
                ? FindAvailableClip("Roll", "Run", "Idle")
                : !grounded
                    ? FindAvailableClip("Jump", "Run", "Idle")
                    : inputAmount < .08f
                        ? FindAvailableClip("Idle", "Run")
                        : sprinting
                            ? FindAvailableClip("Run", "Walk", "Idle")
                            : FindAvailableClip("Walk", "Run", "Idle");

            if (string.IsNullOrEmpty(clip)) return;

            AnimationState state = characterAnimation[clip];
            if (state != null)
            {
                state.wrapMode = WrapMode.Loop;
                state.speed = clip == "Run" && !sprinting && grounded && inputAmount >= .08f ? .72f : 1f;
            }

            if (!characterAnimation.IsPlaying(clip))
                characterAnimation.CrossFade(clip, .12f);
        }

        private string FindAvailableClip(params string[] names)
        {
            if (characterAnimation == null || names == null) return null;
            foreach (string name in names)
                if (!string.IsNullOrEmpty(name) && characterAnimation.GetClip(name) != null)
                    return name;
            return null;
        }
    }
}
