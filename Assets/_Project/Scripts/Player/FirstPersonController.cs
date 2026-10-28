using UnityEngine;
using UnityEngine.InputSystem;

namespace IllusionGame.Player
{
    [RequireComponent(typeof(CharacterController), typeof(PlayerInput))]
    public sealed class FirstPersonController : MonoBehaviour
    {
        [SerializeField] private Transform cameraPivot;
        [SerializeField] private float walkSpeed = 5f;
        [SerializeField] private float lookSensitivity = 0.04f;
        [SerializeField] private float gravity = -20f;

        private CharacterController characterController;
        private PlayerInput playerInput;
        private InputAction moveAction;
        private InputAction lookAction;
        private float verticalVelocity;
        private float pitch;

        private void Awake()
        {
            characterController = GetComponent<CharacterController>();
            playerInput = GetComponent<PlayerInput>();
            moveAction = playerInput.actions.FindAction("Move", true);
            lookAction = playerInput.actions.FindAction("Look", true);
        }

        private void OnEnable()
        {
            GameplayInputBlocker.SetGameplayActive(this, true);
        }

        private void OnDisable()
        {
            GameplayInputBlocker.SetGameplayActive(this, false);
        }

        private void Update()
        {
            if (GameplayInputBlocker.IsBlocked) return;

            var moveInput = moveAction.ReadValue<Vector2>();
            var planar = transform.right * moveInput.x + transform.forward * moveInput.y;
            if (characterController.isGrounded && verticalVelocity < 0f)
                verticalVelocity = -2f;
            verticalVelocity += gravity * Time.deltaTime;
            characterController.Move((planar * walkSpeed + Vector3.up * verticalVelocity) * Time.deltaTime);

            var lookInput = lookAction.ReadValue<Vector2>() * lookSensitivity;
            pitch = Mathf.Clamp(pitch - lookInput.y, -85f, 85f);
            cameraPivot.localRotation = Quaternion.Euler(pitch, 0f, 0f);
            transform.Rotate(Vector3.up, lookInput.x);
        }
    }
}
