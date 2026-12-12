using System.Collections.Generic;
using System.Globalization;
using Vessel.Core.Skills;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 카드의 "지금 → 다음" 한 컷을 첫 플레이어블에서는 글 + 숫자 비교로 (계획 M5 S07 대체 규칙을 M2에 앞당김).
    /// 보이는 값이 바뀐 것만 줄로: "개수 1 → 3", "폭발 반경 1.6 → 3칸", "유도 없음 → 있음".
    /// 화면을 열 때만 부름(틱 경로 아님).
    /// </summary>
    public static class CardDiff
    {
        public static List<string> Lines(SkillParams before, SkillParams after)
        {
            var lines = new List<string>();
            if (after == null) return lines;
            if (before == null)
            {
                lines.Add("새 스킬");
                return lines;
            }
            Int(lines, "베는 방향", before.SwingDirs, after.SwingDirs);
            Num(lines, "베기 각", before.ArcDeg, after.ArcDeg, "°");
            Flag(lines, "검기", before.WaveShare > 0f, after.WaveShare > 0f);
            Int(lines, "개수", before.Count, after.Count);
            Int(lines, "연사", before.BurstCount, after.BurstCount);
            Int(lines, "뒤로", before.BackCount, after.BackCount);
            Int(lines, "궤도", before.OrbitCount, after.OrbitCount);
            Num(lines, "범위 반경", before.Radius, after.Radius, "칸");
            Num(lines, "크기", before.Size, after.Size, "칸");
            Num(lines, "사거리", before.Range, after.Range, "칸");
            Pierce(lines, before.Pierce, after.Pierce);
            Int(lines, "튕김", before.Bounce + before.LastBounce + before.WallBounce, after.Bounce + after.LastBounce + after.WallBounce);
            Int(lines, "불똥", before.SplitCount, after.SplitCount);
            Num(lines, "잔류", before.LingerSeconds, after.LingerSeconds, "초");
            Int(lines, "여진·연속", before.Repeats, after.Repeats);
            Num(lines, "궤도 반경", before.OrbitRadius, after.OrbitRadius, "칸");
            Num(lines, "맥동", before.PulseRadius, after.PulseRadius, "칸");
            Int(lines, "맥동 겹", before.PulseCount, after.PulseCount);
            Num(lines, "퍼짐", before.ExpandTo, after.ExpandTo, "칸");
            Num(lines, "지속", before.Duration, after.Duration, "초");
            Flag(lines, "유도", before.Homing, after.Homing);
            Flag(lines, "되돌아옴", before.Returns, after.Returns);
            Flag(lines, "따라다님", before.FollowPlayer || before.Emit == Emit.FollowArea, after.FollowPlayer || after.Emit == Emit.FollowArea);
            Flag(lines, "상시", before.Persistent, after.Persistent);
            Flag(lines, "꼬리 장판", before.TrailInterval > 0f, after.TrailInterval > 0f);
            Flag(lines, "밀고 감", before.PushAlong, after.PushAlong);
            Flag(lines, "별 모양", before.StarPattern, after.StarPattern);
            Flag(lines, "끝점 회전", before.EndSpin, after.EndSpin);
            Flag(lines, "겹치면 폭발", before.OverlapBlast, after.OverlapBlast);
            Flag(lines, "연쇄", before.ChainRadius > 0f, after.ChainRadius > 0f);
            Flag(lines, "끌어당김", before.Pull > 0f || before.PullBeforeBlast, after.Pull > 0f || after.PullBeforeBlast);
            Flag(lines, "둔화", before.SlowShare > 0f, after.SlowShare > 0f);
            if (before.Emit != after.Emit) lines.Add("모양 " + EmitName(before.Emit) + " → " + EmitName(after.Emit));
            if (after.Damage != before.Damage) lines.Add("피해 " + F(before.Damage) + " → " + F(after.Damage));
            return lines;
        }

        /// <summary>카드 종류에 맞는 "지금 → 다음" 줄(재능·패시브는 단계 문구, 스킬은 값 비교).</summary>
        public static List<string> For(Card c)
        {
            switch (c.Kind)
            {
                case CardKind.Talent: return Stages(c.Talent.StageText, c.FromLevel, c.ToLevel, c.Talent.Kind == TalentKind.Job ? "직업 재능" : "그릇 재능");
                case CardKind.Passive: return Stages(c.Passive.StageText, c.FromLevel, c.ToLevel, "패시브");
                default: return Lines(c.Before, c.After);
            }
        }

        static List<string> Stages(string[] text, int from, int to, string kind)
        {
            var lines = new List<string>();
            lines.Add(kind + " " + from + "단계 → " + to + "단계");
            lines.Add("지금: " + (from > 0 && text != null && from - 1 < text.Length ? text[from - 1] : "없음"));
            lines.Add("다음: " + (text != null && to - 1 < text.Length ? text[to - 1] : ""));
            return lines;
        }

        static void Int(List<string> lines, string label, int a, int b)
        {
            if (a != b) lines.Add(label + " " + a + " → " + b);
        }

        static void Num(List<string> lines, string label, float a, float b, string unit)
        {
            if (a != b) lines.Add(label + " " + F(a) + " → " + F(b) + unit);
        }

        static void Flag(List<string> lines, string label, bool a, bool b)
        {
            if (a != b) lines.Add(label + " " + (a ? "있음" : "없음") + " → " + (b ? "있음" : "없음"));
        }

        static void Pierce(List<string> lines, int a, int b)
        {
            if (a != b) lines.Add("관통 " + P(a) + " → " + P(b));
        }

        static string P(int v) { return v < 0 ? "전부" : v.ToString(CultureInfo.InvariantCulture); }

        static string F(float v) { return v.ToString("0.#", CultureInfo.InvariantCulture); }

        public static string EmitName(Emit e)
        {
            switch (e)
            {
                case Emit.Nearest: return "가까운 적";
                case Emit.Fan: return "부채꼴";
                case Emit.Burst: return "연사";
                case Emit.Radial: return "사방";
                case Emit.DensestArea: return "밀집 지점";
                case Emit.AroundSelf: return "몸 주위";
                case Emit.Orbit: return "궤도";
                case Emit.FollowArea: return "따라다님";
                case Emit.TrailDrop: return "발밑";
                case Emit.CloneDash: return "분신 돌진";
                case Emit.CloneLeap: return "분신 도약";
                case Emit.MoveDir: return "이동 방향";
                case Emit.Arc: return "앞 베기";
            }
            return e.ToString();
        }
    }
}
