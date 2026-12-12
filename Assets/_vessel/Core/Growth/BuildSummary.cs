using System.Collections.Generic;
using System.Globalization;
using Vessel.Core.Content;
using Vessel.Core.Sim;
using Vessel.Core.Skills;

namespace Vessel.Core.Growth
{
    /// <summary>일시정지 빌드 보기 한 줄 (기획서 12.3 S11 왼쪽).</summary>
    public sealed class BuildLine
    {
        public string Kind;        // "skill" "ultimate" "talent" "passive" "soul"
        public string Name, IconKey;
        public int Level, MaxLevel;
        public Branch Branch;
        public string BranchName;  // "A 연탄" (Lv.3 이상)
        public string Now;         // 지금 단계 한 줄
        public string Next;        // 다음 단계 한 줄(갈래를 아직 안 골랐으면 "A … / B …")
        public float Damage;       // 이번 판 준 피해 합계
        public bool Fusion;
    }

    /// <summary>
    /// 지금 빌드 요약 (계획 M5 "BuildSummary"): 스킬(단계·갈래 이름·준 피해), 필살기, 재능, 패시브, 영혼, 가능한 합성 힌트.
    /// 화면을 열 때만 부름(틱 경로 아님).
    /// </summary>
    public static class BuildSummary
    {
        public static List<BuildLine> Skills(RunState s)
        {
            var list = new List<BuildLine>();
            for (int i = 0; i < s.Slots.Length; i++)
            {
                SkillRuntime rt = s.Slots[i];
                if (rt.IsEmpty) continue;
                SkillDef shape = rt.Def.IsFusion ? rt.Def.FusedFrom : rt.Def;
                var line = new BuildLine
                {
                    Kind = "skill", Name = rt.Def.Name, IconKey = rt.Def.IconKey, Level = rt.Level, MaxLevel = Balance.MaxSkillLevel,
                    Branch = rt.Branch, Damage = rt.DamageDealt, Fusion = rt.Def.IsFusion,
                    BranchName = rt.Level >= 3 ? BranchName(shape, rt.Branch) : "",
                };
                line.Now = rt.Def.IsFusion ? FusionText(rt.Def) : shape.TextFor(rt.Level, rt.Branch);
                if (rt.Def.IsFusion || rt.Level >= Balance.MaxSkillLevel) line.Next = "";
                else if (rt.Level == 2) line.Next = shape.TextFor(3, Branch.A) + " / " + shape.TextFor(3, Branch.B);
                else line.Next = shape.TextFor(rt.Level + 1, rt.Branch);
                list.Add(line);
            }
            if (!s.Ultimate.IsEmpty)
                list.Add(new BuildLine { Kind = "ultimate", Name = s.Ultimate.Def.Name, IconKey = s.Ultimate.Def.IconKey, Level = 1, MaxLevel = 1, Damage = s.Ultimate.DamageDealt, Now = s.Ultimate.Def.TextFor(1, Branch.None), Next = "" });
            return list;
        }

        public static List<BuildLine> Others(RunState s)
        {
            var list = new List<BuildLine>();
            for (int i = 0; i < s.TalentCount; i++)
            {
                OwnedTalent t = s.Talents[i];
                list.Add(new BuildLine
                {
                    Kind = "talent", Name = (t.Def.Kind == TalentKind.Job ? "직업 재능 · " : t.Def.Kind == TalentKind.Inherited ? "계승 재능 · " : "그릇 재능 · ") + t.Def.Name,
                    IconKey = t.Def.IconKey, Level = t.Level, MaxLevel = t.Def.MaxLevel,
                    Now = Stage(t.Def.StageText, t.Level), Next = t.Level < t.Def.MaxLevel ? Stage(t.Def.StageText, t.Level + 1) : "",
                });
            }
            for (int i = 0; i < s.PassiveCount; i++)
            {
                OwnedPassive p = s.Passives[i];
                list.Add(new BuildLine
                {
                    Kind = "passive", Name = "패시브 · " + p.Def.Name, IconKey = p.Def.IconKey, Level = p.Level, MaxLevel = p.Def.MaxLevel,
                    Now = Stage(p.Def.StageText, p.Level), Next = p.Level < p.Def.MaxLevel ? Stage(p.Def.StageText, p.Level + 1) : "",
                });
            }
            for (int i = 0; i < s.SoulCount; i++)
            {
                OwnedSoul o = s.Souls[i];
                list.Add(new BuildLine
                {
                    Kind = "soul", Name = "영혼 · " + o.Def.Name, IconKey = o.Def.IconKey, Level = o.Level, MaxLevel = 0,
                    Now = o.Def.VariantText + " · " + o.Def.FeatureText, Next = "",
                });
            }
            return list;
        }

