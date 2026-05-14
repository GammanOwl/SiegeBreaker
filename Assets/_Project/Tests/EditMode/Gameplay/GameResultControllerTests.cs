using NUnit.Framework;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class GameResultControllerTests
    {
        private GameObject _resultGo;
        private GameObject _tickGo;
        private GameResultController _result;
        private TickManager _tickManager;

        [SetUp]
        public void SetUp()
        {
            foreach (var controller in Object.FindObjectsByType<GameResultController>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(controller.gameObject);
            }

            foreach (var tickManager in Object.FindObjectsByType<TickManager>(FindObjectsSortMode.None))
            {
                Object.DestroyImmediate(tickManager.gameObject);
            }

            _resultGo = new GameObject("TestGameResultController");
            _result = _resultGo.AddComponent<GameResultController>();
            _tickGo = new GameObject("TestTickManager");
            _tickManager = _tickGo.AddComponent<TickManager>();
        }

        [TearDown]
        public void TearDown()
        {
            if (_resultGo != null) Object.DestroyImmediate(_resultGo);
            if (_tickGo != null) Object.DestroyImmediate(_tickGo);
        }

        [Test]
        public void InitialState_IsRunning()
        {
            Assert.AreEqual(GameResultState.Running, _result.State);
            Assert.IsFalse(_result.IsFinished);
        }

        [Test]
        public void DeclareDefeat_SetsDefeatAndPausesTickManager()
        {
            _result.DeclareDefeat();

            Assert.AreEqual(GameResultState.Defeat, _result.State);
            Assert.IsTrue(_result.IsFinished);
            Assert.IsTrue(_tickManager.IsPaused);
        }

        [Test]
        public void DeclareDefeat_IsIdempotent()
        {
            _result.DeclareDefeat();
            _tickManager.IsPaused = false;

            _result.DeclareDefeat();

            Assert.AreEqual(GameResultState.Defeat, _result.State);
            Assert.IsFalse(_tickManager.IsPaused, "Second declaration should not repeat side effects.");
        }
    }
}
