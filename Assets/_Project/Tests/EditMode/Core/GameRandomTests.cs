using NUnit.Framework;
using SiegeBreaker.Core;

namespace SiegeBreaker.Core.Tests
{
    public class GameRandomTests
    {
        [SetUp]
        public void SetUp()
        {
            // 정적 상태 격리 — 각 테스트 시작 시 동일한 출발점
            GameRandom.Reseed(0);
        }

        [Test]
        public void Reseed_SameSeed_ProducesSameSequence()
        {
            GameRandom.Reseed(123);
            int[] first = new int[5];
            for (int i = 0; i < 5; i++) first[i] = GameRandom.Range(0, 1000);

            GameRandom.Reseed(123);
            int[] second = new int[5];
            for (int i = 0; i < 5; i++) second[i] = GameRandom.Range(0, 1000);

            CollectionAssert.AreEqual(first, second);
        }

        [Test]
        public void Range_RespectsBounds()
        {
            for (int i = 0; i < 100; i++)
            {
                int v = GameRandom.Range(0, 10);
                Assert.GreaterOrEqual(v, 0);
                Assert.Less(v, 10);
            }
        }

        [Test]
        public void NextFloat_InZeroToOne()
        {
            for (int i = 0; i < 100; i++)
            {
                float v = GameRandom.NextFloat();
                Assert.GreaterOrEqual(v, 0.0f);
                Assert.Less(v, 1.0f);
            }
        }

        [Test]
        public void Reseed_DifferentSeeds_DifferentSequences()
        {
            GameRandom.Reseed(1);
            int[] seq1 = new int[5];
            for (int i = 0; i < 5; i++) seq1[i] = GameRandom.Range(0, 1000000);

            GameRandom.Reseed(2);
            int[] seq2 = new int[5];
            for (int i = 0; i < 5; i++) seq2[i] = GameRandom.Range(0, 1000000);

            CollectionAssert.AreNotEqual(seq1, seq2);
        }
    }
}
