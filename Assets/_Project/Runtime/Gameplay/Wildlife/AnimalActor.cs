using System;
using Assign;
using TLN.Application.GameStates;
using TLN.Application.Localization;
using TLN.Application.Notifications;
using TLN.Core.Logging;
using TLN.Core.Validation;
using TLN.Gameplay.Player;
using TLN.Gameplay.Survival;
using UnityEngine;
using UnityEngine.AI;
using VContainer;

namespace TLN.Gameplay.Wildlife
{
    [RequireComponent(typeof(NavMeshAgent))]
    public sealed class AnimalActor : MonoBehaviour
    {
        private const float RemainingDistanceThreshold = 0.5f;
        private const float DirectionSqrEpsilon = 0.001f;
        private const float MovingVelocitySqrThreshold = 0.02f;
        private const float AnimationRefreshInterval = 0.1f;
        private const float FleeRepathInterval = 0.3f;
        private const float ChaseRepathInterval = 0.2f;
        private const float AttackAnimationLockSeconds = 0.95f;
        private const string FurNameFragment = "fur";
        private const string HairNameFragment = "hair";
        private const int MaxNavMeshAttempts = 12;
        private const float StuckSecondsBeforeGivingUp = 1.5f;
        private const float StuckVelocitySqrThreshold = 0.01f;
        private const float ArrivalMargin = 0.2f;
        private const float RestMinFactor = 0.6f;
        private const float RestMaxFactor = 1.4f;
        private const float RabbitHopSpeedFactor = 0.7f;
        private const float RabbitHopMinDistance = 1.5f;
        private const float RabbitHopMaxDistance = 4f;
        private const float WolfMinWanderDistance = 5f;
        private const float AttackTurnDegreesPerSecond = 540f;
        private const float MinLocomotionAnimSpeed = 0.45f;
        private const float MaxLocomotionAnimSpeed = 1.5f;

        [Header("Definition")]
        [SerializeField][Required] private AnimalDefinition _definition;

        [Header("Behavior")]
        [SerializeField] private bool _useInternalDecisionLogic = true;

        [Header("Animation")]
        [SerializeField][Assign] private AnimalAnimationController _animationController;

        [Header("Debug")]
        [SerializeField] private bool _drawDebug;

        [Header("Navigation")]
        [SerializeField][Assign] private NavMeshAgent _agent;

		private IGameStateMachine _gameStateMachine;
		private ISurvivalService _survivalService;
		private INotificationService _notificationService;
		private WildlifeTargetService _targetService;

		private Vector3 _homePosition;
        private AnimalStateId _state = AnimalStateId.None;
        private float _nextDecisionTime;
        private float _nextAttackTime;
        private float _nextFleeTime;
        private float _nextChaseTime;
        private float _nextAnimationTime;
        private float _attackAnimationLockUntil;
        private bool _hasWanderTarget;
        private float _stuckSeconds;

        private bool _isDead;
		private Transform _playerTransform;
		private float _sqrFleeRadius;
		private float _sqrDetectionRadius;
		private float _sqrChargeRadius;
		private float _sqrAttackDistance;

        public AnimalDefinition Definition => _definition;
        public AnimalStateId State => _state;
        public bool IsDead => _isDead;

        public bool HasPlayerTarget => GetPlayer() != null;

		[Inject]
		public void Construct(
			IGameStateMachine gameStateMachine,
			ISurvivalService survivalService,
			INotificationService notificationService,
			WildlifeTargetService targetService)
		{
			_gameStateMachine = gameStateMachine;
			_survivalService = survivalService;
			_notificationService = notificationService;
			_targetService = targetService;
		}

        private void Awake()
        {
            _homePosition = transform.position;

            if (_definition != null)
            {
                _sqrFleeRadius = _definition.FleeRadius * _definition.FleeRadius;
                _sqrDetectionRadius = _definition.DetectionRadius * _definition.DetectionRadius;
                _sqrChargeRadius = _definition.ChargeRadius * _definition.ChargeRadius;
                _sqrAttackDistance = _definition.AttackDistance * _definition.AttackDistance;

                if (_definition.Species == AnimalSpeciesId.Wolf)
                {
                    DisableWolfFurRenderers();
                }
            }

            ApplyDefinitionToAgent();
            ApplyState(AnimalStateId.Idle);
        }

