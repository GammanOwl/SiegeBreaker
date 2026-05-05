using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

namespace SiegeBreaker.Data.Editor
{
    public static class UnitDataAssetBuilder
    {
        // 그룹 행들을 모아 한 UnitData 에셋을 만들거나 갱신한다. 경로는 outputFolder 기준.
        public static UnitData BuildOrUpdate(string id, List<UnitCsvRow> group, string outputFolder)
        {
            string fileName = "Unit_" + IdToPascalCase(id) + ".asset";
            string assetPath = Path.Combine(outputFolder, fileName).Replace('\\', '/');

            var existing = AssetDatabase.LoadAssetAtPath<UnitData>(assetPath);
            UnitData asset = existing != null ? existing : ScriptableObject.CreateInstance<UnitData>();

            var first = group[0];
            asset.id = first.id;
            asset.displayName = first.displayName;
            asset.race = first.race;
            asset.job = first.job;
            asset.targetPriority = first.targetPriority;
            asset.attackPattern = first.attackPattern;
            asset.gradeStats = new UnitGradeStats[3];

            foreach (var r in group)
            {
                asset.gradeStats[r.grade - 1] = new UnitGradeStats
                {
                    hp = r.hp,
                    attack = r.attack,
                    range = r.range,
                    attackInterval = r.attackInterval,
                    moveSpeed = r.moveSpeed
                };
            }

            if (existing == null)
            {
                EnsureFolder(outputFolder);
                AssetDatabase.CreateAsset(asset, assetPath);
            }
            else
            {
                EditorUtility.SetDirty(asset);
            }
            return asset;
        }

        public static string IdToPascalCase(string id)
        {
            // "unit_orc_warrior" → "OrcWarrior"
            const string prefix = "unit_";
            string body = id.StartsWith(prefix) ? id.Substring(prefix.Length) : id;
            var sb = new StringBuilder();
            bool capitalizeNext = true;
            foreach (char c in body)
            {
                if (c == '_') { capitalizeNext = true; continue; }
                sb.Append(capitalizeNext ? char.ToUpperInvariant(c) : c);
                capitalizeNext = false;
            }
            return sb.ToString();
        }

        private static void EnsureFolder(string folder)
        {
            if (AssetDatabase.IsValidFolder(folder)) return;
            // 부모 폴더부터 재귀 생성
            string parent = Path.GetDirectoryName(folder)?.Replace('\\', '/');
            string leaf = Path.GetFileName(folder);
            if (!string.IsNullOrEmpty(parent) && !AssetDatabase.IsValidFolder(parent))
                EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, leaf);
        }
    }
}
