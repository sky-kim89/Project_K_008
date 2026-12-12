using Vessel.Core.Growth;

namespace Vessel.Core.Content
{
    /// <summary>
    /// 패시브 8개, 각 3단계 (계획 M3·기획서 10.1). 이름은 원작 공통 패시브 이름, 효과·수치는 (정함).
    /// 흡혈 본능·깊은 호흡은 합성 짝(피안개 선풍·잿불 심장).
    /// </summary>
    public static class Passives
    {
        static PassiveDef[] all;

        public static PassiveDef[] All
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

        public static PassiveDef Get(string id)
        {
            var a = All;
            for (int i = 0; i < a.Length; i++) if (a[i].Id == id) return a[i];
            return null;
        }

        static PassiveDef P(string id, string name, string[] text, params Modifier[][] stages)
        {
            return new PassiveDef { Id = id, Name = name, IconKey = "passive:" + id, Stages = stages, StageText = text };
        }

        static Modifier[] One(ModStat s, float v) { return new[] { new Modifier(s, v) }; }

        static PassiveDef[] Build()
        {
            return new[]
            {
                P("vampiric", "흡혈 본능", new[] { "처치마다 체력 +0.3", "+0.6", "+1" },
                    One(ModStat.KillHeal, 0.3f), One(ModStat.KillHeal, 0.6f), One(ModStat.KillHeal, 1f)),
                P("deep_breath", "깊은 호흡", new[] { "재사용 −5%", "−10%", "−15%" },
                    One(ModStat.Cooldown, 0.05f), One(ModStat.Cooldown, 0.1f), One(ModStat.Cooldown, 0.15f)),
                P("sharp_eye", "날카로운 눈", new[] { "치명타 확률 +8%", "+16%", "+25%" },
                    One(ModStat.CritChance, 0.08f), One(ModStat.CritChance, 0.16f), One(ModStat.CritChance, 0.25f)),
                P("finishing_blow", "마무리 일격", new[] { "체력 30% 아래 적에게 피해 +25%", "+50%", "+80%" },
                    One(ModStat.Execute, 0.25f), One(ModStat.Execute, 0.5f), One(ModStat.Execute, 0.8f)),
                P("sturdy_legs", "굳센 다리", new[] { "이동 속도 +6%", "+12%", "+18%" },
                    One(ModStat.MoveSpeed, 0.06f), One(ModStat.MoveSpeed, 0.12f), One(ModStat.MoveSpeed, 0.18f)),
                P("tough_body", "질긴 몸", new[] { "최대 체력 +15%", "+30%", "+50%" },
                    One(ModStat.MaxHp, 0.15f), One(ModStat.MaxHp, 0.3f), One(ModStat.MaxHp, 0.5f)),
                P("vital_strike", "급소 강타", new[] { "치명타 확률 +4%, 치명타 피해 +30%", "+8%, +60%", "+12%, +100%" },
                    new[] { new Modifier(ModStat.CritChance, 0.04f), new Modifier(ModStat.CritDamage, 0.3f) },
                    new[] { new Modifier(ModStat.CritChance, 0.08f), new Modifier(ModStat.CritDamage, 0.6f) },
                    new[] { new Modifier(ModStat.CritChance, 0.12f), new Modifier(ModStat.CritDamage, 1f) }),
                P("hunter_sense", "사냥꾼의 감", new[] { "경험치 +8%", "+16%", "+25%" },
                    One(ModStat.XpGain, 0.08f), One(ModStat.XpGain, 0.16f), One(ModStat.XpGain, 0.25f)),
            };
        }
    }
}
