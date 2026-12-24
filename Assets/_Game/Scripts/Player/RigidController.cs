using Faultline.Core;
using Faultline.Weapons;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Faultline.Player
{
    [RequireComponent(typeof(Rigidbody), typeof(CapsuleCollider))]
    public class RigidController : MonoBehaviour
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 6f;
        [SerializeField] private float sprintSpeed = 9.5f;
        [SerializeField] private float crouchSpeed = 3.2f;
        [SerializeField] private float jumpForce = 8.5f;
        [SerializeField] private float extraGravity = 12f;

        [Header("Crouch (CS2 Style)")]
        [SerializeField] private float standHeight = 2.0f;
        [SerializeField] private float crouchHeight = 1.15f;
        [SerializeField] private float crouchTransitionSpeed = 14f;
        [SerializeField] private float standCameraY = 0.75f;
        [SerializeField] private float crouchCameraY = 0.25f;

        [Header("Checks")]
        [SerializeField] private LayerMask groundMask = ~0;

        private Rigidbody rb;
        private CapsuleCollider col;
        private PlayerHealth health;
        private Camera playerCamera;
        private float xRotation;
        private bool jumpRequested;
        private bool isCrouching;
        private bool wasCrouchingInAir;

        private void Awake()
        {
            rb = GetComponent<Rigidbody>();
            col = GetComponent<CapsuleCollider>();
            health = GetComponent<PlayerHealth>();
            rb.freezeRotation = true;
            rb.interpolation = RigidbodyInterpolation.Interpolate;
            rb.collisionDetectionMode = CollisionDetectionMode.Continuous;
        }

        private void Start()
        {
            Camera[] allCams = FindObjectsByType<Camera>(FindObjectsSortMode.None);
            foreach (Camera cam in allCams)
            {
                cam.gameObject.SetActive(false);
            }

            GameObject camObj = new GameObject("PlayerCamera");
            camObj.transform.SetParent(transform);
            camObj.transform.localPosition = new Vector3(0f, standCameraY, 0f);
            camObj.tag = "MainCamera";
            playerCamera = camObj.AddComponent<Camera>();
            playerCamera.nearClipPlane = 0.1f;
            camObj.AddComponent<AudioListener>();

            if (TryGetComponent(out WeaponController weaponController))
            {
                weaponController.SetFireOrigin(camObj.transform);
                WeaponViewmodel viewmodel = gameObject.AddComponent<WeaponViewmodel>();
                viewmodel.AttachToCamera(camObj.transform, weaponController);
                viewmodel.SetWeaponVisible(weaponController.enabled);
                gameObject.AddComponent<WeaponAudio>();
            }

            if (InputReader.Instance != null)
            {
                InputReader.Instance.OnJumpPressed += RequestJump;
            }

#if UNITY_STANDALONE || UNITY_EDITOR
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
#endif
        }

        private void OnDestroy()
        {
            if (InputReader.Instance != null)
            {
                InputReader.Instance.OnJumpPressed -= RequestJump;
            }
        }

        private void Update()
        {
            if (health != null && !health.IsAlive) return;
            if (InputReader.Instance == null || playerCamera == null) return;

            Vector2 look = InputReader.Instance.LookDelta;
            xRotation -= look.y;
            xRotation = Mathf.Clamp(xRotation, -89f, 89f);

            playerCamera.transform.localRotation = Quaternion.Euler(xRotation, 0f, 0f);
            rb.MoveRotation(rb.rotation * Quaternion.Euler(0f, look.x, 0f));

            HandleCrouchInput();
            UpdateCrouchDimensions();
        }

        private void HandleCrouchInput()
        {
            bool wantsCrouch = false;
            if (Keyboard.current != null)
            {
                wantsCrouch = Keyboard.current.leftCtrlKey.isPressed || Keyboard.current.cKey.isPressed;
            }

            if (InputReader.Instance != null && InputReader.Instance.IsTouchCrouching)
            {
                wantsCrouch = true;
            }

            if (wantsCrouch)
            {
                if (!isCrouching)
                {
                    isCrouching = true;
                    wasCrouchingInAir = !IsGrounded();
                }
            }
            else if (isCrouching && CanStandUp())
            {
                isCrouching = false;
                wasCrouchingInAir = false;
            }
        }

        private void UpdateCrouchDimensions()
        {
            float targetHeight = isCrouching ? crouchHeight : standHeight;
            col.height = Mathf.Lerp(col.height, targetHeight, Time.deltaTime * crouchTransitionSpeed);

            if (IsGrounded())
            {
                wasCrouchingInAir = false;
            }

            float targetCenterY = wasCrouchingInAir
                ? (standHeight - col.height) * 0.5f
                : -(standHeight - col.height) * 0.5f;

            Vector3 center = col.center;
            center.y = Mathf.Lerp(center.y, targetCenterY, Time.deltaTime * crouchTransitionSpeed);
            col.center = center;

            float targetCamY = isCrouching && !wasCrouchingInAir ? crouchCameraY : standCameraY;
            Vector3 camPos = playerCamera.transform.localPosition;
            camPos.y = Mathf.Lerp(camPos.y, targetCamY, Time.deltaTime * crouchTransitionSpeed);
            playerCamera.transform.localPosition = camPos;
        }

        private bool CanStandUp()
        {
            float checkDist = standHeight - crouchHeight + 0.1f;
            Vector3 origin = transform.position + col.center + Vector3.up * (col.height * 0.5f - 0.1f);
            return !Physics.SphereCast(origin, col.radius * 0.85f, Vector3.up, out _, checkDist, groundMask, QueryTriggerInteraction.Ignore);
        }

        private void FixedUpdate()
        {
            if (health != null && !health.IsAlive)
            {
                if (!rb.isKinematic)
                {
                    rb.linearVelocity = Vector3.zero;
                    rb.isKinematic = true;
                }
                return;
            }

            if (InputReader.Instance == null) return;

            Vector2 moveInput = InputReader.Instance.MoveInput;
            float currentSpeed = isCrouching ? crouchSpeed : (InputReader.Instance.IsSprinting ? sprintSpeed : walkSpeed);
            Vector3 moveDir = (transform.right * moveInput.x + transform.forward * moveInput.y).normalized * currentSpeed;

            Vector3 velocity = rb.linearVelocity;
            velocity.x = moveDir.x;
            velocity.z = moveDir.z;

            if (jumpRequested)
            {
                jumpRequested = false;
                if (IsGrounded())
                {
                    velocity.y = jumpForce;
                }
            }

            rb.linearVelocity = velocity;

            if (!IsGrounded())
            {
                rb.AddForce(Vector3.down * extraGravity, ForceMode.Acceleration);
            }
        }

        private void RequestJump()
        {
            if (health != null && !health.IsAlive) return;
            jumpRequested = true;
        }

        private bool IsGrounded()
        {
            float rayLength = (col.height * 0.5f) + 0.15f;
            Vector3 origin = transform.position + col.center;
            return Physics.Raycast(origin, Vector3.down, rayLength, groundMask, QueryTriggerInteraction.Ignore);
        }
    }
}
