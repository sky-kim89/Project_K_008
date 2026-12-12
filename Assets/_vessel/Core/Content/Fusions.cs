using System.Collections.Generic;
using Vessel.Core.Growth;
using Vessel.Core.Skills;

namespace Vessel.Core.Content
{
    /// <summary>
    /// 첫 플레이어블 합성 4개 (기획서 4.9·10.1): 피안개 선풍 · 잿불 심장 · 혼불 연사 · 엄니 질주.
    /// 결과 = 재료 A의 Lv.5 갈래 값 + 새 성질(값은 정함). 색 단계 3 = 합성(두 원소 색 띠).
    /// M6: 혼불 연사는 기획서의 속사 + 화염탄(두 직업 스킬 — 첫 플레이어블은 계승 재능이 없어 못 모음)을
    /// **속사 + 화약 덫**(둘 다 궁수 풀)으로 바꿈. 결과·이름은 그대로(화약이 화살촉에 붙어 맞을 때마다 폭발). 하늘 확인 목록.
    /// </summary>
    public static class Fusions
    {
        public const int ColorTierFusion = 3;
        static FusionDef[] defs;

        /// <summary>결과 스킬이 채워진 목록.</summary>
        public static FusionDef[] All
        {
            get
            {
                var touch = SkillCatalog.All; // 결과 스킬(ResultA/B)은 카탈로그를 만들 때 채워짐
                return Raw;
            }
        }

        internal static FusionDef[] Raw
        {
            get
            {
                if (defs == null)
                {
                    defs = Build();
                    for (int i = 0; i < defs.Length; i++) defs[i].Index = i;
                }
                return defs;
            }
        }

        public static FusionDef Get(string id)
        {
            var a = All;
            for (int i = 0; i < a.Length; i++) if (a[i].Id == id) return a[i];
            return null;
        }

        static FusionDef[] Build()
        {
            return new[]
            {
                new FusionDef
                {
                    Id = "blood_mist_cyclone", Name = "피안개 선풍", Kind = FusionKind.Awaken, SkillA = "whirl", MaterialB = "vampiric",
                    Text = "칼날 궤적이 붉은 안개 띠로, 맞은 적에게서 핏방울이 날아와 회복", FxKey = "blood_mist", DamageMul = 1.6f,
                    Transform = p => { p.HealPerHit = 0.25f; p.Radius *= 1.2f; p.ExpandTo *= 1.2f; p.Size *= 1.25f; p.OrbitRadius *= 1.15f; },
                },
                new FusionDef
                {
                    Id = "ember_heart", Name = "잿불 심장", Kind = FusionKind.Awaken, SkillA = "flame_cloak", MaterialB = "deep_breath",
                    Text = "고리가 숨 쉬듯 커졌다 작아짐, 안에서 죽은 적이 재가 되어 터짐", FxKey = "ember_heart", DamageMul = 1.6f,
                    Transform = p => { p.Breathe = 0.3f; p.DeathBurstRadius = 1.8f; if (p.Emit == Emit.Orbit && p.OrbitWobble < 0.8f) p.OrbitWobble = 0.8f; },
                },
                new FusionDef
                {
                    Id = "soulfire_volley", Name = "혼불 연사", Kind = FusionKind.Merge, SkillA = "quick_shot", MaterialB = "powder_trap",
                    Text = "화살 끝에 불이 붙어 맞을 때마다 폭발 (칸 1개 반환)", FxKey = "soulfire_arrow", DamageMul = 1.5f, ExtraTags = new[] { "fire" },
                    Transform = p => { p.ExplodeOnHit = true; p.Radius = 1.4f; if (p.Pierce >= 0) p.Pierce += 1; },
                },
                new FusionDef
                {
                    Id = "tusk_rush", Name = "엄니 질주", Kind = FusionKind.Mutate, SkillA = "leap_shockwave", MaterialB = "soul_boar",
                    Text = "분신이 멧돼지 모습으로 직선 돌진, 길 위 적을 양옆으로 튕겨 냄", FxKey = "tusk_rush", DamageMul = 1.5f,
                    Transform = p => { p.ChargeSweep = true; p.Knockback *= 1.5f; },
                },
            };
        }

        /// <summary>SkillCatalog가 부름: 합성마다 갈래 A·B 결과 스킬을 만들어 돌려줌(카탈로그 뒤에 붙임).</summary>
        internal static SkillDef[] MakeResults(SkillDef[] baseDefs)
        {
            var raw = Raw;
            var list = new List<SkillDef>();
            for (int i = 0; i < raw.Length; i++)
            {
                FusionDef f = raw[i];
                SkillDef a = null;
                for (int k = 0; k < baseDefs.Length; k++) if (baseDefs[k].Id == f.SkillA) a = baseDefs[k];
                if (a == null) continue;
                f.ResultA = Make(f, a, Branch.A);
                f.ResultB = Make(f, a, Branch.B);
                list.Add(f.ResultA);
                list.Add(f.ResultB);
            }
            return list.ToArray();
        }

        static SkillDef Make(FusionDef f, SkillDef a, Branch b)
        {
            SkillParams p = a.Stage(5, b).Copy();
            f.Transform(p);
            p.Damage *= f.DamageMul;
            p.ColorTier = ColorTierFusion;
            if (f.FxKey != null) p.FxKey = f.FxKey;
            int extra = f.ExtraTags != null ? f.ExtraTags.Length : 0;
            var tags = new string[a.Tags.Length + extra];
            for (int i = 0; i < a.Tags.Length; i++) tags[i] = a.Tags[i];
            for (int i = 0; i < extra; i++) tags[a.Tags.Length + i] = f.ExtraTags[i];
            string text = f.Name + " (" + (b == Branch.B ? "B" : "A") + " 갈래): " + f.Text;
            var d = new SkillDef
            {
                Id = f.Id + (b == Branch.B ? "_b" : "_a"), Name = f.Name, NameKey = "fusion." + f.Id, IconKey = a.IconKey, SfxKey = a.SfxKey, Job = a.Job,
                IsBasic = false, IsMovement = a.IsMovement, Tags = tags, FusedFrom = a, FusionIndex = f.Index,
                StageText = new[] { text, text, text, text, text, text, text, text },
                StageTextKeys = new[] { "fusion." + f.Id, "fusion." + f.Id, "fusion." + f.Id, "fusion." + f.Id, "fusion." + f.Id, "fusion." + f.Id, "fusion." + f.Id, "fusion." + f.Id },
            };
            d.L1 = d.L2 = d.L3A = d.L3B = d.L4A = d.L4B = d.L5A = d.L5B = p;
            return d;
        }
    }
}
