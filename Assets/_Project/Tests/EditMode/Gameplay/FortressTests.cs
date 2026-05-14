using NUnit.Framework;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class FortressTests
    {
        private GameObject _go;
        private Fortress _fortress;

        [SetUp]
        public void SetUp()
        {
            foreach (var fortress in Object.FindObjectsByType<Fortress>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(fortress.gameObject);
            }

            _go = new GameObject("TestFortress");
            _fortress = _go.AddComponent<Fortress>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_go != null) Object.DestroyImmediate(_go);
        }

        [Test]
        public void Configure_SetsMaxAndCurrentHp()
        {
            _fortress.Configure(75);

            Assert.AreEqual(75, _fortress.MaxHp);
            Assert.AreEqual(75, _fortress.CurrentHp);
            Assert.IsFalse(_fortress.IsBreached);
        }

        [Test]
        public void TakeDamage_ReducesHp()
        {
            _fortress.Configure(100);

            _fortress.TakeDamage(25);

            Assert.AreEqual(75, _fortress.CurrentHp);
            Assert.IsFalse(_fortress.IsBreached);
        }

        [Test]
        public void TakeDamage_DoesNotDropBelowZero()
        {
            _fortress.Configure(30);

            _fortress.TakeDamage(99);

            Assert.AreEqual(0, _fortress.CurrentHp);
            Assert.IsTrue(_fortress.IsBreached);
        }
    }
}
