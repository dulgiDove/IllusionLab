using UnityEngine;

namespace IllusionGame.Player
{
    [DisallowMultipleComponent]
    public sealed class NetworkPlayerAnimatorDriver : MonoBehaviour
    {
        private static readonly int SpeedHash = Animator.StringToHash("Speed");

        [SerializeField] private Animator animator;
        [SerializeField] private float dampingTime = 0.08f;

        private Vector3 previousPosition;

        private void OnEnable()
        {
            previousPosition = transform.position;
        }

        private void Update()
        {
            var delta = transform.position - previousPosition;
            delta.y = 0f;
            previousPosition = transform.position;

            var speed = Time.deltaTime > 0f ? delta.magnitude / Time.deltaTime : 0f;
            if (speed <= 0.1f) speed = 0f;
            animator.SetFloat(SpeedHash, speed, dampingTime, Time.deltaTime);
        }
    }
}
