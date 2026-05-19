using SiegeBreaker.Core;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Gameplay
{
    /// <summary>
    /// 스프라이트 프레임 애니메이션 재생. ITickable로 TickManager에 등록 — 1 tick (50ms) = 1 frame.
    /// MotionConfig + UnitSpriteSet 참조해 글로벌 인덱스 변환.
    /// </summary>
    public class UnitAnimator : MonoBehaviour, ITickable
    {
        [SerializeField] private SpriteRenderer _renderer;
        [SerializeField] private MotionConfig _motionConfig;
        [SerializeField] private UnitSpriteSet _spriteSet;

        public MotionType CurrentMotion { get; private set; } = MotionType.Idle;
        public int CurrentFrameInMotion { get; private set; }

        private void OnEnable()
        {
            TickManager.Instance?.Register(this);
            UpdateSprite();
        }

        private void OnDisable()
        {
            if (TickManager.Instance != null)
                TickManager.Instance.Unregister(this);
        }

        /// <summary>테스트 + 런타임 spawn 코드용. ref 주입.</summary>
        public void Configure(SpriteRenderer renderer, MotionConfig config, UnitSpriteSet spriteSet)
        {
            _renderer = renderer;
            _motionConfig = config;
            _spriteSet = spriteSet;
        }

        /// <summary>모션 변경 + frame 0으로 리셋. 같은 모션 호출도 리셋.</summary>
        public void PlayMotion(MotionType motion)
        {
            CurrentMotion = motion;
            CurrentFrameInMotion = 0;
            UpdateSprite();
        }

        public void PlayMotionIfChanged(MotionType motion)
        {
            if (CurrentMotion == motion) return;

            PlayMotion(motion);
        }

        /// <summary>방향 설정. faceRight=false → SpriteRenderer.flipX=true (좌우 반전).</summary>
        public void SetFacing(bool faceRight)
        {
            if (_renderer != null)
                _renderer.flipX = !faceRight;
        }

        public void Tick(int tickNumber)
        {
            Advance();
            UpdateSprite();
        }

        private void Advance()
        {
            if (_motionConfig == null) return;
            if (!_motionConfig.TryGetRange(CurrentMotion, out var range)) return;
            if (range.frameCount == 0) return;

            CurrentFrameInMotion++;
            if (CurrentFrameInMotion >= range.frameCount)
            {
                if (range.loop)
                    CurrentFrameInMotion = 0;
                else
                    CurrentFrameInMotion = range.frameCount - 1;  // hold last
            }
        }

        private void UpdateSprite()
        {
            if (_renderer == null) return;
            if (_motionConfig == null || _spriteSet == null)
            {
                _renderer.sprite = null;
                return;
            }
            if (!_motionConfig.TryGetRange(CurrentMotion, out var range))
            {
                _renderer.sprite = null;
                return;
            }
            int globalIdx = range.startFrame + CurrentFrameInMotion;
            _renderer.sprite = (globalIdx >= 0 && globalIdx < _spriteSet.frames.Length)
                ? _spriteSet.frames[globalIdx]
                : null;
        }
    }
}
