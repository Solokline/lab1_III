
using UnityEngine;

namespace Lab01.AI
{
    /// <summary>
    /// Система восприятия NPC:
    /// зрение, слух и запоминание последней позиции игрока
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Perception : MonoBehaviour
    {
        [Header("Target")]
        [SerializeField] private Transform player;

        [Header("Vision")]
        [SerializeField, Min(0f)] private float viewDistance = 10f;
        [SerializeField, Range(0f, 180f)] private float fieldOfView = 120f;
        [SerializeField, Min(0f)] private float eyeHeight = 1.5f;
        [SerializeField, Min(0f)] private float targetHeight = 1f;
        [SerializeField] private LayerMask obstacles;

        [Header("Hearing")]
        [SerializeField, Min(0f)] private float hearingRadius = 6f;
        [SerializeField, Min(0.1f)] private float noiseMemoryDuration = 1.5f;

        public bool CanSeePlayer { get; private set; }
        public bool HeardNoise { get; private set; }

        public bool HasLastKnownPosition { get; private set; }
        public Vector3 LastKnownPosition { get; private set; }

        public Vector3 LastHeardPosition { get; private set; }

        public Transform Player => player;

        public float DistanceToPlayer
        {
            get
            {
                if (player == null)
                    return float.PositiveInfinity;

                return Vector3.Distance(transform.position, player.position);
            }
        }

        private float _noiseTimer;

        private void Update()
        {
            UpdateVision();
            UpdateHearing();
        }

        private void UpdateVision()
        {
            CanSeePlayer = false;

            if (player == null)
                return;

            Vector3 direction = player.position - transform.position;
            Vector3 horizontalDirection = direction;
            horizontalDirection.y = 0f;

            // Проверяем расстояние
            if (direction.magnitude > viewDistance)
                return;

            // Проверяем направление взгляда
            Vector3 forward = transform.forward;
            forward.y = 0f;

            if (horizontalDirection.sqrMagnitude > 0.0001f &&
                Vector3.Angle(forward, horizontalDirection) > fieldOfView * 0.5f)
            {
                return;
            }

            // Проверяем наличие препятствий между NPC и игроком
            Vector3 eyePosition =
                transform.position + Vector3.up * eyeHeight;

            Vector3 targetPosition =
                player.position + Vector3.up * targetHeight;

            Vector3 toTarget = targetPosition - eyePosition;
            float distance = toTarget.magnitude;

            if (obstacles.value != 0 &&
                Physics.Raycast(
                    eyePosition,
                    toTarget.normalized,
                    distance,
                    obstacles,
                    QueryTriggerInteraction.Ignore))
            {
                return;
            }

            CanSeePlayer = true;

            // Обновляем последнюю известную позицию
            LastKnownPosition = player.position;
            HasLastKnownPosition = true;
        }

        private void UpdateHearing()
        {
            if (_noiseTimer > 0f)
            {
                _noiseTimer -= Time.deltaTime;
                HeardNoise = _noiseTimer > 0f;
            }
            else
            {
                HeardNoise = false;
            }
        }

        /// <summary>
        /// Вызывается объектом или системой, создающей шум
        /// </summary>
        public void OnNoise(Vector3 at)
        {
            OnNoise(at, hearingRadius);
        }

        public void OnNoise(Vector3 at, float noiseRadius)
        {
            float distance = Vector3.Distance(transform.position, at);

            // Hearing Radius задаёт максимальную дальность слуха NPC
            float effectiveRadius = Mathf.Min(hearingRadius, noiseRadius);

            if (distance > effectiveRadius)
                return;

            HeardNoise = true;
            _noiseTimer = noiseMemoryDuration;
            LastHeardPosition = at;
        }

        private void OnDrawGizmosSelected()
        {
            Vector3 origin = transform.position + Vector3.up * eyeHeight;

            // Радиус слуха
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, hearingRadius);

            // Радиус зрения
            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, viewDistance);

            // Границы конуса зрения
            Vector3 leftDirection =
                Quaternion.Euler(0f, -fieldOfView * 0.5f, 0f)
                * transform.forward;

            Vector3 rightDirection =
                Quaternion.Euler(0f, fieldOfView * 0.5f, 0f)
                * transform.forward;

            Gizmos.color = Color.green;
            Gizmos.DrawRay(origin, leftDirection * viewDistance);
            Gizmos.DrawRay(origin, rightDirection * viewDistance);

            // Направление на игрока
            if (player != null)
            {
                Gizmos.color = CanSeePlayer ? Color.red : Color.gray;

                Gizmos.DrawLine(
                    origin,
                    player.position + Vector3.up * targetHeight);
            }

            // Последняя известная позиция игрока
            if (HasLastKnownPosition)
            {
                Gizmos.color = Color.magenta;
                Gizmos.DrawSphere(LastKnownPosition, 0.2f);
            }
        }
    }
}
