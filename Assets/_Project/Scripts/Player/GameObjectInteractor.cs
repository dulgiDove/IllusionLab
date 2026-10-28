using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace IllusionGame.Player
{
    [RequireComponent(typeof(PlayerInput))]
    public sealed class GameObjectInteractor : MonoBehaviour
    {
        [SerializeField] private Camera playerCamera;
        [SerializeField] private TMP_Text promptLabel;
        [SerializeField] private float interactionRange = 3f;
        [SerializeField] private LayerMask interactionMask = ~0;

        private InputAction interactAction;
        private IInteractable currentTarget;
        private bool interactionHeld;

        private void Awake()
        {
            interactAction = GetComponent<PlayerInput>().actions.FindAction("Interact", true);
        }

        private void Update()
        {
            if (GameplayInputBlocker.IsBlocked)
            {
                currentTarget = null;
                interactionHeld = false;
                if (promptLabel != null) promptLabel.gameObject.SetActive(false);
                return;
            }

            currentTarget = FindTarget();
            if (promptLabel != null)
            {
                promptLabel.gameObject.SetActive(currentTarget != null);
                promptLabel.text = currentTarget == null ? string.Empty : $"[E] {currentTarget.InteractionPrompt}";
            }

            var pressed = interactAction.IsPressed();
            if (currentTarget != null && pressed && !interactionHeld)
                currentTarget.Interact(this);
            interactionHeld = pressed;
        }

        private IInteractable FindTarget()
        {
            if (!Physics.Raycast(playerCamera.transform.position, playerCamera.transform.forward,
                    out var hit, interactionRange, interactionMask, QueryTriggerInteraction.Collide))
                return null;

            return hit.collider.GetComponentInParent<IInteractable>();
        }
    }
}
