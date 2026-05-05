using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace SiegeBreaker.Data.Editor
{
    public static class ManifestRebuilder
    {
        public static void RebuildUnits(DataManifest manifest, string unitsFolder)
        {
            if (manifest == null) throw new System.ArgumentNullException(nameof(manifest));
            if (string.IsNullOrEmpty(unitsFolder))
                throw new System.ArgumentException("unitsFolder must be a non-empty path.", nameof(unitsFolder));

            string[] guids = AssetDatabase.FindAssets("t:UnitData", new[] { unitsFolder });
            var units = new List<UnitData>(guids.Length);
            foreach (string guid in guids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var unit = AssetDatabase.LoadAssetAtPath<UnitData>(path);
                if (unit != null) units.Add(unit);
            }
            // id 알파벳 정렬 — 결정적 순서 보장
            units.Sort((a, b) => string.CompareOrdinal(a.id, b.id));
            manifest.units = units.ToArray();
            EditorUtility.SetDirty(manifest);
        }
    }
}
