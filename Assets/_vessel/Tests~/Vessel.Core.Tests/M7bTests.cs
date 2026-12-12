using System.Collections.Generic;
using System.IO;
using Vessel.Bridge;
using Vessel.Core.Content;
using Vessel.Core.Growth;
using Vessel.Core.Skills;

namespace Vessel.Core.Tests
{
    /// <summary>
    /// M7b (하늘 2026-12-13 "카드가 무슨 스킬인지 설명이 더 중요 · 오르는 스탯은 원본처럼 아이콘으로"):
    /// 설명 문장이 전부 있는지, 카드·영혼 "지금 → 다음" 줄의 아이콘이 원작 파일로 다 있는지.
    /// </summary>
    public static class M7bTests
    {
        static string ProjectRoot { get { return Path.GetFullPath(Path.Combine(Paths.VesselRoot, "..", "..")); } }

        [Test]
        public static void About_EverySkillTalentPassiveSoulImprintHasASentence()
        {
            var missing = new List<string>();
            foreach (var d in SkillCatalog.All) if (About.Skill(d).Length < 8) missing.Add("skill " + d.Id);
            foreach (var t in Talents.All) if (About.Talent(t.Id).Length < 8) missing.Add("talent " + t.Id);
            foreach (var p in Passives.All) if (About.Passive(p.Id).Length < 8) missing.Add("passive " + p.Id);
            foreach (var s in Souls.All)
            {
                if (About.Soul(s.Id).Length < 8) missing.Add("soul " + s.Id);
                if (About.Lineage(s.Lineage) == s.Lineage) missing.Add("lineage " + s.Lineage);
            }
            foreach (var i in ImprintTable.All) if (About.Imprint(i.Id).Length < 8) missing.Add("imprint " + i.Id);
            Check.Equal(0, missing.Count, "설명 없음: " + string.Join(", ", missing));
            Log.Info("설명 문장: 스킬 " + SkillCatalog.All.Length + " · 재능 " + Talents.All.Length + " · 패시브 " + Passives.All.Length + " · 영혼 " + Souls.All.Length + " · 각인 " + ImprintTable.All.Length);
        }

        [Test]
        public static void About_FusionResultsDescribeTheirFusion()
        {
            foreach (var d in SkillCatalog.All)
            {
                if (!d.IsFusion) continue;
                string a = About.Skill(d);
                Check.True(a.Contains(Fusions.All[d.FusionIndex].Name), "합성 설명에 이름: " + d.Id);
            }
            Check.True(About.FusionUses("whirl").Count > 0, "회전 베기는 합성 재료");
            Check.True(About.FusionUses("soul_boar")[0].Contains("엄니 질주"), "멧돼지 영혼 → 엄니 질주");
        }

        [Test]
        public static void Diff_IconsAllExistAsOriginalFiles()
        {
            var missing = new List<string>();
            foreach (var key in CardDiff.AllIconKeys())
                if (!File.Exists(Path.Combine(ProjectRoot, AssetTable.IconFile(key)))) missing.Add(key);
            foreach (var key in AssetTable.UiIcons)
                if (!File.Exists(Path.Combine(ProjectRoot, AssetTable.IconFile(key)))) missing.Add(key);
            Check.Equal(0, missing.Count, "아이콘 파일 없음: " + string.Join(", ", missing));
        }

