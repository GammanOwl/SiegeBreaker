using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// M1 유닛 런타임 표현. ITickable + ITargetable.
    /// 전투 흐름: cooldown 0 → 발사 + 데미지 → cooldown 충전. HP≤0 → IsAlive=false → N틱 후 Destroy.
    /// 결정성: Tick 내부 모든 동작이 등록 순서 + 정수 카운트로만 진행.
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
        private int _attackMotionMaxTicks;
        private int _dieMotionMaxTicks;
        private int _cooldownTicks;
        private int _attackMotionTicks;
        private int _dyingTicksRemaining;
        private UnitAnimator _animator;

        public void Initialize(
            Faction faction, GridCoord cell,
            int maxHp, int attack, int range,
            float attackIntervalSec, UnitAnimator animator)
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
            _attackMotionMaxTicks = ResolveMotionTicks(MotionType.Attack);
            _dieMotionMaxTicks = ResolveMotionTicks(MotionType.Die);
            _cooldownTicks = 0;  // front-loaded
            _attackMotionTicks = 0;
            _dyingTicksRemaining = 0;
        }

        public void TakeDamage(int amount)
        {
            if (!IsAlive) return;
            CurrentHp -= amount;
            if (CurrentHp <= 0) Die();
        }

        private void Die()
        {
            IsAlive = false;
            _animator?.PlayMotion(MotionType.Die);
            _dyingTicksRemaining = Mathf.Max(1, _dieMotionMaxTicks);
        }

        public void Tick(int tickNumber)
        {
            if (!IsAlive)
            {
                if (_dyingTicksRemaining > 0)
                {
                    _dyingTicksRemaining--;
                    if (_dyingTicksRemaining == 0)
                    {
                        if (Application.isPlaying)
                            Destroy(gameObject);
                        else
                            DestroyImmediate(gameObject);
                    }
                }
                return;
            }

            if (_cooldownTicks > 0) _cooldownTicks--;

            if (_attackMotionTicks > 0)
            {
                _attackMotionTicks--;
                if (_attackMotionTicks == 0) _animator?.PlayMotion(MotionType.Idle);
            }

            if (_cooldownTicks > 0) return;

            // 발사 시도
            var registry = UnitRegistry.Instance;
            if (registry == null) return;
            var enemies = registry.AliveEnemiesOf(Faction);
            var target = Targeting.SelectNearest(Position, enemies);
            if (target == null) return;
            if (Position.ChebyshevDistanceTo(target.Position) > _range) return;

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

        private static float ResolveTickIntervalSeconds()
        {
            var cfg = GameData.Manifest?.gameConfig;
            return cfg != null ? cfg.tickIntervalMs / 1000f : 0.05f;
        }

        private int ResolveMotionTicks(MotionType motion)
        {
            if (_animator == null) return 0;
            var cfg = GameData.Manifest?.motionConfig;
            if (cfg == null) return 0;
            return cfg.TryGetRange(motion, out var range) ? range.frameCount : 0;
        }
    }
}
