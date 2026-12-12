namespace Vessel.Core.Content
{
    /// <summary>직업 한 개: 기본 스킬, 카드에 나오는 스킬 풀(직업 3 + 공통 3, M7a 검사는 베기를 더해 직업 4), 필살기.</summary>
    public sealed class JobDef
    {
        public string Id, Name, IconKey;
        public string BasicSkill, Ultimate;
        public string[] SkillPool;
    }

    /// <summary>직업 3개 (기획서 10.1). 시작은 기본 스킬 1개(Lv.1)뿐 (기획서 4.1).</summary>
    public static class Jobs
    {
        static readonly string[] Common = { "throwing_knife", "powder_trap", "leap_shockwave" };

        public static readonly JobDef[] All =
        {
            new JobDef { Id = "swordsman", Name = "검사", IconKey = "job:swordsman", BasicSkill = "slash", Ultimate = "sword_storm",
                SkillPool = new[] { "slash", "sword_wave", "whirl", "issen", Common[0], Common[1], Common[2] } },
            new JobDef { Id = "archer", Name = "궁수", IconKey = "job:archer", BasicSkill = "quick_shot", Ultimate = "sky_volley",
                SkillPool = new[] { "quick_shot", "piercing_shot", "arrow_rain", Common[0], Common[1], Common[2] } },
            new JobDef { Id = "fire_mage", Name = "화염마법사", IconKey = "job:fire_mage", BasicSkill = "fire_bolt", Ultimate = "great_meteor",
                SkillPool = new[] { "fire_bolt", "flame_cloak", "meteor", Common[0], Common[1], Common[2] } },
        };

        public static JobDef Get(string id)
        {
            for (int i = 0; i < All.Length; i++) if (All[i].Id == id) return All[i];
            return All[0];
        }
    }
}
