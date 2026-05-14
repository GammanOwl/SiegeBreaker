using NUnit.Framework;
using SiegeBreaker.UI;

namespace SiegeBreaker.UI.Tests
{
    public class TickHudTests
    {
        [Test]
        public void BuildText_WithValues_FormatsRuntimeState()
        {
            string text = TickHud.BuildText(
                tick: 12,
                fortressHp: 75,
                fortressMaxHp: 100,
                aliveTotal: 3,
                alivePlayers: 1,
                aliveEnemies: 2,
                spawnedEnemies: 5,
                totalEnemies: 999,
                waveComplete: false);

            Assert.AreEqual(
                "Tick: 12\n" +
                "성채 HP: 75/100\n" +
                "유닛: 3 (아군 1 / 적 2)\n" +
                "스폰: 5/999\n" +
                "웨이브: 진행",
                text);
        }

        [Test]
        public void BuildText_MissingValues_UsesDash()
        {
            string text = TickHud.BuildText(
                tick: 0,
                fortressHp: null,
                fortressMaxHp: null,
                aliveTotal: null,
                alivePlayers: null,
                aliveEnemies: null,
                spawnedEnemies: null,
                totalEnemies: null,
                waveComplete: null);

            Assert.AreEqual(
                "Tick: 0\n" +
                "성채 HP: -\n" +
                "유닛: - (아군 - / 적 -)\n" +
                "스폰: -\n" +
                "웨이브: -",
                text);
        }
    }
}