        /// <summary>
        /// 가능한 합성 힌트: 재료 A 스킬을 갖고 있으면 "회전 베기 Lv.5 + 흡혈 본능 → 피안개 선풍"과 남은 것.
        /// 이미 한 합성·재료 A가 없는 합성은 뺌.
        /// </summary>
        public static List<string> FusionHints(RunState s)
        {
            var list = new List<string>();
            var all = Fusions.All;
            for (int i = 0; i < all.Length; i++)
            {
                FusionDef f = all[i];
                if (s.FusionsDone.Contains(f)) continue;
                int a = SlotOf(s, f.SkillA);
                if (a < 0) continue;
                SkillRuntime rt = s.Slots[a];
                bool aReady = rt.Level >= Balance.MaxSkillLevel;
                bool bReady = HasMaterial(s, f);
                string need = (aReady ? "" : rt.Def.Name + " Lv." + Balance.MaxSkillLevel + " 필요") + (aReady || bReady ? "" : " · ") + (bReady ? "" : MaterialName(f) + " 필요");
                list.Add(rt.Def.Name + " + " + MaterialName(f) + " → " + f.Name + (aReady && bReady ? "  (불씨를 주우면 합성)" : "  (" + need + ")"));
            }
            return list;
        }

        public static string BranchName(SkillDef d, Branch b)
        {
            string t = d.TextFor(3, b == Branch.B ? Branch.B : Branch.A);
            int colon = t.IndexOf(':');
            return colon > 0 ? t.Substring(0, colon).Trim() : (b == Branch.B ? "B" : "A");
        }

        public static string Damage(float v)
        {
            if (v >= 10000f) return (v / 1000f).ToString("0", CultureInfo.InvariantCulture) + "k";
            if (v >= 1000f) return (v / 1000f).ToString("0.0", CultureInfo.InvariantCulture) + "k";
            return v.ToString("0", CultureInfo.InvariantCulture);
        }

        static string FusionText(SkillDef d)
        {
            return d.FusionIndex >= 0 && d.FusionIndex < Fusions.All.Length ? "합성 · " + Fusions.All[d.FusionIndex].Text : "합성";
        }

        static string Stage(string[] text, int level)
        {
            return text != null && level >= 1 && level - 1 < text.Length ? text[level - 1] : "";
        }

        static int SlotOf(RunState s, string id)
        {
            for (int i = 0; i < s.Slots.Length; i++) if (!s.Slots[i].IsEmpty && s.Slots[i].Def.Id == id) return i;
            return -1;
        }

        static bool HasMaterial(RunState s, FusionDef f)
        {
            switch (f.Kind)
            {
                case FusionKind.Awaken: return PassiveRules.Has(s, f.MaterialB);
                case FusionKind.Mutate: return SoulRules.Has(s, f.MaterialB);
                default:
                    int b = SlotOf(s, f.MaterialB);
                    return b >= 0 && s.Slots[b].Level >= Balance.MaxSkillLevel;
            }
        }

        /// <summary>합성 재료 B의 이름(패시브·영혼·스킬 id → 이름).</summary>
        public static string MaterialName(FusionDef f)
        {
            switch (f.Kind)
            {
                case FusionKind.Awaken:
                    var ps = Passives.All;
                    for (int i = 0; i < ps.Length; i++) if (ps[i].Id == f.MaterialB) return ps[i].Name;
                    break;
                case FusionKind.Mutate:
                    var ss = Souls.All;
                    for (int i = 0; i < ss.Length; i++) if (ss[i].Id == f.MaterialB) return ss[i].Name;
                    break;
                default:
                    SkillDef d = SkillCatalog.Get(f.MaterialB);
                    if (d != null) return d.Name + " Lv." + Balance.MaxSkillLevel;
                    break;
            }
            return f.MaterialB;
        }
    }
}
