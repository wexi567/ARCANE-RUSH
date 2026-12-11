using UnityEngine;
using System.Collections.Generic;

namespace ArcaneRush
{
    public sealed class OrbitCamera : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private Vector3 targetOffset = new Vector3(0f, 1.45f, 0f);
        [SerializeField] private float distance = 6f;
        [SerializeField] private float sensitivity = 3f;
        [SerializeField] private float minPitch = -25f;
        [SerializeField] private float maxPitch = 70f;
        [SerializeField] private float followSharpness = 16f;
        [SerializeField] private float firstPersonHeight = 1.68f;
        [SerializeField] private float firstPersonForwardOffset = .22f;
        [SerializeField] private float transitionSharpness = 18f;

        private float yaw;
        private float pitch = 15f;
        private bool firstPerson;
        private readonly Dictionary<Renderer, bool> targetRendererStates = new Dictionary<Renderer, bool>();
        private Transform cachedTarget;

        public bool IsFirstPerson => firstPerson;

        public void SetTarget(Transform newTarget)
        {
            if (target == newTarget) return;
            RestoreTargetRenderers();
            target = newTarget;
            CacheTargetRenderers();
            LockCursor(true);
        }

        private void Start()
        {
            Vector3 angles = transform.eulerAngles;
            yaw = angles.y;
            pitch = angles.x;
            CacheTargetRenderers();
        }

        private void Update()
        {
            if (Cursor.lockState != CursorLockMode.Locked || Time.timeScale <= 0f) return;

            yaw += Input.GetAxis("Mouse X") * sensitivity * (GameSettings.MouseSensitivity / 3f);
            pitch -= Input.GetAxis("Mouse Y") * sensitivity * (GameSettings.MouseSensitivity / 3f);
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            if (!Input.GetKey(GameKeyBindings.Get(GameAction.SpellWheel)))
            {
                float scroll = Input.GetAxis("Mouse ScrollWheel");
                if (scroll > .01f) SetFirstPerson(true);
                else if (scroll < -.01f) SetFirstPerson(false);
            }
        }

        private void LateUpdate()
        {
            if (target == null) return;
            Quaternion rotation = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 focus = target.position + targetOffset;
            Vector3 thirdPersonPosition = focus - rotation * Vector3.forward * distance;
            Vector3 firstPersonPosition = target.position + Vector3.up * firstPersonHeight +
                rotation * new Vector3(0f, 0f, firstPersonForwardOffset);
            Vector3 desiredPosition = firstPerson ? firstPersonPosition : thirdPersonPosition;

            float blend = 1f - Mathf.Exp(-transitionSharpness * Time.deltaTime);
            transform.position = Vector3.Lerp(transform.position, desiredPosition, blend);
            transform.rotation = Quaternion.Slerp(transform.rotation, rotation, blend);
            ApplyTargetVisibility();
        }

        private void SetFirstPerson(bool value)
        {
            if (firstPerson == value) return;
            firstPerson = value;
            ApplyTargetVisibility();
        }

        private void CacheTargetRenderers()
        {
            if (target == null) return;
            if (cachedTarget != target)
            {
                RestoreTargetRenderers();
                cachedTarget = target;
            }

            // Refresh continuously: network appearance models can be instantiated after the camera attaches.
            foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true))
            {
                if (renderer == null || targetRendererStates.ContainsKey(renderer)) continue;
                targetRendererStates.Add(renderer, renderer.enabled);
            }
        }

        private void ApplyTargetVisibility()
        {
            if (target == null) return;
            CacheTargetRenderers();
            foreach (KeyValuePair<Renderer, bool> entry in targetRendererStates)
                if (entry.Key != null)
                    entry.Key.enabled = firstPerson ? false : entry.Value;
        }

        private void RestoreTargetRenderers()
        {
            foreach (KeyValuePair<Renderer, bool> entry in targetRendererStates)
                if (entry.Key != null)
                    entry.Key.enabled = entry.Value;
            targetRendererStates.Clear();
            cachedTarget = null;
        }

        private void OnDisable() => RestoreTargetRenderers();

        private static void LockCursor(bool locked)
        {
            Cursor.lockState = locked ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !locked;
        }
    }
}