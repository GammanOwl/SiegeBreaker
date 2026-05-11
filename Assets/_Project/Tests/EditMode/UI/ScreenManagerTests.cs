using System;
using NUnit.Framework;
using SiegeBreaker.UI;
using UnityEngine;

namespace SiegeBreaker.UI.Tests
{
    public class ScreenManagerTests
    {
        private GameObject _go;
        private ScreenManager _manager;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestScreenManager");
            _manager = _go.AddComponent<ScreenManager>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_go);
        }

        private class CallTracker : IScreen
        {
            public int ShowCount;
            public int HideCount;
            public void Show() => ShowCount++;
            public void Hide() => HideCount++;
        }

        [Test]
        public void Push_AddsToStackAndCallsShow()
        {
            var screen = new CallTracker();
            _manager.Push(screen);
            Assert.AreEqual(1, _manager.Count);
            Assert.AreEqual(1, screen.ShowCount);
            Assert.AreEqual(0, screen.HideCount);
        }

        [Test]
        public void Pop_RemovesTopAndCallsHide()
        {
            var screen = new CallTracker();
            _manager.Push(screen);

            var popped = _manager.Pop();

            Assert.AreSame(screen, popped);
            Assert.AreEqual(0, _manager.Count);
            Assert.AreEqual(1, screen.HideCount);
        }

        [Test]
        public void Pop_EmptyStack_ReturnsNull()
        {
            var popped = _manager.Pop();
            Assert.IsNull(popped);
        }

        [Test]
        public void Top_EmptyStack_ReturnsNull()
        {
            Assert.IsNull(_manager.Top);
        }

        [Test]
        public void Top_AfterPush_ReturnsLast()
        {
            var a = new CallTracker();
            var b = new CallTracker();
            _manager.Push(a);
            _manager.Push(b);
            Assert.AreSame(b, _manager.Top);
        }

        [Test]
        public void Push_Null_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => _manager.Push(null));
        }
    }
}
