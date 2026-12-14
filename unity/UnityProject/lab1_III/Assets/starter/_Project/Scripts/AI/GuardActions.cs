
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.Events;

namespace Lab01.AI
{
    /// <summary>
    /// Общие действия NPC, используемые FSM и Behavior Tree.
    /// Компонент не принимает самостоятельных решений.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class GuardActions : MonoBehaviour
    {
        private enum DestinationMode
        {
            None,
            Patrol,
            Chase,
            Search,
            Custom
        }

        [Header("References")]
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private Perception perception;
        [SerializeField] private Transform[] waypoints;

        [Header("Movement")]
        [SerializeField, Min(0.1f)]
        private float waypointReachDistance = 0.5f;

        [SerializeField, Min(0.1f)]
        private float destinationRefreshInterval = 0.2f;

        [SerializeField, Min(0.01f)]
        private float destinationUpdateThreshold = 0.5f;

        [SerializeField, Min(0.1f)]
        private float destinationSampleDistance = 2f;

        [SerializeField, Min(1f)]
        private float rotationSpeed = 360f;

        [Header("Combat")]
        [SerializeField, Min(0.1f)]
        private float attackRange = 1.5f;

        [SerializeField, Min(0.1f)]
        private float attackCooldown = 1f;

        [SerializeField]
        private UnityEvent onAttack = new UnityEvent();

        private int _waypointIndex;
        private bool _patrolTargetAssigned;

        private bool _hasDestination;
        private Vector3 _lastRequestedDestination;
        private float _nextDestinationRefreshTime;
        private DestinationMode _destinationMode;

        private float _nextAttackTime;

        private bool _warnedMissingAgent;
        private bool _warnedOffNavMesh;
        private bool _warnedInvalidWaypoints;
        private bool _warnedInvalidDestination;

        public bool CanSeePlayer =>
            perception != null && perception.CanSeePlayer;

        public bool HeardNoise =>
            perception != null && perception.HeardNoise;

        public bool HasPlayer =>
            perception != null && perception.Player != null;

        public bool HasLastKnownPosition =>
            perception != null && perception.HasLastKnownPosition;

        public Vector3 LastKnownPosition =>
            perception != null
                ? perception.LastKnownPosition
                : transform.position;

        public Vector3 LastHeardPosition =>
            perception != null
                ? perception.LastHeardPosition
                : transform.position;

        public bool HasWaypoints =>
            waypoints != null && waypoints.Length > 0;

        public bool IsInAttackRange
        {
            get
            {
                if (!HasPlayer)
                    return false;

                Vector3 npcPosition = transform.position;
                Vector3 playerPosition = perception.Player.position;

                // Для проверки дистанции не учитываем разницу по высоте.
                npcPosition.y = 0f;
                playerPosition.y = 0f;

                return Vector3.Distance(npcPosition, playerPosition)
                       <= attackRange;
            }
        }

        public bool HasReachedDestination
        {
            get
            {
                if (!HasUsableAgent())
                    return false;

                if (!_hasDestination)
                    return true;

                if (agent.pathPending)
                    return false;

                float remainingDistance = agent.remainingDistance;

                if (float.IsInfinity(remainingDistance) ||
                    float.IsNaN(remainingDistance))
                {
                    return false;
                }

                float tolerance = Mathf.Max(
                    waypointReachDistance,
                    agent.stoppingDistance
                );

                return remainingDistance <= tolerance;
            }
        }

        private void Awake()
        {
            if (agent == null)
                agent = GetComponent<NavMeshAgent>();

            if (perception == null)
                perception = GetComponent<Perception>();
        }

        /// <summary>
        /// Перемещение по последовательности точек патрулирования.
        /// </summary>
        public void Patrol()
        {
            if (!HasUsableAgent())
                return;

            if (!HasWaypoints)
            {
                WarnAboutWaypoints();
                StopAgent();
                return;
            }

            // Пока NPC не достиг текущей точки, продолжаем движение.
            if (_patrolTargetAssigned && !HasReachedDestination)
                return;

            // Выбираем следующую существующую точку.
            for (int i = 0; i < waypoints.Length; i++)
            {
                Transform waypoint = waypoints[_waypointIndex];

                _waypointIndex =
                    (_waypointIndex + 1) % waypoints.Length;

                if (waypoint == null)
                    continue;

                if (SetDestination(
                    waypoint.position,
                    DestinationMode.Patrol,
                    true))
                {
                    _patrolTargetAssigned = true;
                    _warnedInvalidWaypoints = false;
                    return;
                }
            }

            WarnAboutWaypoints();
            StopAgent();
        }

        /// <summary>
        /// Преследование игрока.
        /// Позиция цели периодически обновляется.
        /// </summary>
        public void ChasePlayer()
        {
            if (!HasUsableAgent())
                return;

            if (!HasPlayer)
            {
                Stop();
                return;
            }

            _patrolTargetAssigned = false;

            SetDestination(
                perception.Player.position,
                DestinationMode.Chase,
                false
            );
        }

        /// <summary>
        /// Перемещение к последней известной позиции игрока.
        /// </summary>
        public void MoveToLastKnownPosition()
        {
            if (!HasUsableAgent())
                return;

            if (!HasLastKnownPosition)
            {
                Stop();
                return;
            }

            _patrolTargetAssigned = false;

            SetDestination(
                LastKnownPosition,
                DestinationMode.Search,
                false
            );
        }

        /// <summary>
        /// Перемещение к произвольной позиции.
        /// </summary>
        public void MoveToPosition(Vector3 position)
        {
            if (!HasUsableAgent())
                return;

            _patrolTargetAssigned = false;

            SetDestination(
                position,
                DestinationMode.Custom,
                false
            );
        }

        /// <summary>
        /// Остановка движения
        /// </summary>
        public void Stop()
        {
            StopAgent();
        }

        /// <summary>
        /// Остановка движения и поворот в сторону игрока
        /// </summary>
        public void StopAndFacePlayer()
        {
            if (!HasUsableAgent())
                return;

            if (!agent.isStopped || _hasDestination)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            _hasDestination = false;
            _destinationMode = DestinationMode.None;
            _patrolTargetAssigned = false;

            agent.updateRotation = false;

            FacePlayer();
        }

        /// <summary>
        /// Поворот NPC к игроку
        /// </summary>
        public void FacePlayer()
        {
            if (!HasPlayer)
                return;

            Vector3 direction =
                perception.Player.position - transform.position;

            direction.y = 0f;

            if (direction.sqrMagnitude < 0.0001f)
                return;

            Quaternion targetRotation =
                Quaternion.LookRotation(direction);

            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                rotationSpeed * Time.deltaTime
            );
        }

