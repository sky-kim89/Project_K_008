using Vessel.Core.Growth;

namespace Vessel.Core.Content
{
    /// <summary>
    /// 영혼 6종 (기획서 10.1: 멧돼지 · 그림자 늑대 · 슬라임 2 · 공허의 눈 · 정예 1). 값은 Lv.1, Lv마다 ×Lv.
    /// 효과·몸 변화 수치는 (정함). 멧돼지 영혼은 합성 "엄니 질주"의 재료.
    /// </summary>
    public static class Souls
    {
        static SoulDef[] all;

        public static SoulDef[] All
        {
            get
            {
                if (all == null)
                {
                    all = Build();
                    for (int i = 0; i < all.Length; i++) all[i].Index = i;
                }
                return all;
            }
        }

        public static SoulDef Get(string id)
        {
            var a = All;
            for (int i = 0; i < a.Length; i++) if (a[i].Id == id) return a[i];
            return null;
        }

        public static int IndexOf(string id)
        {
            SoulDef d = Get(id);
            return d != null ? d.Index : -1;
        }

        static SoulDef S(string id, string name, string lineage, string look, float weight, float height, string featureText, Modifier[] feature, string variantText, Modifier[] variant)
        {
            return new SoulDef
            {
                Id = id, Name = name, Lineage = lineage, LookKey = look, IconKey = "soul:" + id, WeightAdd = weight, HeightAdd = height,
                Feature = feature, FeatureText = featureText, Variant = variant, VariantText = variantText,
            };
        }

        static SoulDef[] Build()
        {
            return new[]
            {
                S("soul_slime_green", "초록 슬라임의 영혼", "slime", "slime_green", 0.15f, -0.04f,
                    "최대 체력 +10%", new[] { new Modifier(ModStat.MaxHp, 0.1f) },
                    "발사체가 끈적하게 굵어짐(크기 +12%)", new[] { Modifier.Tag(ModStat.Size, 0.12f, "projectile") }),
                S("soul_slime_blue", "푸른 슬라임의 영혼", "slime", "slime_blue", 0.1f, -0.04f,
                    "흡수 반경 +20%", new[] { new Modifier(ModStat.PickupRadius, 0.2f) },
                    "범위가 번짐(원형 범위 +8%)", new[] { new Modifier(ModStat.Area, 0.08f) }),
                S("soul_wolf", "그림자 늑대의 영혼", "beast", "wolf", -0.05f, 0.06f,
                    "이동 속도 +6%", new[] { new Modifier(ModStat.MoveSpeed, 0.06f) },
                    "재사용 −5%", new[] { new Modifier(ModStat.Cooldown, 0.05f) }),
                S("soul_void_eye", "공허의 눈의 영혼", "void", "void_eye", -0.05f, 0.02f,
                    "치명타 확률 +5%", new[] { new Modifier(ModStat.CritChance, 0.05f) },
                    "사거리 +12%", new[] { new Modifier(ModStat.Range, 0.12f) }),
                S("soul_boar", "멧돼지의 영혼", "beast", "boar", 0.35f, 0.08f,
                    "최대 체력 +5%", new[] { new Modifier(ModStat.MaxHp, 0.05f) },
                    "밀쳐 냄 +30%", new[] { new Modifier(ModStat.Knockback, 0.3f) }),
                S("soul_berserker", "고블린 광전사의 영혼", "brute", "berserker", 0.25f, 0.12f,
                    "피해 +8%", new[] { new Modifier(ModStat.Damage, 0.08f) },
                    "원형 범위 +8%", new[] { new Modifier(ModStat.Area, 0.08f) }),
            };
        }
    }
}
