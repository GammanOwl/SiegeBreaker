using NUnit.Framework;
using SiegeBreaker.Data;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class UnitAnimatorTests
    {
        private GameObject _go;
        private SpriteRenderer _renderer;
        private UnitAnimator _animator;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestAnimator");
            _renderer = _go.AddComponent<SpriteRenderer>();
            _animator = _go.AddComponent<UnitAnimator>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_go);
        }

        // 헬퍼
        private static MotionConfig MakeConfig(params MotionRange[] ranges)
        {
            var cfg = ScriptableObject.CreateInstance<MotionConfig>();
            cfg.ranges = ranges;
            return cfg;
        }

        private static UnitSpriteSet MakeSpriteSet(int frameCount)
        {
            var set = ScriptableObject.CreateInstance<UnitSpriteSet>();
            set.frames = new Sprite[frameCount];
            for (int i = 0; i < frameCount; i++)
                set.frames[i] = Sprite.Create(Texture2D.whiteTexture, new Rect(0, 0, 1, 1), Vector2.zero);
            return set;
        }

        [Test]
        public void PlayMotion_SetsFrameZeroAndShowsFirstSprite()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 3, loop = true });
            var set = MakeSpriteSet(3);
            _animator.Configure(_renderer, cfg, set);

            _animator.PlayMotion(MotionType.Idle);

            Assert.AreEqual(MotionType.Idle, _animator.CurrentMotion);
            Assert.AreEqual(0, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[0], _renderer.sprite);
        }

        [Test]
        public void Tick_LoopMotion_AdvancesFrame()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Walk, startFrame = 0, frameCount = 3, loop = true });
            var set = MakeSpriteSet(3);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Walk);

            _animator.Tick(1);

            Assert.AreEqual(1, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[1], _renderer.sprite);
        }

        [Test]
        public void Tick_LoopMotion_WrapsToZero()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Walk, startFrame = 0, frameCount = 3, loop = true });
            var set = MakeSpriteSet(3);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Walk);

            _animator.Tick(1); // → 1
            _animator.Tick(2); // → 2
            _animator.Tick(3); // → wrap to 0

            Assert.AreEqual(0, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[0], _renderer.sprite);
        }

        [Test]
        public void Tick_NonLoopMotion_HoldsLastFrame()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Attack, startFrame = 0, frameCount = 3, loop = false });
            var set = MakeSpriteSet(3);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Attack);

            _animator.Tick(1); // → 1
            _animator.Tick(2); // → 2 (last)
            _animator.Tick(3); // → still 2 (hold)
            _animator.Tick(4); // → still 2 (hold)
            _animator.Tick(5); // → still 2 (hold)

            Assert.AreEqual(2, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[2], _renderer.sprite);
        }

        [Test]
        public void PlayMotion_SameMotion_ResetsToFrameZero()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 4, loop = true });
            var set = MakeSpriteSet(4);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Idle);
            _animator.Tick(1);
            _animator.Tick(2);
            Assert.AreEqual(2, _animator.CurrentFrameInMotion);

            _animator.PlayMotion(MotionType.Idle); // 같은 모션 재호출

            Assert.AreEqual(0, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[0], _renderer.sprite);
        }

        [Test]
        public void PlayMotionIfChanged_SameMotion_PreservesCurrentFrame()
        {
            var cfg = MakeConfig(new MotionRange { type = MotionType.Walk, startFrame = 0, frameCount = 4, loop = true });
            var set = MakeSpriteSet(4);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Walk);
            _animator.Tick(1);
            _animator.Tick(2);

            _animator.PlayMotionIfChanged(MotionType.Walk);

            Assert.AreEqual(2, _animator.CurrentFrameInMotion);
            Assert.AreSame(set.frames[2], _renderer.sprite);
        }

        [Test]
        public void SetFacing_TogglesFlipX()
        {
            _animator.Configure(_renderer, null, null);

            _animator.SetFacing(true);
            Assert.IsFalse(_renderer.flipX);

            _animator.SetFacing(false);
            Assert.IsTrue(_renderer.flipX);
        }

        [Test]
        public void Tick_GlobalIndexOutOfRange_NullSprite()
        {
            // startFrame=5, frameCount=3 → 인덱스 5,6,7 필요. spriteSet 길이 2면 모두 범위 초과.
            var cfg = MakeConfig(new MotionRange { type = MotionType.Idle, startFrame = 5, frameCount = 3, loop = true });
            var set = MakeSpriteSet(2);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Idle);

            Assert.IsNull(_renderer.sprite, "PlayMotion 직후 frame 0 = globalIdx 5, set 길이 2 → null");

            _animator.Tick(1);
            Assert.IsNull(_renderer.sprite);
        }

        [Test]
        public void UpdateSprite_NullConfig_NullSprite()
        {
            // 시작 sprite 설정 후 null로 재설정 시 sprite null
            var cfg = MakeConfig(new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 1, loop = true });
            var set = MakeSpriteSet(1);
            _animator.Configure(_renderer, cfg, set);
            _animator.PlayMotion(MotionType.Idle);
            Assert.IsNotNull(_renderer.sprite); // sanity: 정상 표시 중

            _animator.Configure(_renderer, null, null);
            _animator.PlayMotion(MotionType.Idle); // null config로 재호출

            Assert.IsNull(_renderer.sprite);
        }
    }
}
