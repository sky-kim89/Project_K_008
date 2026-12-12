using System.Collections.Generic;
using System.Globalization;
using Vessel.Core.Skills;

namespace Vessel.Core.Growth
{
    /// <summary>
    /// 카드의 "지금 → 다음" 줄 (계획 M5 S07 대체 규칙을 M2에 앞당김). 보이는 값이 바뀐 것만: "개수 1 → 3", "폭발 반경 1.6 → 3칸".
    /// M7b(하늘 "오르는 스탯에 대한 정보를 원본 게임처럼 아이콘 활용해서"): 줄마다 **원작 아이콘 키**(stat:Attack · ui:range …,
    /// 원작 SoulIconSet과 같은 이름 규칙 — Bridge/AssetTable.IconFile)를 붙인 DiffLine으로. 화면은 [아이콘] 이름  지금 → 다음.
    /// 원작 SoulLevelUpPopup이 스탯 카드에 "[스탯 아이콘] 전투 수치 +n" 줄을 쓰는 것과 같은 모양.
    /// 재능·패시브는 단계의 수정치(Modifier)에서, 영혼은 Lv당 값에서 같은 줄을 만든다. 화면을 열 때만 부름(틱 경로 아님).
    /// </summary>
    public static class CardDiff
    {
        /// <summary>한 줄: 아이콘 키 · 이름 · 지금(null = 새로 얻음) · 다음.</summary>
        public struct DiffLine
        {
            public string Icon, Label, From, To;

            public DiffLine(string icon, string label, string from, string to) { Icon = icon; Label = label; From = from; To = to; }

            public override string ToString() { return From == null ? Label + " " + To : Label + " " + From + " → " + To; }
        }

        // ------------------------------------------------------------------ 스킬 값

        public static List<string> Lines(SkillParams before, SkillParams after) { return Strings(Entries(before, after)); }

        public static List<DiffLine> Entries(SkillParams before, SkillParams after)
        {
            var lines = new List<DiffLine>();
            if (after == null) return lines;
            if (before == null)
            {
                lines.Add(new DiffLine("ui:skill", "새 스킬", null, "Lv.1"));
                return lines;
            }
            Int(lines, "pattern:Whirl", "베는 방향", before.SwingDirs, after.SwingDirs);
            Num(lines, "pattern:Slash", "베기 각", before.ArcDeg, after.ArcDeg, "°");
            Flag(lines, "skill:sword_wave", "검기", before.WaveShare > 0f, after.WaveShare > 0f);
            Int(lines, "stat:DoubleHit", "개수", before.Count, after.Count);
            Int(lines, "skill:flurry", "연사", before.BurstCount, after.BurstCount);
            Int(lines, "pattern:KeepDistance", "뒤로", before.BackCount, after.BackCount);
            Int(lines, "skill:sbn_wandering_wraith", "궤도", before.OrbitCount, after.OrbitCount);
            Num(lines, "ui:range", "범위 반경", before.Radius, after.Radius, "칸");
            Num(lines, "ui:expand", "크기", before.Size, after.Size, "칸");
            Num(lines, "stat:Accuracy", "사거리", before.Range, after.Range, "칸");
            Pierce(lines, before.Pierce, after.Pierce);
            Int(lines, "skill:recoil_shot", "튕김", before.Bounce + before.LastBounce + before.WallBounce, after.Bounce + after.LastBounce + after.WallBounce);
            Int(lines, "skill:flame_burst", "불똥", before.SplitCount, after.SplitCount);
            Num(lines, "stat:BuffDuration", "잔류", before.LingerSeconds, after.LingerSeconds, "초");
            Int(lines, "skill:earth_shatter", "여진·연속", before.Repeats, after.Repeats);
            Num(lines, "ui:range", "궤도 반경", before.OrbitRadius, after.OrbitRadius, "칸");
            Num(lines, "skill:arcane_burst", "맥동", before.PulseRadius, after.PulseRadius, "칸");
            Int(lines, "skill:arcane_burst", "맥동 겹", before.PulseCount, after.PulseCount);
            Num(lines, "skill:gust_burst", "퍼짐", before.ExpandTo, after.ExpandTo, "칸");
            Num(lines, "stat:BuffDuration", "지속", before.Duration, after.Duration, "초");
            Flag(lines, "ui:follow", "유도", before.Homing, after.Homing);
            Flag(lines, "ui:scroll_return", "되돌아옴", before.Returns, after.Returns);
            Flag(lines, "ui:follow", "따라다님", before.FollowPlayer || before.Emit == Emit.FollowArea, after.FollowPlayer || after.Emit == Emit.FollowArea);
            Flag(lines, "ui:preserve", "상시", before.Persistent, after.Persistent);
            Flag(lines, "skill:fire_wall", "꼬리 장판", before.TrailInterval > 0f, after.TrailInterval > 0f);
            Flag(lines, "ui:knockback", "밀고 감", before.PushAlong, after.PushAlong);
            Flag(lines, "skill:phantom_dance", "별 모양", before.StarPattern, after.StarPattern);
            Flag(lines, "pattern:Whirl", "끝점 회전", before.EndSpin, after.EndSpin);
            Flag(lines, "skill:flame_burst", "겹치면 폭발", before.OverlapBlast, after.OverlapBlast);
            Flag(lines, "stat:ChainBonus", "연쇄", before.ChainRadius > 0f, after.ChainRadius > 0f);
            Flag(lines, "skill:drag_in", "끌어당김", before.Pull > 0f || before.PullBeforeBlast, after.Pull > 0f || after.PullBeforeBlast);
            Flag(lines, "status:Slow", "둔화", before.SlowShare > 0f, after.SlowShare > 0f);
            if (before.Emit != after.Emit) lines.Add(new DiffLine("ui:skill", "모양", EmitName(before.Emit), EmitName(after.Emit)));
            if (after.Damage != before.Damage) lines.Add(new DiffLine("stat:Attack", "피해", F(before.Damage), F(after.Damage)));
            if (after.Cooldown != before.Cooldown && after.Cooldown > 0f) lines.Add(new DiffLine("ui:cooldown", "재사용", F(before.Cooldown) + "초", F(after.Cooldown) + "초"));
            return lines;
        }