        private void Update()
        {
            float currentTime = UnityEngine.Time.time;

            if (_isDead)
            {
                StopMovement();
                RefreshAnimation();
                return;
            }

            if (_gameStateMachine != null && !_gameStateMachine.IsCurrent(GameStateId.Playing))
            {
                StopMovement();
                return;
            }

            if (_definition == null)
            {
                StopMovement();
                return;
            }

            if (!_useInternalDecisionLogic)
            {
                RefreshAnimationIfNeeded(currentTime);
                return;
            }

            PlayerRoot player = GetPlayer();
            _playerTransform = player != null ? player.transform : null;

            if (IsAttackAnimationLocked(currentTime))
            {
                HoldAttackPose();
                RefreshAnimationIfNeeded(currentTime);
                return;
            }

            if (_agent != null && _agent.enabled && _agent.isOnNavMesh && _agent.isStopped)
            {
                _agent.isStopped = false;
            }

            switch (_definition.Species)
            {
                case AnimalSpeciesId.Rabbit:
                    TickRabbit(player);
                    break;

                case AnimalSpeciesId.Wolf:
                    TickWolf(player);
                    break;
            }

            RefreshAnimationIfNeeded(currentTime);
        }

        private PlayerRoot GetPlayer()
        {
			return _targetService?.GetClosestPlayer(transform.position);
        }

        private void TickRabbit(PlayerRoot player)
        {
            if (TryGetPlayerDistanceSqr(player, out float sqrDist) &&
                ShouldRabbitFlee(sqrDist))
            {
                FleeFrom(_playerTransform.position);
                return;
            }

            Wander();
        }

        private void TickWolf(PlayerRoot player)
        {
            if (!TryGetPlayerDistanceSqr(player, out float sqrDist))
            {
                Wander();
                return;
            }

            if (sqrDist <= _sqrAttackDistance)
            {
                AttackPlayer();
                return;
            }

            if (sqrDist <= _sqrDetectionRadius)
            {
                ApproachPlayer(_playerTransform.position, sqrDist);
                return;
            }

            Wander();
        }

        private bool TryGetPlayerDistanceSqr(
            PlayerRoot player,
            out float sqrDistance)
        {
            if (player == null)
            {
                _playerTransform = null;
                sqrDistance = float.MaxValue;
                return false;
            }

            _playerTransform = player.transform;
            sqrDistance = (transform.position - _playerTransform.position).sqrMagnitude;
            return true;
        }

        private bool ShouldRabbitFlee(float sqrDistance)
        {
            float sqrRadius = _state == AnimalStateId.Flee
                ? _sqrDetectionRadius
                : _sqrFleeRadius;

            return sqrDistance <= sqrRadius;
        }

        private void Wander()
        {
            if (!CanRunBehavior())
            {
                return;
            }

            float currentTime = UnityEngine.Time.time;

            if (IsAttackAnimationLocked(currentTime))
            {
                HoldAttackPose();
                return;
            }

            if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh)
            {
                return;
            }

            if (currentTime < _nextDecisionTime)
            {
                // Resting between walks: stand still like a real animal would.
                return;
            }

            if (_hasWanderTarget)
            {
                if (!HasFinishedWanderMove())
                {
                    return;
                }

                // Arrived: stop, then rest for a while before choosing the next spot.
                _hasWanderTarget = false;
                _stuckSeconds = 0f;

                if (_agent.hasPath)
                {
                    _agent.ResetPath();
                }

                ApplyState(AnimalStateId.Idle);
                _nextDecisionTime = currentTime + GetRestSeconds();
                return;
            }

            Vector3 targetPosition = PickWanderTarget();

            ResumeAgent();
            ApplyState(AnimalStateId.Wander);

            _agent.speed = GetWanderSpeed();
            _hasWanderTarget = true;
            _stuckSeconds = 0f;
            _agent.SetDestination(targetPosition);
        }

        private bool HasFinishedWanderMove()
        {
            if (_agent.pathPending)
            {
                return false;
            }

            if (!_agent.hasPath)
            {
                return true;
            }

            // stoppingDistance can be larger than the old fixed threshold, in which case the
            // agent halts before "remainingDistance <= threshold" ever becomes true.
            float arrivalDistance = Mathf.Max(
                RemainingDistanceThreshold,
                _agent.stoppingDistance + ArrivalMargin);

            if (_agent.remainingDistance <= arrivalDistance)
            {
                return true;
            }

            // Blocked or stopped for some reason: do not wait forever.
            if (_agent.velocity.sqrMagnitude < StuckVelocitySqrThreshold)
            {
                _stuckSeconds += UnityEngine.Time.deltaTime;
                return _stuckSeconds >= StuckSecondsBeforeGivingUp;
            }

            _stuckSeconds = 0f;
            return false;
        }

        private float GetRestSeconds()
        {
            return _definition.DecisionInterval * UnityEngine.Random.Range(RestMinFactor, RestMaxFactor);
        }

