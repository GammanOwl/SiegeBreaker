using NUnit.Framework;
using SiegeBreaker.Data;
using SiegeBreaker.Data.Editor;

namespace SiegeBreaker.Data.Tests
{
    public class UnitCsvRowTests
    {
        // 헤더 인덱스 가정: id,display_name,race,job,target_priority,attack_pattern,grade,hp,attack,range,attack_interval,move_speed
        private static readonly string[] ValidRow = {
            "unit_orc_warrior", "오크 전사", "Orc", "Warrior", "Nearest", "Single",
            "1", "100", "15", "1", "1.0", "1.0"
        };

        [Test]
        public void TryParse_ValidRow_Succeeds()
        {
            bool ok = UnitCsvRow.TryParse(ValidRow, rowNumber: 2, out var row, out string error);
            Assert.IsTrue(ok, $"Expected success but got: {error}");
            Assert.AreEqual("unit_orc_warrior", row.id);
            Assert.AreEqual("오크 전사", row.displayName);
            Assert.AreEqual(RaceType.Orc, row.race);
            Assert.AreEqual(JobType.Warrior, row.job);
            Assert.AreEqual(TargetPriority.Nearest, row.targetPriority);
            Assert.AreEqual(AttackPattern.Single, row.attackPattern);
            Assert.AreEqual(1, row.grade);
            Assert.AreEqual(100, row.hp);
            Assert.AreEqual(15, row.attack);
            Assert.AreEqual(1, row.range);
            Assert.AreEqual(1.0f, row.attackInterval);
            Assert.AreEqual(1.0f, row.moveSpeed);
        }

        [Test]
        public void TryParse_WrongColumnCount_Fails()
        {
            string[] bad = { "unit_a", "100" };
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok);
            StringAssert.Contains("12개 컬럼", error);
        }

        [Test]
        public void TryParse_BadIdFormat_Fails()
        {
            string[] bad = (string[])ValidRow.Clone();
            bad[0] = "BadID_caps";
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok);
            StringAssert.Contains("id", error);
        }

        [Test]
        public void TryParse_UnknownEnum_Fails()
        {
            string[] bad = (string[])ValidRow.Clone();
            bad[2] = "Ork"; // race 컬럼
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok);
            StringAssert.Contains("race", error);
        }

        [Test]
        public void TryParse_HpZero_Fails()
        {
            string[] bad = (string[])ValidRow.Clone();
            bad[7] = "0";
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok);
            StringAssert.Contains("hp", error);
        }

        [Test]
        public void TryParse_NegativeAttackInterval_Fails()
        {
            string[] bad = (string[])ValidRow.Clone();
            bad[10] = "-0.1";
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok);
            StringAssert.Contains("attack_interval", error);
        }

        [Test]
        public void TryParse_NumericStringAsEnum_Fails()
        {
            string[] bad = (string[])ValidRow.Clone();
            bad[2] = "99"; // race 컬럼에 정의되지 않은 정수
            bool ok = UnitCsvRow.TryParse(bad, rowNumber: 2, out _, out string error);
            Assert.IsFalse(ok, $"Expected fail but parser accepted '99' as RaceType. Got: {(ok ? "no error" : error)}");
            StringAssert.Contains("race", error);
        }
    }
}
