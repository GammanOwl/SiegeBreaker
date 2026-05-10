using NUnit.Framework;
using SiegeBreaker.Data;
using UnityEngine;

namespace SiegeBreaker.Data.Tests
{
    public class MotionConfigTests
    {
        private MotionConfig _cfg;

        [SetUp]
        public void SetUp()
        {
            _cfg = ScriptableObject.CreateInstance<MotionConfig>();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(_cfg);
        }

        [Test]
        public void DefaultRanges_HasAllFiveMotionTypes()
        {
            Assert.AreEqual(5, _cfg.ranges.Length);
            Assert.AreEqual(MotionType.Idle,   _cfg.ranges[0].type);
            Assert.AreEqual(MotionType.Walk,   _cfg.ranges[1].type);
            Assert.AreEqual(MotionType.Attack, _cfg.ranges[2].type);
            Assert.AreEqual(MotionType.Hit,    _cfg.ranges[3].type);
            Assert.AreEqual(MotionType.Die,    _cfg.ranges[4].type);
        }

        [Test]
        public void TryGetRange_KnownType_ReturnsTrueWithRange()
        {
            _cfg.ranges = new[]
            {
                new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 8, loop = true },
                new MotionRange { type = MotionType.Walk, startFrame = 8, frameCount = 6, loop = true },
            };
            bool ok = _cfg.TryGetRange(MotionType.Walk, out var range);
            Assert.IsTrue(ok);
            Assert.AreEqual(8, range.startFrame);
            Assert.AreEqual(6, range.frameCount);
            Assert.IsTrue(range.loop);
        }

        [Test]
        public void TryGetRange_UnknownType_ReturnsFalse()
        {
            _cfg.ranges = new[]
            {
                new MotionRange { type = MotionType.Idle, startFrame = 0, frameCount = 4, loop = true },
            };
            bool ok = _cfg.TryGetRange(MotionType.Attack, out _);
            Assert.IsFalse(ok);
        }

        [Test]
        public void TryGetRange_EmptyRanges_ReturnsFalse()
        {
            _cfg.ranges = new MotionRange[0];
            bool ok = _cfg.TryGetRange(MotionType.Idle, out _);
            Assert.IsFalse(ok);
        }
    }
}