        private float GetWanderSpeed()
        {
            // Rabbits have no walk clip: they hop, so calm wandering is a relaxed hop, not a crawl.
            return _definition.Species == AnimalSpeciesId.Rabbit
                ? _definition.RunSpeed * RabbitHopSpeedFactor
                : _definition.WalkSpeed;
        }

        private Vector3 PickWanderTarget()
        {
            if (_definition.Species == AnimalSpeciesId.Rabbit)
            {
                return FindRabbitHopPoint();
            }

            for (int i = 0; i < MaxNavMeshAttempts; i++)
            {
                Vector3 candidate = FindRandomNavMeshPoint(_homePosition, _definition.WanderRadius);
                Vector3 delta = candidate - transform.position;
                delta.y = 0f;

                if (delta.sqrMagnitude >= WolfMinWanderDistance * WolfMinWanderDistance)
                {
                    return candidate;
                }
            }

            return FindRandomNavMeshPoint(_homePosition, _definition.WanderRadius);
        }

        private Vector3 FindRabbitHopPoint()
        {
            for (int i = 0; i < MaxNavMeshAttempts; i++)
            {
                Vector2 circle = UnityEngine.Random.insideUnitCircle.normalized;
                float distance = UnityEngine.Random.Range(RabbitHopMinDistance, RabbitHopMaxDistance);
                Vector3 direction = new Vector3(circle.x, 0f, circle.y);
                Vector3 candidate = transform.position + direction * distance;

                Vector3 fromHome = candidate - _homePosition;
                fromHome.y = 0f;

                if (fromHome.sqrMagnitude > _definition.WanderRadius * _definition.WanderRadius)
                {
                    // Too far from the burrow: hop back towards it instead.
                    Vector3 towardsHome = _homePosition - transform.position;
                    towardsHome.y = 0f;
                    candidate = transform.position + towardsHome.normalized * distance;
                }

                if (NavMesh.SamplePosition(candidate, out NavMeshHit hit, RabbitHopMaxDistance, NavMesh.AllAreas))
                {
                    return hit.position;
                }
            }

            return transform.position;
        }

        private void ResumeAgent()
        {
            if (_agent != null && _agent.enabled && _agent.isOnNavMesh && _agent.isStopped)
            {
                _agent.isStopped = false;
            }
        }

        private void FleeFrom(Vector3 threatPosition)
        {
            if (!CanRunBehavior())
            {
                return;
            }

            float currentTime = UnityEngine.Time.time;

            if (IsAttackAnimationLocked(currentTime))
            {
                HoldAttackPose();
                return;
            }

            if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh)
            {
                return;
            }

            ResumeAgent();
            _hasWanderTarget = false;
            ApplyState(AnimalStateId.Flee);
            _agent.speed = _definition.RunSpeed;

            if (currentTime < _nextFleeTime &&
                _agent.hasPath &&
                _agent.remainingDistance > RemainingDistanceThreshold)
            {
                return;
            }

            _nextFleeTime = currentTime + FleeRepathInterval;

            Vector3 direction =
                transform.position - threatPosition;

            direction.y = 0f;

            if (direction.sqrMagnitude <= DirectionSqrEpsilon)
            {
                direction = -transform.forward;
            }

            Vector3 targetPosition =
                transform.position + direction.normalized * _definition.FleeRadius;

            targetPosition =
                FindNearestNavMeshPoint(targetPosition, _definition.FleeRadius);