        /// <summary>카드 종류에 맞는 줄(재능·패시브는 단계 문구, 스킬은 값 비교) — 문자열판(M2~M7a와 같은 내용).</summary>
        public static List<string> For(Card c)
        {
            switch (c.Kind)
            {
                case CardKind.Talent: return Stages(c.Talent.StageText, c.FromLevel, c.ToLevel, c.Talent.Kind == TalentKind.Job ? "직업 재능" : "그릇 재능");
                case CardKind.Passive: return Stages(c.Passive.StageText, c.FromLevel, c.ToLevel, "패시브");
                default: return Lines(c.Before, c.After);
            }
        }

        /// <summary>M7b: 카드 종류에 맞는 아이콘 줄. 재능·패시브 = 단계 수정치, 스탯 = 최대 체력, 스킬 = 값 비교.</summary>
        public static List<DiffLine> EntriesFor(Card c)
        {
            switch (c.Kind)
            {
                case CardKind.Talent: return ModEntries(c.Talent.At(c.FromLevel), c.Talent.At(c.ToLevel));
                case CardKind.Passive: return ModEntries(c.Passive.At(c.FromLevel), c.Passive.At(c.ToLevel));
                case CardKind.Stat:
                    return new List<DiffLine> { new DiffLine(StatIcon(ModStat.MaxHp), "최대 체력", null, "+10") };
                default: return Entries(c.Kind == CardKind.NewSkill || c.Kind == CardKind.Ultimate ? null : c.Before, c.After);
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

        // ------------------------------------------------------------------ 수정치(재능·패시브·영혼)

        /// <summary>
        /// 단계 수정치 두 묶음(누적값)의 차이: 다음 묶음에 있는 항목마다 "[아이콘] 이름(범위)  지금 → 다음". from이 null이면 새로 얻음(지금 = 없음).
        /// </summary>
        public static List<DiffLine> ModEntries(Modifier[] from, Modifier[] to)
        {
            var lines = new List<DiffLine>();
            if (to == null) return lines;
            for (int i = 0; i < to.Length; i++)
            {
                Modifier m = to[i];
                float before = 0f;
                bool had = false;
                if (from != null)
                    for (int k = 0; k < from.Length; k++)
                        if (from[k].Stat == m.Stat && from[k].Scope == m.Scope && from[k].ScopeArg == m.ScopeArg) { before = from[k].Value; had = true; }
                lines.Add(new DiffLine(StatIcon(m.Stat), StatName(m.Stat) + ScopeName(m), had ? Value(m.Stat, before) : (from == null ? null : "없음"), Value(m.Stat, m.Value)));
            }
            return lines;
        }

        /// <summary>영혼(값은 Lv.1 기준, Lv마다 ×Lv): 지금 Lv(0 = 처음 담음) → Lv+1의 특징·변형 줄 + 몸무게.</summary>
        public static List<DiffLine> SoulEntries(SoulDef d, int level)
        {
            var lines = new List<DiffLine>();
            if (d == null) return lines;
            AddScaled(lines, d.Feature, level);
            AddScaled(lines, d.Variant, level);
            if (d.WeightAdd != 0f)
                lines.Add(new DiffLine("stat:BodyWeight", "몸무게", level > 0 ? Signed(d.WeightAdd * level) : null, Signed(d.WeightAdd * (level + 1))));
            return lines;
        }

        static void AddScaled(List<DiffLine> lines, Modifier[] mods, int level)
        {
            if (mods == null) return;
            for (int i = 0; i < mods.Length; i++)
            {
                Modifier m = mods[i];
                lines.Add(new DiffLine(StatIcon(m.Stat), StatName(m.Stat) + ScopeName(m), level > 0 ? Value(m.Stat, m.Value * level) : null, Value(m.Stat, m.Value * (level + 1))));
            }
        }

        /// <summary>수정치 항목의 원작 아이콘 키 (원작 3.Textures/Icons/SoulMercenaries/ 파일 이름 규칙).</summary>
        public static string StatIcon(ModStat s)
        {
            switch (s)
            {
                case ModStat.Count: return "stat:DoubleHit";
                case ModStat.Pierce: return "ui:pierce";
                case ModStat.Bounce: return "skill:recoil_shot";
                case ModStat.Size: return "ui:expand";
                case ModStat.Area: return "ui:range";
                case ModStat.Duration: return "stat:BuffDuration";
                case ModStat.Cooldown: return "ui:cooldown";
                case ModStat.Damage: return "stat:Attack";
                case ModStat.Range: return "stat:Accuracy";
                case ModStat.Knockback: return "ui:knockback";
                case ModStat.Aftershock: return "skill:earth_shatter";
                case ModStat.Echo: return "stat:FreeSkillChance";
                case ModStat.CloneCount: return "skill:phantom_dance";
                case ModStat.MaxHp: return "stat:MaxHp";
                case ModStat.MoveSpeed: return "stat:MoveSpeed";
                case ModStat.PickupRadius: return "stat:LootFind";
                case ModStat.XpGain: return "guild:experience";
                case ModStat.CritChance: return "stat:CritChance";
                case ModStat.CritDamage: return "stat:CritDamage";
                case ModStat.Execute: return "stat:ExecuteBonus";
                case ModStat.KillHeal: return "stat:LifeSteal";
                case ModStat.Rerolls: return "guild:free_reroll";
                case ModStat.SealCharges: return "skill:soul_seal";
                case ModStat.HoldCharges: return "ui:preserve";
                case ModStat.ExtraCard: return "guild:refresh";
                case ModStat.SoulSlots: return "ui:soul";
                case ModStat.MarkHunt: return "skill:hex_brand";
                case ModStat.OrbStorm: return "skill:sbn_soul_storm";
                case ModStat.HungryVessel: return "skill:soul_devour";
                case ModStat.SoulOrbit: return "skill:sbn_wandering_wraith";
                case ModStat.LastFlame: return "skill:fire_enchant";
                case ModStat.Overflow: return "skill:soul_harvest";
            }
            return "ui:info";
        }

        public static string StatName(ModStat s)
        {
            switch (s)
            {
                case ModStat.Count: return "개수";
                case ModStat.Pierce: return "관통";
                case ModStat.Bounce: return "튕김";
                case ModStat.Size: return "크기";
                case ModStat.Area: return "범위";
                case ModStat.Duration: return "지속";
                case ModStat.Cooldown: return "재사용";
                case ModStat.Damage: return "피해";
                case ModStat.Range: return "사거리";
                case ModStat.Knockback: return "밀쳐 냄";
                case ModStat.Aftershock: return "여진";
                case ModStat.Echo: return "메아리 확률";
                case ModStat.CloneCount: return "분신";
                case ModStat.MaxHp: return "최대 체력";
                case ModStat.MoveSpeed: return "이동 속도";
                case ModStat.PickupRadius: return "흡수 반경";
                case ModStat.XpGain: return "경험치";
                case ModStat.CritChance: return "치명타 확률";
                case ModStat.CritDamage: return "치명타 피해";
                case ModStat.Execute: return "약한 적 피해";
                case ModStat.KillHeal: return "처치 회복";
                case ModStat.Rerolls: return "다시 뽑기";
                case ModStat.SealCharges: return "봉인";
                case ModStat.HoldCharges: return "보류";
                case ModStat.ExtraCard: return "카드 장 수";
                case ModStat.SoulSlots: return "영혼 칸";
                case ModStat.MarkHunt: return "표식";
                case ModStat.OrbStorm: return "혼 폭풍";
                case ModStat.HungryVessel: return "혼불 파동";
                case ModStat.SoulOrbit: return "영혼 궤도";
                case ModStat.LastFlame: return "끝의 불꽃";
                case ModStat.Overflow: return "넘치는 혼";
            }
            return s.ToString();
        }

        static string ScopeName(Modifier m)
        {
            switch (m.Scope)
            {
                case ModScope.Tag:
                    switch (m.ScopeArg)
                    {
                        case "projectile": return " (발사체)";
                        case "area": return " (범위 스킬)";
                        case "fire": return " (불 스킬)";
                        case "steel": return " (검 스킬)";
                        case "arrow": return " (활 스킬)";
                        case "movement": return " (이동형)";
                        default: return " (" + m.ScopeArg + ")";
                    }
                case ModScope.Job: return " (" + Content.Names.Job(m.ScopeArg) + " 스킬)";
                case ModScope.Skill:
                    var d = Content.SkillCatalog.Get(m.ScopeArg);
                    return " (" + (d != null ? d.Name : m.ScopeArg) + ")";
            }
            return "";
        }

        /// <summary>수정치 값 문구: 비율은 +25%, 재사용은 −8%, 개수는 +1, 처치 회복은 +0.3.</summary>
        public static string Value(ModStat s, float v)
        {
            switch (s)
            {
                case ModStat.Count: case ModStat.Pierce: case ModStat.Bounce: case ModStat.Aftershock: case ModStat.CloneCount:
                case ModStat.Rerolls: case ModStat.SealCharges: case ModStat.HoldCharges: case ModStat.ExtraCard: case ModStat.SoulSlots:
                    return "+" + ((int)System.Math.Round(v)).ToString(CultureInfo.InvariantCulture);
                case ModStat.KillHeal: return "+" + F(v);
                case ModStat.Cooldown: return "−" + Pct(v);
                case ModStat.MarkHunt: case ModStat.OrbStorm: case ModStat.HungryVessel: case ModStat.SoulOrbit: case ModStat.LastFlame: case ModStat.Overflow:
                    return F(v) + "단계";
                default: return "+" + Pct(v);
            }
        }

        static string Pct(float v) { return (v * 100f).ToString("0.#", CultureInfo.InvariantCulture) + "%"; }

        static string Signed(float v) { return (v >= 0f ? "+" : "−") + System.Math.Abs(v).ToString("0.##", CultureInfo.InvariantCulture); }

        /// <summary>이 파일이 쓰는 아이콘 키 전부(카탈로그에 넣을 목록 + 파일이 있는지 테스트).</summary>
        public static string[] AllIconKeys()
        {
            var keys = new List<string>
            {
                "ui:skill", "pattern:Whirl", "pattern:Slash", "skill:sword_wave", "stat:DoubleHit", "skill:flurry", "pattern:KeepDistance",
                "skill:sbn_wandering_wraith", "ui:range", "ui:expand", "stat:Accuracy", "ui:pierce", "skill:recoil_shot", "skill:flame_burst",
                "stat:BuffDuration", "skill:earth_shatter", "skill:arcane_burst", "skill:gust_burst", "ui:follow", "ui:scroll_return",
                "ui:preserve", "skill:fire_wall", "ui:knockback", "skill:phantom_dance", "stat:ChainBonus", "skill:drag_in", "status:Slow",
                "stat:Attack", "ui:cooldown", "stat:BodyWeight", "ui:info",
            };
            foreach (ModStat s in System.Enum.GetValues(typeof(ModStat)))
            {
                string k = StatIcon(s);
                if (!keys.Contains(k)) keys.Add(k);
            }
            return keys.ToArray();
        }

        // ------------------------------------------------------------------ 줄 만들기

        static List<string> Strings(List<DiffLine> entries)
        {
            var list = new List<string>(entries.Count);
            for (int i = 0; i < entries.Count; i++) list.Add(entries[i].ToString());
            return list;
        }

        static void Int(List<DiffLine> lines, string icon, string label, int a, int b)
        {
            if (a != b) lines.Add(new DiffLine(icon, label, a.ToString(CultureInfo.InvariantCulture), b.ToString(CultureInfo.InvariantCulture)));
        }

        static void Num(List<DiffLine> lines, string icon, string label, float a, float b, string unit)
        {
            if (a != b) lines.Add(new DiffLine(icon, label, F(a) + unit, F(b) + unit));
        }

        static void Flag(List<DiffLine> lines, string icon, string label, bool a, bool b)
        {
            if (a != b) lines.Add(new DiffLine(icon, label, a ? "있음" : "없음", b ? "있음" : "없음"));
        }

        static void Pierce(List<DiffLine> lines, int a, int b)
        {
            if (a != b) lines.Add(new DiffLine("ui:pierce", "관통", P(a), P(b)));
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
