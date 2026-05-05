using System;
using System.Globalization;
using System.Text.RegularExpressions;

namespace SiegeBreaker.Data.Editor
{
    public struct UnitCsvRow
    {
        public string id;
        public string displayName;
        public RaceType race;
        public JobType job;
        public TargetPriority targetPriority;
        public AttackPattern attackPattern;
        public int grade;
        public int hp;
        public int attack;
        public int range;
        public float attackInterval;
        public float moveSpeed;

        private static readonly Regex IdPattern = new(@"^unit_[a-z][a-z0-9_]*$");

        public static bool TryParse(string[] cells, int rowNumber, out UnitCsvRow row, out string error)
        {
            row = default;
            error = null;

            if (cells == null || cells.Length != 12)
            {
                error = $"Row {rowNumber}: 12개 컬럼이 필요. 현재 {cells?.Length ?? 0}.";
                return false;
            }

            // id
            if (!IdPattern.IsMatch(cells[0]))
            {
                error = $"Row {rowNumber}: id가 형식 오류 (^unit_[a-z][a-z0-9_]*$): '{cells[0]}'";
                return false;
            }
            row.id = cells[0];

            // display_name (비어있지만 않으면 OK)
            if (string.IsNullOrWhiteSpace(cells[1]))
            {
                error = $"Row {rowNumber}: display_name이 비어있음.";
                return false;
            }
            row.displayName = cells[1];

            // enums
            if (!Enum.TryParse(cells[2], out RaceType race) || !Enum.IsDefined(typeof(RaceType), race))
            { error = $"Row {rowNumber}: race가 알려지지 않은 값: '{cells[2]}'"; return false; }
            row.race = race;

            if (!Enum.TryParse(cells[3], out JobType job) || !Enum.IsDefined(typeof(JobType), job))
            { error = $"Row {rowNumber}: job가 알려지지 않은 값: '{cells[3]}'"; return false; }
            row.job = job;

            if (!Enum.TryParse(cells[4], out TargetPriority tp) || !Enum.IsDefined(typeof(TargetPriority), tp))
            { error = $"Row {rowNumber}: target_priority가 알려지지 않은 값: '{cells[4]}'"; return false; }
            row.targetPriority = tp;

            if (!Enum.TryParse(cells[5], out AttackPattern ap) || !Enum.IsDefined(typeof(AttackPattern), ap))
            { error = $"Row {rowNumber}: attack_pattern가 알려지지 않은 값: '{cells[5]}'"; return false; }
            row.attackPattern = ap;

            // numerics (모두 InvariantCulture로 파싱하여 ',' vs '.' 로케일 이슈 회피)
            if (!int.TryParse(cells[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int grade) || grade < 1)
            { error = $"Row {rowNumber}: grade는 1 이상의 정수: '{cells[6]}'"; return false; }
            row.grade = grade;

            if (!int.TryParse(cells[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out int hp) || hp < 1)
            { error = $"Row {rowNumber}: hp는 1 이상의 정수: '{cells[7]}'"; return false; }
            row.hp = hp;

            if (!int.TryParse(cells[8], NumberStyles.Integer, CultureInfo.InvariantCulture, out int atk) || atk < 0)
            { error = $"Row {rowNumber}: attack은 0 이상의 정수: '{cells[8]}'"; return false; }
            row.attack = atk;

            if (!int.TryParse(cells[9], NumberStyles.Integer, CultureInfo.InvariantCulture, out int range) || range < 0)
            { error = $"Row {rowNumber}: range는 0 이상의 정수: '{cells[9]}'"; return false; }
            row.range = range;

            if (!float.TryParse(cells[10], NumberStyles.Float, CultureInfo.InvariantCulture, out float interval) || interval <= 0f)
            { error = $"Row {rowNumber}: attack_interval은 0보다 큰 실수: '{cells[10]}'"; return false; }
            row.attackInterval = interval;

            if (!float.TryParse(cells[11], NumberStyles.Float, CultureInfo.InvariantCulture, out float speed) || speed <= 0f)
            { error = $"Row {rowNumber}: move_speed는 0보다 큰 실수: '{cells[11]}'"; return false; }
            row.moveSpeed = speed;

            return true;
        }

        public static readonly string[] ExpectedHeader =
        {
            "id", "display_name", "race", "job", "target_priority", "attack_pattern",
            "grade", "hp", "attack", "range", "attack_interval", "move_speed"
        };
    }
}