            _agent.SetDestination(targetPosition);
        }

        private void ApproachPlayer(
            Vector3 targetPosition,
            float sqrDistance)
        {
            if (!CanRunBehavior())
            {
                return;
            }

            bool shouldCharge = sqrDistance <= _sqrChargeRadius;

            MoveToTarget(
                targetPosition,
                shouldCharge ? AnimalStateId.Chase : AnimalStateId.Stalk,
                shouldCharge ? _definition.RunSpeed : _definition.WalkSpeed);
        }

        private void MoveToTarget(
            Vector3 targetPosition,
            AnimalStateId state,
            float speed)
        {
            float currentTime = UnityEngine.Time.time;

            if (IsAttackAnimationLocked(currentTime))
            {
                HoldAttackPose();
                return;
            }

            if (_agent == null || !_agent.enabled || !_agent.isOnNavMesh)
            {
                return;
            }

            ResumeAgent();
            _hasWanderTarget = false;
            ApplyState(state);

            _agent.speed = speed;

            if (currentTime < _nextChaseTime &&
                _agent.hasPath &&
                _agent.remainingDistance > RemainingDistanceThreshold)
            {
                return;
            }

            _nextChaseTime = currentTime + ChaseRepathInterval;
            _agent.SetDestination(targetPosition);
        }

        public void StopMovement()
        {
            if (_agent == null || !_agent.enabled)
            {
                ApplyState(AnimalStateId.Idle);
                return;
            }

            if (_agent.isOnNavMesh)
            {
                if (_agent.hasPath)
                {
                    _agent.ResetPath();
                }

                _agent.isStopped = true;
            }

            _hasWanderTarget = false;
            ApplyState(AnimalStateId.Idle);
        }

        public void AttackPlayer()
        {
            if (!CanRunBehavior())
            {
                return;
            }

            float currentTime = UnityEngine.Time.time;

            ApplyState(AnimalStateId.Attack);
            StopAgent();
            FacePlayer();
            RefreshAnimation();

            if (currentTime < _nextAttackTime)
            {
                return;
            }

            _nextAttackTime = currentTime + _definition.AttackCooldownSeconds;
            _attackAnimationLockUntil = currentTime + AttackAnimationLockSeconds;

            _animationController?.PlayAttack();

			ISurvivalService targetSurvivalService = GetTargetSurvivalService();

            if (targetSurvivalService == null)
            {
                TLNLogger.LogWarning(
                    "Wolf cannot damage player because SurvivalService is missing.",
                    this);

                return;
            }

            targetSurvivalService.DamageCondition(_definition.ConditionDamage);

            _notificationService?.Show(Loc.WolfAttack(_definition.ConditionDamage));
        }

        private bool CanRunBehavior()
        {
            if (_isDead || _definition == null)
            {
                return false;
            }

            if (_gameStateMachine != null &&
                !_gameStateMachine.IsCurrent(GameStateId.Playing))
            {
                StopMovement();
                return false;
            }

            return true;
        }

		private ISurvivalService GetTargetSurvivalService()
		{
			return _survivalService;
		}

        private void ApplyState(AnimalStateId state)
        {
            if (_state == state)
            {
                return;
            }

            _state = state;
        }

        private Vector3 FindRandomNavMeshPoint(
            Vector3 center,
            float radius)
        {
            for (int i = 0; i < MaxNavMeshAttempts; i++)
            {
                Vector3 randomDirection =
                    UnityEngine.Random.insideUnitSphere * radius;

                randomDirection.y = 0f;

                Vector3 candidate =
                    center + randomDirection;

                if (NavMesh.SamplePosition(
                    candidate,
                    out NavMeshHit hit,
                    radius,
                    NavMesh.AllAreas))
                {
                    return hit.position;
                }
            }

            return transform.position;
        }

        private Vector3 FindNearestNavMeshPoint(
            Vector3 position,
            float searchRadius)
        {
            if (NavMesh.SamplePosition(
                position,
                out NavMeshHit hit,
                searchRadius,
                NavMesh.AllAreas))
            {
                return hit.position;
            }

            return transform.position;
        }

        private void StopAgent()
        {
            if (_agent == null || !_agent.enabled)
            {
                return;
            }

            if (!_agent.isOnNavMesh)
            {
                return;
            }

            if (_agent.hasPath)
            {
                _agent.ResetPath();
            }

            _agent.isStopped = true;
        }

        private void HoldAttackPose()
        {
            ApplyState(AnimalStateId.Attack);
            StopAgent();
            FacePlayer();
        }

        private bool IsAttackAnimationLocked(float currentTime)
        {
            return currentTime < _attackAnimationLockUntil;
        }

        private void FacePlayer()
        {
            Transform playerTransform = GetPlayerTransform();

            if (playerTransform == null)
            {
                return;
            }

            Vector3 direction = playerTransform.position - transform.position;
            direction.y = 0f;

            if (direction.sqrMagnitude <= DirectionSqrEpsilon)
            {
                return;
            }

            Quaternion targetRotation = Quaternion.LookRotation(direction.normalized, Vector3.up);
            transform.rotation = Quaternion.RotateTowards(
                transform.rotation,
                targetRotation,
                AttackTurnDegreesPerSecond * UnityEngine.Time.deltaTime);
        }

        private void RefreshAnimationIfNeeded(float currentTime)
        {
            if (currentTime < _nextAnimationTime)
            {
                return;
            }

            RefreshAnimation();
            _nextAnimationTime = currentTime + AnimationRefreshInterval;
        }

        private void RefreshAnimation()
        {
            if (_animationController == null)
            {
                return;
            }

            bool isMoving =
                _state != AnimalStateId.Attack &&
                _agent != null &&
                _agent.enabled &&
                (
                    _agent.velocity.sqrMagnitude > MovingVelocitySqrThreshold ||
                    _agent.desiredVelocity.sqrMagnitude > MovingVelocitySqrThreshold
                );

            _animationController.ApplyMovementState(_state, isMoving);
            _animationController.SetLocomotionSpeed(GetLocomotionAnimationSpeed(isMoving));
        }

        // Scales the locomotion clip to the real speed of the agent so feet do not slide:
        // a creature walking slowly plays its gait slowly, one at full sprint plays it at full rate.
        private float GetLocomotionAnimationSpeed(bool isMoving)
        {
            if (!isMoving || _definition == null || _agent == null)
            {
                return 1f;
            }

            bool usesRunClip =
                _state == AnimalStateId.Flee ||
                _state == AnimalStateId.Chase ||
                _definition.Species == AnimalSpeciesId.Rabbit;

            float referenceSpeed = usesRunClip ? _definition.RunSpeed : _definition.WalkSpeed;

            if (referenceSpeed <= 0.01f)
            {
                return 1f;
            }

            float ratio = _agent.velocity.magnitude / referenceSpeed;
            return Mathf.Clamp(ratio, MinLocomotionAnimSpeed, MaxLocomotionAnimSpeed);
        }

        private void ApplyDefinitionToAgent()
        {
            if (_agent == null || _definition == null)
            {
                return;
            }

            _agent.speed = _definition.WalkSpeed;
            _agent.baseOffset = 0f;
        }

        private void DisableWolfFurRenderers()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>(true);

            for (int i = 0; i < renderers.Length; i++)
            {
                Renderer renderer = renderers[i];

                if (renderer == null || !IsWolfFurRenderer(renderer))
                {
                    continue;
                }

                renderer.enabled = false;
            }
        }

        private static bool IsWolfFurRenderer(Renderer renderer)
        {
            string objectName = renderer.gameObject.name;

            return objectName.IndexOf(FurNameFragment, StringComparison.OrdinalIgnoreCase) >= 0 ||
                   objectName.IndexOf(HairNameFragment, StringComparison.OrdinalIgnoreCase) >= 0;
        }

        private bool IsPlayerInsideRadius(float sqrRadius)
        {
            PlayerRoot player = GetPlayer();

            return TryGetPlayerDistanceSqr(player, out float sqrDistance) &&
                   sqrDistance <= sqrRadius;
        }

        private Transform GetPlayerTransform()
        {
            PlayerRoot player = GetPlayer();

            if (player != null)
            {
                _playerTransform = player.transform;
                return _playerTransform;
            }

            _playerTransform = null;
            return null;
        }

        public bool IsPlayerInsideDetectionRadius()
        {
            if (_definition == null)
            {
                return false;
            }

            return IsPlayerInsideRadius(_sqrDetectionRadius);
        }

        public bool IsPlayerInsideFleeRadius()
        {
            if (_definition == null)
            {
                return false;
            }

            return IsPlayerInsideRadius(
                _state == AnimalStateId.Flee
                    ? _sqrDetectionRadius
                    : _sqrFleeRadius);
        }

        public bool IsPlayerInsideAttackDistance()
        {
            if (_definition == null)
            {
                return false;
            }

            return IsPlayerInsideRadius(_sqrAttackDistance);
        }

        public void WanderAroundHome()
        {
            Wander();
        }

        public void FleeFromPlayer()
        {
            PlayerRoot player = GetPlayer();

            if (player == null)
            {
                Wander();
                return;
            }

            FleeFrom(player.transform.position);
        }

        public void ChasePlayer()
        {
            PlayerRoot player = GetPlayer();

            if (player == null)
            {
                Wander();
                return;
            }

            if (!TryGetPlayerDistanceSqr(player, out float sqrDistance))
            {
                Wander();
                return;
            }

            ApproachPlayer(player.transform.position, sqrDistance);
        }

        public void SetDead()
        {
            if (_isDead)
            {
                return;
            }

            _isDead = true;

            StopMovement();

            if (_agent != null)
            {
                _agent.enabled = false;
            }

            _animationController?.PlayDeath();
        }

        #if UNITY_EDITOR
        private void OnDrawGizmosSelected()
        {
            if (!_drawDebug || _definition == null)
            {
                return;
            }

            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, _definition.DetectionRadius);

            Gizmos.color = Color.red;
            Gizmos.DrawWireSphere(transform.position, _definition.AttackDistance);

            Gizmos.color = Color.cyan;
            Gizmos.DrawWireSphere(transform.position, _definition.WanderRadius);
        }
        #endif
    }
}