        [Test]
        public static void Diff_EveryLineHasAKnownIcon()
        {
            var known = new HashSet<string>(CardDiff.AllIconKeys());
            int lines = 0;
            foreach (var d in SkillCatalog.All)
            {
                if (d.IsUltimate) continue;
                foreach (var pair in new[] { new[] { d.L1, d.L2 }, new[] { d.L2, d.L3A }, new[] { d.L2, d.L3B }, new[] { d.L3A, d.L4A }, new[] { d.L3B, d.L4B }, new[] { d.L4A, d.L5A }, new[] { d.L4B, d.L5B } })
                {
                    if (pair[0] == null || pair[1] == null) continue;
                    foreach (var e in CardDiff.Entries(pair[0], pair[1]))
                    {
                        lines++;
                        Check.True(known.Contains(e.Icon), "아이콘 목록에 있음: " + e.Icon + " (" + d.Id + " " + e.Label + ")");
                        Check.True(e.From != null && e.To != null && e.From != e.To, "지금 ≠ 다음: " + d.Id + " " + e);
                    }
                }
            }
            foreach (var t in Talents.All)
                for (int lv = 0; lv < t.MaxLevel; lv++)
                    foreach (var e in CardDiff.ModEntries(t.At(lv), t.At(lv + 1))) { lines++; Check.True(known.Contains(e.Icon), "재능 아이콘: " + t.Id); }
            foreach (var p in Passives.All)
                for (int lv = 0; lv < p.MaxLevel; lv++)
                    foreach (var e in CardDiff.ModEntries(p.At(lv), p.At(lv + 1))) { lines++; Check.True(known.Contains(e.Icon), "패시브 아이콘: " + p.Id); }
            foreach (var s in Souls.All)
                foreach (var e in CardDiff.SoulEntries(s, 1)) { lines++; Check.True(known.Contains(e.Icon), "영혼 아이콘: " + s.Id); }
            Log.Info("아이콘 줄 " + lines + "개 전부 원작 아이콘");
        }

        [Test]
        public static void Diff_ReadsLikeTheDesign()
        {
            // 화염탄 Lv.1 → 2: 폭발 반경 1 → 1.6 (기획서 4.4)
            SkillDef fire = SkillCatalog.Get("fire_bolt");
            bool radius = false;
            foreach (var e in CardDiff.Entries(fire.L1, fire.L2)) if (e.Label == "범위 반경") { radius = true; Check.Equal("ui:range", e.Icon, "범위 아이콘"); }
            Check.True(radius, "화염탄 2단계에 범위 줄");
            // 빠른 맥 1 → 2단계: 재사용 −8% → −16%
            TalentDef pulse = Talents.Get("quick_pulse");
            var lines = CardDiff.ModEntries(pulse.At(1), pulse.At(2));
            Check.Equal("−8%", lines[0].From, "재사용 지금");
            Check.Equal("−16%", lines[0].To, "재사용 다음");
            // 처음 얻는 재능은 지금 = null(새로 얻음)
            Check.True(CardDiff.ModEntries(pulse.At(0), pulse.At(1))[0].From == null, "새 재능");
            // 같은 영혼 두 번째: Lv.1 → 2 값 두 배
            var wolf = CardDiff.SoulEntries(Souls.Get("soul_wolf"), 1);
            Check.Equal("+6%", wolf[0].From, "늑대 Lv.1");
            Check.Equal("+12%", wolf[0].To, "늑대 Lv.2");
        }
        [Test]
        public static void Catalog_CountsOriginalIconFiles()
        {
            // 메뉴(VesselSetupMenu.RefreshCatalog)가 카탈로그에 넣는 키 전부 → 원작 파일 수(보고용)
            var keys = new List<string>();
            foreach (var d in SkillCatalog.All) keys.Add(d.IconKey);
            foreach (var j in Names.AllJobs) keys.Add("job:" + j);
            foreach (var t in Talents.All) keys.Add(t.IconKey);
            foreach (var p in Passives.All) keys.Add(p.IconKey);
            foreach (var so in Souls.All) keys.Add(so.IconKey);
            foreach (var i in ImprintTable.All) keys.Add(i.IconKey);
            keys.AddRange(AssetTable.UiIcons);
            keys.AddRange(CardDiff.AllIconKeys());
            var files = new HashSet<string>();
            var distinctKeys = new HashSet<string>(keys);
            foreach (var k in distinctKeys) files.Add(AssetTable.IconFile(k));
            int missing = 0;
            foreach (var f in files) if (!File.Exists(Path.Combine(ProjectRoot, f))) missing++;
            Check.Equal(0, missing, "카탈로그 아이콘 파일 없음");
            Log.Info("카탈로그 아이콘 키 " + distinctKeys.Count + "개 → 원작 아이콘 파일 " + files.Count + "장");
        }
    }
}