        /// <summary>
        /// Выполнение атаки с заданным интервалом.
        /// Само нанесение урона подключается через UnityEvent.
        /// </summary>
        public void Attack()
        {
            StopAndFacePlayer();

            if (!IsInAttackRange)
                return;

            if (Time.time < _nextAttackTime)
                return;

            _nextAttackTime = Time.time + attackCooldown;

            onAttack?.Invoke();

            Debug.Log("[Guard] Attack performed.", this);
        }

        private bool SetDestination(
            Vector3 requestedPosition,
            DestinationMode mode,
            bool forceUpdate)
        {
            if (!HasUsableAgent())
                return false;

            // Убеждаемся, что цель находится на NavMesh.
            if (!NavMesh.SamplePosition(
                requestedPosition,
                out NavMeshHit hit,
                destinationSampleDistance,
                agent.areaMask))
            {
                if (!_warnedInvalidDestination)
                {
                    Debug.LogWarning(
                        "[Guard] Cannot find a nearby NavMesh position.",
                        this
                    );

                    _warnedInvalidDestination = true;
                }

                return false;
            }

            _warnedInvalidDestination = false;

            Vector3 destination = hit.position;

            bool modeChanged = mode != _destinationMode;

            bool targetMoved =
                !_hasDestination ||
                (destination - _lastRequestedDestination).sqrMagnitude
                >= destinationUpdateThreshold *
                   destinationUpdateThreshold;

            bool updateRequired =
                forceUpdate ||
                modeChanged ||
                !_hasDestination ||
                (targetMoved &&
                 Time.time >= _nextDestinationRefreshTime);

            if (!updateRequired)
            {
                if (agent.isStopped)
                    agent.isStopped = false;

                return true;
            }

            agent.isStopped = false;
            agent.updateRotation = true;

            if (!agent.SetDestination(destination))
                return false;

            _lastRequestedDestination = destination;
            _hasDestination = true;
            _destinationMode = mode;

            _nextDestinationRefreshTime =
                Time.time + destinationRefreshInterval;

            return true;
        }

        private bool HasUsableAgent()
        {
            if (agent == null)
            {
                if (!_warnedMissingAgent)
                {
                    Debug.LogError(
                        "[Guard] NavMeshAgent is missing.",
                        this
                    );

                    _warnedMissingAgent = true;
                }

                return false;
            }

            if (!agent.enabled)
                return false;

            if (!agent.isOnNavMesh)
            {
                if (!_warnedOffNavMesh)
                {
                    Debug.LogWarning(
                        "[Guard] NPC is not placed on NavMesh.",
                        this
                    );

                    _warnedOffNavMesh = true;
                }

                return false;
            }

            _warnedOffNavMesh = false;
            return true;
        }

        private void StopAgent()
        {
            if (agent == null || !agent.enabled || !agent.isOnNavMesh)
                return;

            if (!agent.isStopped || _hasDestination)
            {
                agent.isStopped = true;
                agent.ResetPath();
            }

            agent.updateRotation = true;

            _hasDestination = false;
            _destinationMode = DestinationMode.None;
            _patrolTargetAssigned = false;
        }

        private void WarnAboutWaypoints()
        {
            if (_warnedInvalidWaypoints)
                return;

            Debug.LogWarning(
                "[Guard] No valid patrol waypoints assigned.",
                this
            );

            _warnedInvalidWaypoints = true;
        }
    }
}
