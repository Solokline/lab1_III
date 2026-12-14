
using UnityEngine;

namespace Lab01.AI
{
    /// <summary>
    /// Создаёт игровые шумы при ходьбе и беге игрока.
    /// Передаёт их всем активным системам восприятия NPC.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class NoiseEmitter : MonoBehaviour
    {
        [Header("Noise Settings")]
        [SerializeField, Min(0.1f)]
        private float walkingStepInterval = 0.65f;

        [SerializeField, Min(0.1f)]
        private float runningStepInterval = 0.4f;

        [SerializeField, Min(0f)]
        private float walkingNoiseRadius = 4f;

        [SerializeField, Min(0f)]
        private float runningNoiseRadius = 6f;

        [Header("Movement")]
        [SerializeField, Min(0f)]
        private float movementThreshold = 0.1f;

        private CharacterController _controller;
        private Perception[] _listeners;

        private float _stepTimer;

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();

            // Находим системы восприятия NPC при запуске.
            _listeners = FindObjectsOfType<Perception>();
        }

        private void Update()
        {
            if (_controller == null)
                return;

            Vector3 horizontalVelocity = _controller.velocity;
            horizontalVelocity.y = 0f;

            bool isMoving =
                horizontalVelocity.magnitude > movementThreshold;

            if (!isMoving || !_controller.isGrounded)
            {
                _stepTimer = 0f;
                return;
            }

            bool isRunning = Input.GetKey(KeyCode.LeftShift);

            float interval = isRunning
                ? runningStepInterval
                : walkingStepInterval;

            _stepTimer += Time.deltaTime;

            if (_stepTimer < interval)
                return;

            _stepTimer = 0f;

            float noiseRadius = isRunning
                ? runningNoiseRadius
                : walkingNoiseRadius;

            EmitNoise(noiseRadius);
        }

        private void EmitNoise(float radius)
        {
            if (_listeners == null)
                return;

            foreach (Perception listener in _listeners)
            {
                if (listener == null || !listener.isActiveAndEnabled)
                    continue;

                listener.OnNoise(transform.position, radius);
            }
        }
    }
}
