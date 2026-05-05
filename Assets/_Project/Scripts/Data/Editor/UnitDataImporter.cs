using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SiegeBreaker.Data.Editor
{
    public static class UnitDataImporter
    {
        // 경로 컨벤션 (spec 명시)
        public const string CsvPath       = "Assets/_Project/Data/CSV/units.csv";
        public const string UnitsFolder   = "Assets/_Project/Data/Units";
        public const string ManifestPath  = "Assets/_Project/Data/DataManifest.asset";

        [MenuItem("Tools/SiegeBreaker/Import Unit CSV")]
        public static void ImportFromMenu()
        {
            string csv = File.Exists(CsvPath) ? File.ReadAllText(CsvPath, Encoding.UTF8) : null;
            if (csv == null)
            {
                Debug.LogError($"[UnitDataImporter] CSV not found: {CsvPath}");
                return;
            }
            var manifest = AssetDatabase.LoadAssetAtPath<DataManifest>(ManifestPath);
            if (manifest == null)
            {
                Debug.LogError($"[UnitDataImporter] DataManifest not found: {ManifestPath}. Inspector에서 미리 생성하세요.");
                return;
            }

            var errors = new List<string>();
            int created = ImportCsv(csv, manifest, UnitsFolder, errors);

            if (errors.Count > 0)
            {
                foreach (var e in errors) Debug.LogError($"[UnitDataImporter] {e}");
                Debug.LogError($"[UnitDataImporter] {errors.Count}개 에러로 임포트 취소.");
                return;
            }
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log($"[UnitDataImporter] 완료. {created}개 unit 갱신/생성.");
        }

        // 테스트에서 직접 호출하는 진입점 — 부분 적용 안 함 (errors 비어있을 때만 호출처가 SaveAssets).
        public static int ImportCsv(string csv, DataManifest manifest, string unitsFolder, List<string> errors)
        {
            var rows = CsvLineReader.Parse(csv);
            if (rows.Count < 2)
            {
                errors.Add("CSV에 데이터 행이 없음.");
                return 0;
            }

            // 헤더 검증
            var header = rows[0];
            if (!HeaderMatches(header, UnitCsvRow.ExpectedHeader))
            {
                errors.Add($"헤더 불일치. 기대: [{string.Join(",", UnitCsvRow.ExpectedHeader)}], 받음: [{string.Join(",", header)}]");
                return 0;
            }

            // 행 파싱 (행 번호는 1-based, 헤더가 row 1, 데이터는 row 2부터)
            var parsed = new List<UnitCsvRow>();
            for (int i = 1; i < rows.Count; i++)
            {
                if (UnitCsvRow.TryParse(rows[i], rowNumber: i + 1, out var row, out string err))
                    parsed.Add(row);
                else
                    errors.Add(err);
            }
            if (errors.Count > 0) return 0; // 행 단위 에러 있으면 중단

            // 그룹핑
            var byId = new Dictionary<string, List<UnitCsvRow>>();
            foreach (var r in parsed)
            {
                if (!byId.TryGetValue(r.id, out var list))
                {
                    list = new List<UnitCsvRow>();
                    byId[r.id] = list;
                }
                list.Add(r);
            }

            // 그룹 검증
            foreach (var (id, group) in byId)
                UnitDataValidator.ValidateGroup(id, group, errors);
            if (errors.Count > 0) return 0;

            // 에셋 빌드/갱신
            int count = 0;
            foreach (var (id, group) in byId)
            {
                UnitDataAssetBuilder.BuildOrUpdate(id, group, unitsFolder);
                count++;
            }

            // 매니페스트 갱신
            ManifestRebuilder.RebuildUnits(manifest, unitsFolder);
            return count;
        }

        private static bool HeaderMatches(string[] actual, string[] expected)
        {
            if (actual.Length != expected.Length) return false;
            for (int i = 0; i < expected.Length; i++)
                if (actual[i] != expected[i]) return false;
            return true;
        }
    }
}
