using System.Collections.Generic;
using System.IO;
using Vessel.Bridge;
using Vessel.Core.Content;
using Vessel.Core.Growth;

namespace Vessel.Core.Tests
{
    /// <summary>
    /// M5: Bridge/AssetTable(순수 C#)이 가리키는 원작 파일이 실제로 있는지 — 유니티를 못 여는 대신 이걸로
    /// "아이콘이 비어 나옴 / 소리가 안 남 / 몬스터 그림 없음"을 미리 잡는다.
    /// </summary>
    public static class AssetTableTests
    {
        static string ProjectRoot { get { return Path.GetFullPath(Path.Combine(Paths.VesselRoot, "..", "..")); } }

        static bool Exists(string assetPath) { return assetPath != null && File.Exists(Path.Combine(ProjectRoot, assetPath)); }

        static IEnumerable<string> AllIconKeys()
        {
            foreach (var d in SkillCatalog.All) yield return d.IconKey;
            foreach (var j in Names.AllJobs) yield return "job:" + j;
            foreach (var t in Talents.All) yield return t.IconKey;
            foreach (var p in Passives.All) yield return p.IconKey;
            foreach (var s in Souls.All) yield return s.IconKey;
            foreach (var i in ImprintTable.All) yield return i.IconKey;
            foreach (var u in AssetTable.UiIcons) yield return u;
        }

        [Test]
        public static void Icons_EveryKeyHasAnOriginalFile()
        {
            var missing = new List<string>();
            int n = 0;
            foreach (var key in AllIconKeys())
            {
                n++;
                if (!Exists(AssetTable.IconFile(key))) missing.Add(key + " → " + AssetTable.IconFile(key));
            }
            Check.Equal(0, missing.Count, "아이콘 파일 없음: " + string.Join(", ", missing));
            Log.Info("아이콘 키 " + n + "개 전부 원작 파일 있음");
        }

        [Test]
        public static void Sounds_EveryCueAndSkillHasAnOriginalFile()
        {
            var missing = new List<string>();
            var cues = new List<string>(AssetTable.AllSfxCues());
            foreach (var d in SkillCatalog.All) if (!string.IsNullOrEmpty(d.SfxKey) && !cues.Contains(d.SfxKey)) cues.Add(d.SfxKey);
            foreach (var c in cues)
                if (!Exists(AssetTable.SfxFolder + AssetTable.SfxFile(c) + ".wav")) missing.Add(c + " → " + AssetTable.SfxFile(c));
            foreach (var b in AssetTable.BgmNames)
                if (!Exists(AssetTable.BgmFolder + b + ".mp3")) missing.Add("BGM " + b);
            Check.Equal(0, missing.Count, "소리 파일 없음: " + string.Join(", ", missing));
            Log.Info("효과음 " + cues.Count + " · 배경음 " + AssetTable.BgmNames.Length + " 전부 있음");
        }

        [Test]
        public static void Monsters_EveryEnemyTypeHasASheet()
        {
            Check.Equal(Enemies.Count, AssetTable.MonsterSheets.Length, "적 종류 수 = 시트 수");
            for (int t = 0; t < Enemies.Count; t++)
                Check.True(Exists(AssetTable.MonsterSheet(t)), "몬스터 시트: " + Enemies.Get(t).Id + " → " + AssetTable.MonsterSheet(t));
        }

        [Test]
        public static void Boss_SheetHasWalkFrames()
        {
            // M6: 메뉴가 보스 시트에서 걷기 칸(walk_)을 찾아 카탈로그에 넣음 — .meta에 그 이름이 있어야 함
            string meta = AssetTable.MonsterSheet(Enemies.Boss) + ".meta";
            Check.True(Exists(meta), "보스 시트 .meta");
            string text = File.ReadAllText(Path.Combine(ProjectRoot, meta.Replace('/', Path.DirectorySeparatorChar)));
            int walk = 0;
            foreach (var line in text.Split('\n'))
            {
                string t = line.Trim();
                if (t.StartsWith("name: ") && AssetTable.IsRunFrame(t.Substring(6))) walk++;
            }
            Log.Info("결정 골렘 걷기 칸 이름 " + walk + "줄(.meta)");
            Check.True(walk >= 4, "걷기 칸 4장 이상");
        }

        [Test]
        public static void Character_PrefabAndLookPartsExist()
        {
            Check.True(Exists(AssetTable.CharacterPrefab) || Exists(AssetTable.CharacterPrefabFallback), "캐릭터 프리팹");
            foreach (var j in Jobs.All)
                for (int layer = 0; layer < AssetTable.LookLayers.Length; layer++)
                {
                    string part = AssetTable.Look(j.Id, layer);
                    if (string.IsNullOrEmpty(part)) continue;
                    string name = part.Split('#')[0];
                    string folder = AssetTable.LookLayers[layer];
                    bool ok = Exists(AssetTable.PartFolder + folder + "/" + name + ".png") || Exists(AssetTable.PartFolderCommon + folder + "/" + name + ".png");
                    Check.True(ok, j.Id + " 겉모습 " + folder + "/" + name);
                }
        }
    }
}
