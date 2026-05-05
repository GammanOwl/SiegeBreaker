using System.Collections.Generic;
using NUnit.Framework;
using SiegeBreaker.Data;
using SiegeBreaker.Data.Editor;
using UnityEditor;
using UnityEngine;

namespace SiegeBreaker.Data.Tests
{
    public class UnitDataImporterE2ETests
    {
        private const string TempFolder = "Assets/_TempTestUnits";
        private DataManifest _manifest;

        [SetUp]
        public void SetUp()
        {
            if (!AssetDatabase.IsValidFolder(TempFolder))
                AssetDatabase.CreateFolder("Assets", "_TempTestUnits");
            _manifest = ScriptableObject.CreateInstance<DataManifest>();
        }

        [TearDown]
        public void TearDown()
        {
            AssetDatabase.DeleteAsset(TempFolder);
            Object.DestroyImmediate(_manifest);
        }

        [Test]
        public void ImportCsv_ValidRows_CreatesAssetsAndPopulatesManifest()
        {
            string csv =
                "id,display_name,race,job,target_priority,attack_pattern,grade,hp,attack,range,attack_interval,move_speed\n" +
                "unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,1,100,15,1,1.0,1.0\n" +
                "unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,2,180,28,1,0.95,1.05\n" +
                "unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,3,300,50,2,0.9,1.1\n";

            var errors = new List<string>();
            int count = UnitDataImporter.ImportCsv(csv, _manifest, TempFolder, errors);

            Assert.IsEmpty(errors, "Expected no errors. Got: " + string.Join("; ", errors));
            Assert.AreEqual(1, count);

            string assetPath = TempFolder + "/Unit_OrcWarrior.asset";
            var asset = AssetDatabase.LoadAssetAtPath<UnitData>(assetPath);
            Assert.IsNotNull(asset, $"Expected asset at {assetPath}");
            Assert.AreEqual("unit_orc_warrior", asset.id);
            Assert.AreEqual(3, asset.gradeStats.Length);
            Assert.AreEqual(100, asset.gradeStats[0].hp);
            Assert.AreEqual(180, asset.gradeStats[1].hp);
            Assert.AreEqual(300, asset.gradeStats[2].hp);

            Assert.AreEqual(1, _manifest.units.Length);
            Assert.AreSame(asset, _manifest.units[0]);
            Assert.AreSame(asset, _manifest.FindUnit("unit_orc_warrior"));
        }

        [Test]
        public void ImportCsv_InvalidRow_NoAssetCreated()
        {
            string csv =
                "id,display_name,race,job,target_priority,attack_pattern,grade,hp,attack,range,attack_interval,move_speed\n" +
                "unit_orc_warrior,오크 전사,Ork,Warrior,Nearest,Single,1,100,15,1,1.0,1.0\n"; // race "Ork" 오타

            var errors = new List<string>();
            int count = UnitDataImporter.ImportCsv(csv, _manifest, TempFolder, errors);

            Assert.AreEqual(0, count);
            Assert.IsNotEmpty(errors);
            string assetPath = TempFolder + "/Unit_OrcWarrior.asset";
            Assert.IsNull(AssetDatabase.LoadAssetAtPath<UnitData>(assetPath));
        }

        [Test]
        public void ImportCsv_MissingGrade_NoAssetCreated()
        {
            string csv =
                "id,display_name,race,job,target_priority,attack_pattern,grade,hp,attack,range,attack_interval,move_speed\n" +
                "unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,1,100,15,1,1.0,1.0\n" +
                "unit_orc_warrior,오크 전사,Orc,Warrior,Nearest,Single,3,300,50,2,0.9,1.1\n"; // grade 2 누락

            var errors = new List<string>();
            int count = UnitDataImporter.ImportCsv(csv, _manifest, TempFolder, errors);

            Assert.AreEqual(0, count);
            Assert.IsNotEmpty(errors);
        }
    }
}
