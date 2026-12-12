namespace Vessel.Core.Content
{
    /// <summary>
    /// 화면에 쓰는 이름 표 (기획서 5.3 직업 18개, 7.1 구역 10개). 첫 플레이어블에 없는 직업·구역도
    /// 그릇 선택·구역 선택 화면의 잠김 칸에 이름이 필요해서 여기 둠.
    /// </summary>
    public static class Names
    {
        static readonly string[] JobIds =
        {
            "swordsman", "guardian", "archer", "fighter", "mage", "cleric", "pathfinder",
            "fire_mage", "ice_mage", "lancer", "assassin", "paladin",
            "hexer", "summoner", "necromancer", "spellblade",
            "dragoon", "soulbinder",
        };

        static readonly string[] JobNames =
        {
            "검사", "수호자", "궁수", "투사", "마법사", "성직자", "길잡이",
            "화염마법사", "빙결마법사", "창기사", "암살자", "성기사",
            "저주술사", "소환사", "사령술사", "마검사",
            "용기사", "영혼술사",
        };

        static readonly string[] ZoneNames = { "광산", "이끼 동굴", "무너진 갱도", "지하 호수", "용암 지대", "뼈 무덤", "영혼 성소", "심연의 왕좌", "망자의 강", "어둠의 궁전" };
        static readonly string[] BossNames = { "결정 골렘", "늪의 군주", "유적 수호자", "호수의 주인", "화구의 아귀", "납골 거인", "성환의 포식자", "심연의 고룡", "망자의 뱃사공", "어둠의 왕" };

        public const int ZoneCount = 10;

        /// <summary>그릇 선택 격자 순서(기획서 5.3 묶음 순서). 18개.</summary>
        public static string[] AllJobs { get { return JobIds; } }

        public static string Job(string id)
        {
            for (int i = 0; i < JobIds.Length; i++) if (JobIds[i] == id) return JobNames[i];
            return id ?? "";
        }

        public static string Zone(int zone)
        {
            return zone >= 1 && zone <= ZoneNames.Length ? ZoneNames[zone - 1] : "구역 " + zone;
        }

        public static string Boss(int zone)
        {
            return zone >= 1 && zone <= BossNames.Length ? BossNames[zone - 1] : "";
        }
    }
}
