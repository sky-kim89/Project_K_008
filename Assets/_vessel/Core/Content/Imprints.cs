namespace Vessel.Core.Content
{
    /// <summary>각인이 올리는 것.</summary>
    public enum ImprintStat { MaxHp, Damage, MoveSpeed, Pickup, Xp, Cooldown, Revive, Reroll, ActiveSlot, PassiveSlot, Embers, SoulDrop, StartLevel }

    /// <summary>각인 하나 (기획서 5.5). Prices[k] = k+1단계 가격.</summary>
    public sealed class ImprintDef
    {
        public string Id, Name, IconKey;
        public ImprintStat Stat;
        public float PerLevel;      // 단계당 (+4% = 0.04, 다시 뽑기 +1 = 1)
        public int[] Prices;
        public bool Active;         // 첫 플레이어블에서 살 수 있는가(6종)
        public string Text;

        public int MaxLevel { get { return Prices.Length; } }
    }

    /// <summary>
    /// 혼의 각인 12종 (기획서 5.5 표). 첫 플레이어블 활성 6종: 굳은 살·벼린 날·빠른 발·넓은 손·밝은 눈·다시 고르기 (기획서 10.1·계획 M4).
    /// 가격 곡선 A(5단계) · B(10단계) · C(5단계). 다시 고르기(3단계)는 A의 앞 3개, 질긴 혼(2단계)은 C의 앞 2개,
    /// 깊은 그릇은 액티브 칸 = C 4단계 값(580), 패시브 칸 = C 5단계 값(1,050)으로 읽음 (정함).
    /// </summary>
    public static class ImprintTable
    {
        public static readonly int[] CurveA = { 40, 60, 100, 160, 260 };
        public static readonly int[] CurveB = { 60, 90, 140, 200, 300, 460, 680, 1030, 1540, 2310 };
        public static readonly int[] CurveC = { 100, 180, 320, 580, 1050 };

        static ImprintDef[] all;

        public static ImprintDef[] All
        {
            get
            {
                if (all == null) all = Build();
                return all;
            }
        }

        public static ImprintDef Get(string id)
        {
            var a = All;
            for (int i = 0; i < a.Length; i++) if (a[i].Id == id) return a[i];
            return null;
        }

        static int[] Take(int[] curve, int n)
        {
            var p = new int[n];
            for (int i = 0; i < n; i++) p[i] = curve[i];
            return p;
        }

        static ImprintDef I(string id, string name, ImprintStat stat, float per, int[] prices, bool active, string text)
        {
            return new ImprintDef { Id = id, Name = name, IconKey = "imprint:" + id, Stat = stat, PerLevel = per, Prices = prices, Active = active, Text = text };
        }

        static ImprintDef[] Build()
        {
            return new[]
            {
                I("tough_skin", "굳은 살", ImprintStat.MaxHp, 0.04f, CurveB, true, "최대 HP +4%"),
                I("honed_edge", "벼린 날", ImprintStat.Damage, 0.03f, CurveB, true, "피해 +3%"),
                I("swift_feet", "빠른 발", ImprintStat.MoveSpeed, 0.02f, CurveA, true, "이동 속도 +2%"),
                I("wide_hands", "넓은 손", ImprintStat.Pickup, 0.10f, CurveA, true, "획득 반경 +10%"),
                I("bright_eyes", "밝은 눈", ImprintStat.Xp, 0.03f, CurveB, true, "경험치 +3%"),
                I("long_breath", "긴 숨", ImprintStat.Cooldown, 0.02f, CurveA, false, "재사용 대기 −2%"),
                I("stubborn_soul", "질긴 혼", ImprintStat.Revive, 1f, Take(CurveC, 2), false, "판당 부활 +1회"),
                I("choose_again", "다시 고르기", ImprintStat.Reroll, 1f, Take(CurveA, 3), true, "다시 뽑기 +1회"),
                I("deep_vessel_active", "깊은 그릇(액티브)", ImprintStat.ActiveSlot, 1f, new[] { CurveC[3] }, false, "액티브 칸 +1 (5 → 6)"),
                I("deep_vessel_passive", "깊은 그릇(패시브)", ImprintStat.PassiveSlot, 1f, new[] { CurveC[4] }, false, "패시브 칸 +1 (4 → 5)"),
                I("ember_scent", "혼불 냄새", ImprintStat.Embers, 0.04f, CurveB, false, "혼불 획득 +4%"),
                I("soul_lure", "영혼 끌림", ImprintStat.SoulDrop, 0.08f, CurveA, false, "영혼 드롭 +8%"),
                I("first_breath", "첫 숨", ImprintStat.StartLevel, 1f, CurveC, false, "시작 레벨 +1"),
            };
        }
    }
}
