
using UnityEngine;
using Lab01.AI;

namespace Lab01.BT
{
    /// <summary>
    /// Behavior Tree для управления NPC-стражником.
    /// Использует общие действия из GuardActions.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(GuardActions))]
    public sealed class GuardBT : MonoBehaviour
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

        private Node _root;

        private float _visibleTimer;
        private float _lostTargetTimer;
        private float _searchTimer;

        private bool _confirmedPlayer;
        private bool _searchStarted;
        private bool _searchDestinationReached;

        private Vector3 _searchTarget;

        private void Awake()
        {
            if (actions == null)
                actions = GetComponent<GuardActions>();
        }

        private void Start()
        {
            if (actions == null)
            {
                Debug.LogError(
                    "[BT] GuardActions component is missing.",
                    this
                );

                enabled = false;
                return;
            }

            BuildTree();
        }

        private void Update()
        {
            if (_root == null)
                return;

            _root.Tick();
        }

        /// <summary>
        /// Создание дерева поведения.
        /// </summary>
        private void BuildTree()
        {
            _root = new Selector(

                // Приоритет 1: обнаружение и преследование
                new Sequence(
                    new Condition(() => actions.CanSeePlayer),
                    new Action(HandleVisiblePlayer)
                ),

                // Приоритет 2: потеря игрока и поиск
                new Sequence(
                    new Condition(() => _confirmedPlayer),
                    new Action(HandleLostTarget)
                ),

                // Приоритет 3: обычный патруль
                new Action(Patrol)
            );

            Debug.Log("[BT] Behavior Tree initialized.", this);
        }

        /// <summary>
        /// Обработка обнаруженного игрока
        /// </summary>
        private Status HandleVisiblePlayer()
        {
            // Первое обнаружение: подтверждаем видимость
            if (!_confirmedPlayer)
            {
                actions.StopAndFacePlayer();

                _visibleTimer += Time.deltaTime;

                SetState(GuardState.Alert);

                if (_visibleTimer < alertConfirmationTime)
                    return Status.Running;

                _confirmedPlayer = true;
            }

            // Игрок снова обнаружен после потери
            _lostTargetTimer = 0f;
            _searchTimer = 0f;
            _searchStarted = false;
            _searchDestinationReached = false;

            // Если игрок рядом, атакуем
            if (actions.IsInAttackRange)
            {
                SetState(GuardState.Attack);
                actions.Attack();
            }
            else
            {
                SetState(GuardState.Chase);
                actions.ChasePlayer();
            }

            return Status.Running;
        }

        /// <summary>
        /// Обработка потери игрока
        /// </summary>
        private Status HandleLostTarget()
        {
            // Этап 1: продолжаем движение к последней
            // известной позиции в течение 3 секунд
            if (!_searchStarted)
            {
                _lostTargetTimer += Time.deltaTime;

                actions.MoveToLastKnownPosition();

                SetState(GuardState.Chase);

                if (_lostTargetTimer >= lostTargetTime)
                {
                    _searchStarted = true;
                    _searchTimer = 0f;

                    _searchTarget = actions.LastKnownPosition;

                    _searchDestinationReached = false;

                    Debug.Log(
                        "[BT] Target lost. Starting search.",
                        this
                    );
                }

                return Status.Running;
            }

            // Этап 2: поиск в районе последней известной позиции.
            _searchTimer += Time.deltaTime;

            SetState(GuardState.Search);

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
                actions.Stop();
            }

            // Поиск завершён.
            if (_searchTimer >= searchDuration)
            {
                Debug.Log(
                    "[BT] Search timeout. Returning to patrol.",
                    this
                );

                ResetTargetMemory();

                actions.Stop();

                SetState(GuardState.Patrol);

                return Status.Failure;
            }

            return Status.Running;
        }

        /// <summary>
        /// Обычное патрулирование.
        /// </summary>
        private Status Patrol()
        {
            // Если игрок не успел подтвердить обнаружение,
            // начинаем наблюдение заново при следующей встрече
            if (!_confirmedPlayer)
                _visibleTimer = 0f;

            actions.Patrol();

            SetState(GuardState.Patrol);

            return Status.Running;
        }

        /// <summary>
        /// Сброс информации о потерянной цели.
        /// </summary>
        private void ResetTargetMemory()
        {
            _confirmedPlayer = false;

            _visibleTimer = 0f;
            _lostTargetTimer = 0f;
            _searchTimer = 0f;

            _searchStarted = false;
            _searchDestinationReached = false;
        }

        /// <summary>
        /// Смена текущего отображаемого состояния.
        /// </summary>
        private void SetState(GuardState next)
        {
            if (State == next)
                return;

            Debug.Log(
                $"[BT] {State} -> {next} | Time: {Time.time:F2}s",
                this
            );

            State = next;
        }
    }
}
