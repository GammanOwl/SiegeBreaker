using System;
using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Core;
using SiegeBreaker.Gameplay;
using UnityEngine;

namespace SiegeBreaker.Gameplay.Tests
{
    public class TickManagerTests
    {
        private GameObject _go;
        private TickManager _mgr;

        [SetUp]
        public void SetUp()
        {
            _go = new GameObject("TestTickManager");
            _mgr = _go.AddComponent<TickManager>();
        }

        [TearDown]
        public void TearDown()
        {
            UnityEngine.Object.DestroyImmediate(_go);
        }

        private class CallRecorder : ITickable
        {
            public List<int> Calls = new();
            public Action<int> OnTickHook;
            public void Tick(int t)
            {
                Calls.Add(t);
                OnTickHook?.Invoke(t);
            }
        }

        [Test]
        public void Step_IncrementsTickNumber()
        {
            _mgr.Step();
            _mgr.Step();
            _mgr.Step();
            Assert.AreEqual(3, _mgr.TickNumber);
        }

        [Test]
        public void Step_CallsRegisteredTickables()
        {
            var rec = new CallRecorder();
            _mgr.Register(rec);
            _mgr.Step();
            CollectionAssert.AreEqual(new[] { 1 }, rec.Calls);
        }

        [Test]
        public void Step_CallsTickablesInRegistrationOrder()
        {
            var order = new List<string>();
            var a = new CallRecorder { OnTickHook = _ => order.Add("A") };
            var b = new CallRecorder { OnTickHook = _ => order.Add("B") };
            _mgr.Register(a);
            _mgr.Register(b);
            _mgr.Step();
            CollectionAssert.AreEqual(new[] { "A", "B" }, order);
        }

        [Test]
        public void Register_DedupsSameInstance()
        {
            var rec = new CallRecorder();
            _mgr.Register(rec);
            _mgr.Register(rec);
            _mgr.Step();
            Assert.AreEqual(1, rec.Calls.Count);
        }

        [Test]
        public void Unregister_StopsCalls()
        {
            var rec = new CallRecorder();
            _mgr.Register(rec);
            _mgr.Step();
            _mgr.Unregister(rec);
            _mgr.Step();
            Assert.AreEqual(1, rec.Calls.Count);
        }

        [Test]
        public void Step_RegisterDuringTick_DefersToNextTick()
        {
            var late = new CallRecorder();
            var early = new CallRecorder { OnTickHook = _ => _mgr.Register(late) };
            _mgr.Register(early);

            _mgr.Step();
            Assert.AreEqual(0, late.Calls.Count, "late should not be called this tick");

            _mgr.Step();
            Assert.AreEqual(1, late.Calls.Count, "late should be called next tick");
        }

        [Test]
        public void Pause_DoesNotGateStep()
        {
            var rec = new CallRecorder();
            _mgr.Register(rec);
            _mgr.IsPaused = true;
            _mgr.Step();
            Assert.AreEqual(1, rec.Calls.Count, "Step() should run regardless of IsPaused");
        }
    }
}
