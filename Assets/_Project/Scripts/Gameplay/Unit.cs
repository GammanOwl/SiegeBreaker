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
        private float _moveSecondsPerCell;
        private int _attackMotionMaxTicks;
        private int _dieMotionMaxTicks;
        private int _cooldownTicks;
        private int _moveCooldownTicks;
        private int _attackMotionTicks;
        private int _dyingTicksRemaining;
        private UnitAnimator _animator;
        private bool _isVisualMoving;
        private Vector3 _visualMoveTo;
        private float _visualMoveSpeedWorldPerSecond;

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
            _moveSecondsPerCell = moveSpeed > 0f ? 1f / moveSpeed : 0f;
            _moveCooldownMaxTicks = moveSpeed > 0f
                ? Mathf.Max(1, Mathf.RoundToInt(_moveSecondsPerCell / tickSec))
                : 0;
            _attackMotionMaxTicks = ResolveMotionTicks(MotionType.Attack);
            _dieMotionMaxTicks = ResolveMotionTicks(MotionType.Die);
            _cooldownTicks = 0;
            _moveCooldownTicks = 0;
            _attackMotionTicks = 0;
            _dyingTicksRemaining = 0;
            _isVisualMoving = false;
            _visualMoveSpeedWorldPerSecond = 0f;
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
                RefreshMotionState();
                return;
            }

            if (Position.ChebyshevDistanceTo(target.Position) > _range)
            {
                TryAdvanceLane(registry);
                RefreshMotionState();
                return;
            }

            StopVisualMove();
            if (_cooldownTicks > 0)
            {
                RefreshMotionState();
                return;
            }

            var victim = target as Unit;
            if (victim == null) return;

            victim.TakeDamage(_attack);
            _cooldownTicks = _attackCooldownMaxTicks;
            _attackMotionTicks = _attackMotionMaxTicks;
            _animator?.PlayMotion(MotionType.Attack);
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

            if (registry != null && registry.IsCellOccupied(next, this))
            {
                var blocker = FindAliveUnitAt(next, registry);
                if (blocker != null && blocker.Faction != Faction) return;
            }

            SetPosition(next, smoothVisual: true, ResolveLaneVisualDestination(next, stepCol, registry));
            _animator?.SetFacing(stepCol >= 0);
            _animator?.PlayMotionIfChanged(MotionType.Walk);
            _moveCooldownTicks = _moveCooldownMaxTicks;
        }

        private Unit FindAliveUnitAt(GridCoord cell, UnitRegistry registry)
        {
            if (registry == null) return null;

            var units = registry.All;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit == null || unit == this || !unit.IsAlive) continue;
                if (unit.Position.Equals(cell)) return unit;
            }

            return null;
        }

        private Vector3 ResolveLaneVisualDestination(GridCoord firstCell, int stepCol, UnitRegistry registry)
        {
            var board = Board.Instance;
            if (board == null) return transform.position;

            var destination = new GridCoord(stepCol > 0 ? board.Width - 1 : 0, firstCell.row);
            destination = ClampDestinationBeforeUnits(firstCell, destination, stepCol, registry);

            return board.CellToWorld(destination);
        }

        private GridCoord ClampDestinationBeforeUnits(GridCoord firstCell, GridCoord laneEnd, int stepCol, UnitRegistry registry)
        {
            if (registry == null) return laneEnd;

            var destination = laneEnd;
            var units = registry.All;
            for (int i = 0; i < units.Count; i++)
            {
                var unit = units[i];
                if (unit == null || unit == this || !unit.IsAlive) continue;
                if (unit.Faction == Faction) continue;
                if (unit.Position.row != firstCell.row) continue;
                if (!IsAhead(firstCell.col, unit.Position.col, stepCol)) continue;

                int stopCol = unit.Position.col - stepCol * Mathf.Max(1, _range);
                var stopCell = new GridCoord(stopCol, firstCell.row);
                if (!IsAheadOrSame(firstCell.col, stopCell.col, stepCol)) continue;

                if (IsCloserAlongLane(firstCell.col, stopCell.col, destination.col, stepCol))
                {
                    destination = stopCell;
                }
            }

            while (true)
            {
                var board = Board.Instance;
                if (board == null || board.IsInBounds(destination)) return destination;
                destination = new GridCoord(destination.col - stepCol, destination.row);
            }
        }

        private static bool IsAhead(int fromCol, int toCol, int stepCol) =>
            (toCol - fromCol) * stepCol > 0;

        private static bool IsAheadOrSame(int fromCol, int toCol, int stepCol) =>
            (toCol - fromCol) * stepCol >= 0;

        private static bool IsCloserAlongLane(int fromCol, int candidateCol, int currentCol, int stepCol) =>
            (candidateCol - fromCol) * stepCol < (currentCol - fromCol) * stepCol;

        private void TryResolveBoardExit(GridCoord next)
        {
            if (Faction != Faction.Enemy || next.col >= 0) return;

            var fortress = Fortress.Instance;
            if (fortress == null) return;

            fortress.TakeDamage(_attack);
            ExitBoard();
        }

        private void SetPosition(GridCoord cell, bool smoothVisual = false, Vector3? visualDestination = null)
        {
            Position = cell;
            var board = Board.Instance;
            if (board == null) return;

            var world = board.CellToWorld(cell);
            if (smoothVisual)
            {
                BeginVisualMove(visualDestination ?? world);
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
            _visualMoveTo = destination;
            _visualMoveSpeedWorldPerSecond = ResolveVisualMoveSpeedWorldPerSecond();
            _isVisualMoving = true;
        }

        private void StopVisualMove()
        {
            _isVisualMoving = false;
        }

        private void AdvanceVisualMove(float deltaSeconds)
        {
            if (!_isVisualMoving) return;

            float step = _visualMoveSpeedWorldPerSecond * Mathf.Max(0f, deltaSeconds);
            transform.position = Vector3.MoveTowards(transform.position, _visualMoveTo, step);
            if ((transform.position - _visualMoveTo).sqrMagnitude > 0.000001f) return;

            transform.position = _visualMoveTo;
            StopVisualMove();
            RefreshMotionState();
        }

        private void RefreshMotionState()
        {
            if (_animator == null || !IsAlive) return;

            if (_attackMotionTicks > 0)
            {
                _animator.PlayMotionIfChanged(MotionType.Attack);
                return;
            }

            _animator.PlayMotionIfChanged(_isVisualMoving ? MotionType.Walk : MotionType.Idle);
        }

        private float ResolveVisualMoveSpeedWorldPerSecond()
        {
            var board = Board.Instance;
            float cellSize = board != null ? board.CellSize : 1f;
            if (cellSize <= 0f) cellSize = 1f;
            if (_moveSecondsPerCell <= 0f) return cellSize / ResolveTickIntervalSeconds();

            return cellSize / _moveSecondsPerCell;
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
