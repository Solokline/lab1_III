
using UnityEngine;

namespace Lab01.AI
{
    /// <summary>
    /// Конечный автомат управления NPC.
    /// Использует общие действия из GuardActions.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GuardActions))]
    public sealed class GuardFSM : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private GuardActions actions;

        [Header("Timers")]
        [SerializeField, Min(0f)]
        private float alertConfirmationTime = 1f;

        [SerializeField, Min(0f)]
        private float lostTargetTime = 3f;

        [SerializeField, Min(0f)]
        private float searchDuration = 10f;

        public GuardState State { get; private set; }
            = GuardState.Patrol;

        private float _alertTimer;
        private float _lostTargetTimer;
        private float _searchTimer;

        private Vector3 _searchTarget;
        private bool _searchDestinationReached;

        private void Awake()
        {
            if (actions == null)
                actions = GetComponent<GuardActions>();
        }

        private void Update()
        {
            if (actions == null)
                return;

            switch (State)
            {
                case GuardState.Patrol:
                    Patrol();
                    break;

                case GuardState.Alert:
                    Alert();
                    break;

                case GuardState.Chase:
                    Chase();
                    break;

                case GuardState.Attack:
                    Attack();
                    break;

                case GuardState.Search:
                    Search();
                    break;
            }
        }

        /// <summary>
        /// Патрулирование территории.
        /// </summary>
        private void Patrol()
        {
            actions.Patrol();

            // Обнаружение игрока имеет приоритет.
            if (actions.CanSeePlayer)
            {
                _alertTimer = 0f;
                Transition(GuardState.Alert);
                return;
            }
        }

        /// <summary>
        /// Подтверждение обнаружения игрока.
        /// </summary>
        private void Alert()
        {
            if (!actions.CanSeePlayer)
            {
                _alertTimer = 0f;
                Transition(GuardState.Patrol);
                return;
            }

            actions.StopAndFacePlayer();

            _alertTimer += Time.deltaTime;

            if (_alertTimer >= alertConfirmationTime)
            {
                _lostTargetTimer = 0f;
                Transition(GuardState.Chase);
            }
        }

        /// <summary>
        /// Преследование игрока.
        /// </summary>
        private void Chase()
        {
            if (actions.CanSeePlayer)
            {
                _lostTargetTimer = 0f;

                // Игрок находится в зоне атаки.
                if (actions.IsInAttackRange)
                {
                    Transition(GuardState.Attack);
                    return;
                }

                actions.ChasePlayer();
                return;
            }

            // Игрок временно потерян из поля зрения.
            _lostTargetTimer += Time.deltaTime;

            if (actions.HasLastKnownPosition)
            {
                actions.MoveToLastKnownPosition();
            }
            else
            {
                actions.Stop();
            }

            // Если игрок не обнаружен достаточно долго,
            // переходим к поиску.
            if (_lostTargetTimer >= lostTargetTime)
            {
                Vector3 target = actions.HasLastKnownPosition
                    ? actions.LastKnownPosition
                    : transform.position;

                BeginSearch(target);
            }
        }

        /// <summary>
        /// Атака игрока.
        /// </summary>
        private void Attack()
        {
            if (actions.CanSeePlayer)
            {
                _lostTargetTimer = 0f;

                // Игрок вышел из зоны атаки.
                if (!actions.IsInAttackRange)
                {
                    Transition(GuardState.Chase);
                    actions.ChasePlayer();
                    return;
                }

                actions.Attack();
                return;
            }

            // Если игрок скрылся, продолжаем движение
            // к последней известной позиции.
            _lostTargetTimer += Time.deltaTime;

            if (actions.HasLastKnownPosition)
            {
                actions.MoveToLastKnownPosition();
            }
            else
            {
                actions.Stop();
            }

            if (_lostTargetTimer >= lostTargetTime)
            {
                BeginSearch(actions.LastKnownPosition);
            }
        }

        /// <summary>
        /// Поиск игрока в районе последней известной позиции.
        /// </summary>
        private void Search()
        {
            // Игрок снова обнаружен.
            if (actions.CanSeePlayer)
            {
                _lostTargetTimer = 0f;
                Transition(GuardState.Chase);
                return;
            }

            _searchTimer += Time.deltaTime;

            if (!_searchDestinationReached)
            {
                actions.MoveToPosition(_searchTarget);

                if (actions.HasReachedDestination)
                {
                    actions.Stop();
                    _searchDestinationReached = true;
                }
            }
            else
            {
                // NPC достиг последней известной позиции
                // и продолжает обследование территории.
                actions.Stop();
            }

            // Время поиска истекло.
            if (_searchTimer >= searchDuration)
            {
                Transition(GuardState.Patrol);
            }
        }

        /// <summary>
        /// Начало поиска в указанной точке.
        /// </summary>
        private void BeginSearch(Vector3 target)
        {
            _searchTarget = target;

            _searchTimer = 0f;
            _lostTargetTimer = 0f;

            _searchDestinationReached = false;

            Transition(GuardState.Search);
        }

        /// <summary>
        /// Переключение состояния FSM.
        /// </summary>
        private void Transition(GuardState next)
        {
            if (State == next)
                return;

            Debug.Log(
                $"[FSM] {State} -> {next} | Time: {Time.time:F2}s",
                this
            );

            State = next;
        }
    }
}
