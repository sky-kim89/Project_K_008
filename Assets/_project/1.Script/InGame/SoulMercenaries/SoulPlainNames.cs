using System.Collections.Generic;

namespace SoulMercenaries
{
    // Names for plain 일반 hires (SoulCampaign.FillWithPlainHires): once the guild's named table runs dry, the rest of the
    // list is ordinary people, each with a name no one in the table or the company has.
    public static class SoulPlainNames
    {
        static readonly string[] Names =
        {
            "가렛", "게일", "고트", "그웬", "네드", "넬라", "노아", "니벤", "다리아", "데릭", "도란", "디아",
            "라그", "라딘", "레아", "렌디", "로웬", "루크", "리벤", "린다", "마렌", "마일로", "메이브", "모건",
            "미라벨", "바렌", "바스", "베른", "벨라", "보르", "브랜", "브리", "비요른", "사샤", "세린", "셀마",
            "소렌", "스벤", "시드", "실라", "아델", "아론", "알마", "애쉬", "에단", "에멧", "엘사", "오렌",
            "오스릭", "올가", "울프", "이벤", "이솔", "잉그리드", "자렌", "제드", "조엘", "카렌", "카스", "케일",
            "코난", "클로이", "킬리언", "타렌", "테사", "토빈", "톨가", "트리스", "티나", "파렐", "펠리시아", "프레야",
            "피터", "하겐", "하르텔", "한나", "헤일", "헬가", "호크", "휴고", "그레타", "노르만", "다그", "데지",
            "라일", "로완", "마르타", "미켈", "바르드", "베일", "브루노", "사이먼", "세바", "스텔라", "아그네스", "알비",
            "에릭", "엘런", "오딘", "윌마", "이고르", "제나스", "카이", "칼라", "케빈", "콜린", "타냐", "테오도르",
            "티볼트", "파울", "펜릭", "필립", "하랄", "헨릭", "홀든", "히다", "갈렌", "나디아", "도미닉", "레온",
        };

        // A name not in `used` (null: none left).
        public static string Pick(System.Random random, HashSet<string> used)
        {
            int start = random.Next(Names.Length);
            for (int i = 0; i < Names.Length; i++)
            {
                string name = Names[(start + i) % Names.Length];
                if (!used.Contains(name)) return name;
            }
            for (int n = 2; n < 100; n++) // every name taken: the same names again, numbered (2세)
            {
                string name = $"{Names[(start + n) % Names.Length]} {n}세";
                if (!used.Contains(name)) return name;
            }
            return null;
        }
    }
}
