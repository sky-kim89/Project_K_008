using Vessel.Core.Skills;

namespace Vessel.Core.Content
{
    /// <summary>
    /// 첫 플레이어블 스킬 13개(M7a: 검사 기본 스킬 베기 추가) + 필살기 3개 + 합성 결과(합성 4 × 갈래 2 = 8, M3).
    /// Index = 배열 번호(보이는 쪽 색·아이콘 고르기에 씀). 합성 결과는 맨 뒤에 붙음.
    /// </summary>
    public static class SkillCatalog
    {
        public const int CountActive = 13;
        static SkillDef[] all;

        public static SkillDef[] All
        {
            get
            {
                if (all == null) all = Build();
                return all;
            }
        }

        static SkillDef[] Build()
        {
            var basics = new[]
            {
                Skills_Sword.Slash(), Skills_Sword.SwordWave(), Skills_Sword.Whirl(), Skills_Sword.Issen(),
                Skills_Bow.QuickShot(), Skills_Bow.PiercingShot(), Skills_Bow.ArrowRain(),
                Skills_Fire.FireBolt(), Skills_Fire.FlameCloak(), Skills_Fire.Meteor(),
                Skills_Common.ThrowingKnife(), Skills_Common.PowderTrap(), Skills_Common.LeapShockwave(),
                Ultimates.SwordStorm(), Ultimates.SkyVolley(), Ultimates.GreatMeteor(),
            };
            SkillDef[] fused = Fusions.MakeResults(basics);
            var list = new SkillDef[basics.Length + fused.Length];
            for (int i = 0; i < basics.Length; i++) list[i] = basics[i];
            for (int i = 0; i < fused.Length; i++) list[basics.Length + i] = fused[i];
            for (int i = 0; i < list.Length; i++) list[i].Index = i;
            return list;
        }

        public static SkillDef Get(string id)
        {
            var a = All;
            for (int i = 0; i < a.Length; i++) if (a[i].Id == id) return a[i];
            return null;
        }
    }
}
