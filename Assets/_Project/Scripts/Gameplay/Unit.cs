using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// Runtime unit for the early combat slices.
    /// </summary>
    public class Unit : MonoBehaviour, ITickable, ITargetable
    {
        public Faction Faction { get; private set; }
        public GridCoord Position { get; private set; }
        public bool IsAlive { get; private set; }
        public int CurrentHp { get; private set; }

        private int _maxHp;
        private int _attack;
        private int _range;
        private int _attackCooldownMaxTicks;
        private int _moveCooldownMaxTicks;
        private int _attackMotionMaxTicks;
        private int _dieMotionMaxTicks;
        private int _cooldownTicks;
        private int _moveCooldownTicks;
        private int _attackMotionTicks;
        private int _dyingTicksRemaining;
        private UnitAnimator _animator;
        private bool _isVisualMoving;
        private Vector3 _visualMoveFrom;
        private Vector3 _visualMoveTo;
        private float _visualMoveElapsedSeconds;
        private float _visualMoveDurationSeconds;

        public void Initialize(
            Faction faction,
            GridCoord cell,
            int maxHp,
            int attack,
            int range,
            float attackIntervalSec,
            UnitAnimator animator,
            float moveSpeed = 0f)
        {
            Faction = faction;
            Position = cell;
            _maxHp = maxHp;
            CurrentHp = maxHp;
            _attack = attack;
            _range = range;
            IsAlive = true;
            _animator = animator;

            float tickSec = ResolveTickIntervalSeconds();
            _attackCooldownMaxTicks = Mathf.Max(1, Mathf.RoundToInt(attackIntervalSec / tickSec));
            _moveCooldownMaxTicks = moveSpeed > 0f
                ? Mathf.Max(1, Mathf.RoundToInt(1f / moveSpeed / tickSec))
                : 0;
            _attackMotionMaxTicks = ResolveMotionTicks(MotionType.Attack);
            _dieMotionMaxTicks = ResolveMotionTicks(MotionType.Die);
            _cooldownTicks = 0;
            _moveCooldownTicks = 0;
            _attackMotionTicks = 0;
            _dyingTicksRemaining = 0;
            _isVisualMoving = false;
            _visualMoveElapsedSeconds = 0f;
            _visualMoveDurationSeconds = 0f;
        }

        public void TakeDamage(int amount)
        {
            if (!IsAlive) return;

            CurrentHp -= amount;
            if (CurrentHp <= 0) Die();
        }

        public void Tick(int tickNumber)
        {
            if (!IsAlive)
            {
                TickDying();
                return;
            }

            if (_cooldownTicks > 0) _cooldownTicks--;
            if (_moveCooldownTicks > 0) _moveCooldownTicks--;
            TickAttackMotion();

            var registry = UnitRegistry.Instance;
            if (registry == null) return;

            var target = Targeting.SelectNearest(Position, registry.AliveEnemiesOf(Faction));
            if (target == null)
            {
                TryAdvanceLane(registry);
                return;
            }

            if (Position.ChebyshevDistanceTo(target.Position) > _range)
            {
                TryAdvanceLane(registry);
                return;
            }

            if (_cooldownTicks > 0) return;

            var victim = target as Unit;
            if (victim == null) return;

            victim.TakeDamage(_attack);
            _animator?.PlayMotion(MotionType.Attack);
            _cooldownTicks = _attackCooldownMaxTicks;
            _attackMotionTicks = _attackMotionMaxTicks;
        }

        private void OnEnable()
        {
            UnitRegistry.Instance?.Register(this);
            TickManager.Instance?.Register(this);
        }

        private void OnDisable()
        {
            UnitRegistry.Instance?.Unregister(this);
            TickManager.Instance?.Unregister(this);
        }

        private void Update()
        {
            AdvanceVisualMove(Time.deltaTime);
        }

        private void TickDying()
        {
            if (_dyingTicksRemaining <= 0) return;

            _dyingTicksRemaining--;
            if (_dyingTicksRemaining != 0) return;

            if (Application.isPlaying)
                Destroy(gameObject);
            else
                DestroyImmediate(gameObject);
        }

        private void TickAttackMotion()
        {
            if (_attackMotionTicks <= 0) return;

            _attackMotionTicks--;
            if (_attackMotionTicks == 0) _animator?.PlayMotion(MotionType.Idle);
        }

        private void TryAdvanceLane(UnitRegistry registry)
        {
            if (_moveCooldownMaxTicks <= 0 || _moveCooldownTicks > 0) return;

            int stepCol = Faction == Faction.Enemy ? -1 : 1;
            var next = new GridCoord(Position.col + stepCol, Position.row);
            if (Board.Instance != null && !Board.Instance.IsInBounds(next))
            {
                TryResolveBoardExit(next);
                return;
            }

            if (registry != null && registry.IsCellOccupied(next, this)) return;

            SetPosition(next, smoothVisual: true);
            _animator?.SetFacing(stepCol >= 0);
            _animator?.PlayMotion(MotionType.Walk);
            _moveCooldownTicks = _moveCooldownMaxTicks;
        }

        private void TryResolveBoardExit(GridCoord next)
        {
            if (Faction != Faction.Enemy || next.col >= 0) return;

            var fortress = Fortress.Instance;
            if (fortress == null) return;

            fortress.TakeDamage(_attack);
            ExitBoard();
        }

        private void SetPosition(GridCoord cell, bool smoothVisual = false)
        {
            Position = cell;
            var board = Board.Instance;
            if (board == null) return;

            var world = board.CellToWorld(cell);
            if (smoothVisual)
            {
                BeginVisualMove(world);
            }
            else
            {
                StopVisualMove();
                transform.position = world;
            }
        }

        private void ExitBoard()
        {
            StopVisualMove();
            IsAlive = false;
            _dyingTicksRemaining = 1;
        }

        private void Die()
        {
            StopVisualMove();
            IsAlive = false;
            _animator?.PlayMotion(MotionType.Die);
            _dyingTicksRemaining = Mathf.Max(1, _dieMotionMaxTicks);
        }

        private void BeginVisualMove(Vector3 destination)
        {
            _visualMoveFrom = transform.position;
            _visualMoveTo = destination;
            _visualMoveElapsedSeconds = 0f;
            _visualMoveDurationSeconds = Mathf.Max(ResolveTickIntervalSeconds(), _moveCooldownMaxTicks * ResolveTickIntervalSeconds());
            _isVisualMoving = true;
        }

        private void StopVisualMove()
        {
            _isVisualMoving = false;
            _visualMoveElapsedSeconds = 0f;
            _visualMoveDurationSeconds = 0f;
        }

        private void AdvanceVisualMove(float deltaSeconds)
        {
            if (!_isVisualMoving) return;

            _visualMoveElapsedSeconds += Mathf.Max(0f, deltaSeconds);
            float t = _visualMoveDurationSeconds > 0f
                ? Mathf.Clamp01(_visualMoveElapsedSeconds / _visualMoveDurationSeconds)
                : 1f;

            float eased = t * t * (3f - 2f * t);
            transform.position = Vector3.LerpUnclamped(_visualMoveFrom, _visualMoveTo, eased);

            if (t < 1f) return;

            transform.position = _visualMoveTo;
            StopVisualMove();
            if (_animator != null && _animator.CurrentMotion == MotionType.Walk)
            {
                _animator.PlayMotion(MotionType.Idle);
            }
        }

        private int ResolveMotionTicks(MotionType motion)
        {
            if (_animator == null) return 0;

            var cfg = GameData.Manifest?.motionConfig;
            if (cfg == null) return 0;
            return cfg.TryGetRange(motion, out var range) ? range.frameCount : 0;
        }

        private static float ResolveTickIntervalSeconds()
        {
            var cfg = GameData.Manifest?.gameConfig;
            return cfg != null ? cfg.tickIntervalMs / 1000f : 0.05f;
        }

    }
}
