using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Data;
using SiegeBreaker.Data.Editor;

namespace SiegeBreaker.Data.Tests
{
    public class UnitDataValidatorTests
    {
        private static UnitCsvRow MakeRow(string id, int grade,
            string displayName = "오크 전사",
            RaceType race = RaceType.Orc, JobType job = JobType.Warrior,
            TargetPriority tp = TargetPriority.Nearest, AttackPattern ap = AttackPattern.Single)
        {
            return new UnitCsvRow
            {
                id = id, displayName = displayName, race = race, job = job,
                targetPriority = tp, attackPattern = ap, grade = grade,
                hp = 100, attack = 10, range = 1, attackInterval = 1f, moveSpeed = 1f
            };
        }

        [Test]
        public void Validate_ThreeGradesConsistent_NoErrors()
        {
            var group = new List<UnitCsvRow>
            {
                MakeRow("unit_orc_warrior", 1),
                MakeRow("unit_orc_warrior", 2),
                MakeRow("unit_orc_warrior", 3),
            };
            var errors = new List<string>();
            UnitDataValidator.ValidateGroup("unit_orc_warrior", group, errors);
            Assert.IsEmpty(errors);
        }

        [Test]
        public void Validate_MissingGrade_Error()
        {
            var group = new List<UnitCsvRow>
            {
                MakeRow("unit_orc_warrior", 1),
                MakeRow("unit_orc_warrior", 3),
            };
            var errors = new List<string>();
            UnitDataValidator.ValidateGroup("unit_orc_warrior", group, errors);
            Assert.AreEqual(1, errors.Count);
            StringAssert.Contains("grade", errors[0]);
        }

        [Test]
        public void Validate_DuplicateGrade_Error()
        {
            var group = new List<UnitCsvRow>
            {
                MakeRow("unit_orc_warrior", 1),
                MakeRow("unit_orc_warrior", 1),
                MakeRow("unit_orc_warrior", 2),
            };
            var errors = new List<string>();
            UnitDataValidator.ValidateGroup("unit_orc_warrior", group, errors);
            Assert.IsTrue(errors.Count >= 1);
        }

        [Test]
        public void Validate_MetaInconsistent_Error()
        {
            var group = new List<UnitCsvRow>
            {
                MakeRow("unit_orc_warrior", 1, displayName: "오크 전사"),
                MakeRow("unit_orc_warrior", 2, displayName: "오크 궁수"),
                MakeRow("unit_orc_warrior", 3),
            };
            var errors = new List<string>();
            UnitDataValidator.ValidateGroup("unit_orc_warrior", group, errors);
            Assert.IsTrue(errors.Count >= 1);
            StringAssert.Contains("display_name", errors[0]);
        }
    }
}
