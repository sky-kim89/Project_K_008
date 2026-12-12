using Vessel.Core.Skills;

namespace Vessel.Core.Content
{
    /// <summary>첫 플레이어블 스킬 12개 + 필살기 3개. Index = 배열 번호(보이는 쪽 색·아이콘 고르기에 씀).</summary>
    public static class SkillCatalog
    {
        public const int CountActive = 12;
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
            var list = new[]
            {
                Skills_Sword.SwordWave(), Skills_Sword.Whirl(), Skills_Sword.Issen(),
                Skills_Bow.QuickShot(), Skills_Bow.PiercingShot(), Skills_Bow.ArrowRain(),
                Skills_Fire.FireBolt(), Skills_Fire.FlameCloak(), Skills_Fire.Meteor(),
                Skills_Common.ThrowingKnife(), Skills_Common.PowderTrap(), Skills_Common.LeapShockwave(),
                Ultimates.SwordStorm(), Ultimates.SkyVolley(), Ultimates.GreatMeteor(),
            };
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
