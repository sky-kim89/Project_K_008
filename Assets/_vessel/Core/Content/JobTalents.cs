using Vessel.Core.Growth;

namespace Vessel.Core.Content
{
    /// <summary>
    /// 직업 재능 직업당 2개 (계획 M3, 기획서 4.7 "좁고 깊게: 검 스킬 폭 +, 재사용 −"). 그 직업 스킬(SkillDef.Job)에만 걸림.
    /// 시작은 0단계 — 레벨업 "재능" 카드로 1단계부터 얻음 (하늘 12-13 "재능은 전부 판 안에서", 하늘 확인 목록).
    /// 이름·수치는 (정함).
    /// </summary>
    public static class JobTalents
    {
        static TalentDef T(string id, string name, string job, string[] text, params Modifier[][] stages)
        {
            return new TalentDef
            {
                Id = id, Name = name, IconKey = "talent:" + id, Kind = TalentKind.Job, Rarity = TalentRarity.Common, Job = job,
                AffinityJobs = new string[0], InFirstPlayable = true, Stages = stages, StageText = text,
            };
        }

        static Modifier J(ModStat s, float v, string job) { return Modifier.Job(s, v, job); }

        public static TalentDef[] Build()
        {
            return new[]
            {
                T("blade_edge", "벼린 검결", "swordsman", new[] { "검 스킬 폭 +20%, 범위 +15%", "폭 +40%, 범위 +30%", "폭 +60%, 범위 +45%" },
                    new[] { J(ModStat.Size, 0.2f, "swordsman"), J(ModStat.Area, 0.15f, "swordsman") },
                    new[] { J(ModStat.Size, 0.4f, "swordsman"), J(ModStat.Area, 0.3f, "swordsman") },
                    new[] { J(ModStat.Size, 0.6f, "swordsman"), J(ModStat.Area, 0.45f, "swordsman") }),
                T("blade_rhythm", "검의 호흡", "swordsman", new[] { "검 스킬 재사용 −10%", "−20%", "−30%" },
                    new[] { J(ModStat.Cooldown, 0.1f, "swordsman") }, new[] { J(ModStat.Cooldown, 0.2f, "swordsman") }, new[] { J(ModStat.Cooldown, 0.3f, "swordsman") }),
                T("hawk_eye", "매의 눈", "archer", new[] { "활 스킬 화살 굵기 +30%, 사거리 +15%", "굵기 +60%, 사거리 +30%", "굵기 +90%, 사거리 +45%" },
                    new[] { J(ModStat.Size, 0.3f, "archer"), J(ModStat.Range, 0.15f, "archer") },
                    new[] { J(ModStat.Size, 0.6f, "archer"), J(ModStat.Range, 0.3f, "archer") },
                    new[] { J(ModStat.Size, 0.9f, "archer"), J(ModStat.Range, 0.45f, "archer") }),
                T("full_quiver", "가득 찬 화살통", "archer", new[] { "활 스킬 재사용 −10%", "−20%", "−30%" },
                    new[] { J(ModStat.Cooldown, 0.1f, "archer") }, new[] { J(ModStat.Cooldown, 0.2f, "archer") }, new[] { J(ModStat.Cooldown, 0.3f, "archer") }),
                T("spreading_fire", "번지는 불", "fire_mage", new[] { "불 스킬 범위 +15%", "범위 +30%", "범위 +50%" },
                    new[] { J(ModStat.Area, 0.15f, "fire_mage") }, new[] { J(ModStat.Area, 0.3f, "fire_mage") }, new[] { J(ModStat.Area, 0.5f, "fire_mage") }),
                T("kindling", "불씨 다루기", "fire_mage", new[] { "불 스킬 재사용 −10%", "−20%", "−30%" },
                    new[] { J(ModStat.Cooldown, 0.1f, "fire_mage") }, new[] { J(ModStat.Cooldown, 0.2f, "fire_mage") }, new[] { J(ModStat.Cooldown, 0.3f, "fire_mage") }),
            };
        }
    }
}
