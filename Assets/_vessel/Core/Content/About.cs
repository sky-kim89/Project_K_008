using Vessel.Core.Growth;
using Vessel.Core.Skills;

namespace Vessel.Core.Content
{
    /// <summary>
    /// M7b: "무슨 스킬인지" 설명 문장 (하늘 2026-12-13 "카드가 무슨 스킬인지 설명이 더 중요해").
    /// 카드·영혼·합성·그릇 선택·도감·각인 화면이 이름 아래에 보여 주는 한두 문장. 단계별 한 줄(StageText)은 "이번 단계에서 뭐가 바뀌는지",
    /// 여기는 "이게 뭔지". 근거: 기획서 4.4(스킬 단계표 Lv.1 칸)·4.6(이동형)·4.7(그릇 재능 표)·4.8(영혼)·4.9(합성)·5.5(각인).
    /// 원작 SoulLevelUpPopup이 카드 가운데 About 상자에 스킬 Description을 크게 쓰는 것과 같은 자리.
    /// 모든 id에 문장이 있는지는 테스트(M7bTests)가 검사.
    /// </summary>
    public static class About
    {
        static readonly string[,] SkillText =
        {
            { "slash", "앞의 적을 부채꼴로 베는 근접 공격. 적이 칼끝에 닿을 거리로 오면 저절로 휘두른다." },
            { "sword_wave", "칼을 휘둘러 초승달 모양 검기를 앞으로 날린다. 멀리 있는 적까지 닿는 검사의 원거리 공격." },
            { "whirl", "몸을 한 바퀴 돌며 둘레의 적을 한꺼번에 벤다. 둘러싸였을 때 가장 강하다." },
            { "issen", "혼 분신이 앞으로 내달리며 길 위의 적을 한 번에 베고 사라진다. 이동형: 구르기 대신 장착할 수 있다." },
            { "quick_shot", "가장 가까운 적에게 화살을 빠르게 쏜다. 궁수의 기본 공격." },
            { "piercing_shot", "굵은 화살이 일직선으로 적을 모두 꿰뚫고 빛줄기를 남긴다." },
            { "arrow_rain", "적이 가장 많이 몰린 곳에 화살이 비처럼 쏟아진다." },
            { "fire_bolt", "불덩이를 날려 맞은 자리에 작은 폭발을 일으킨다. 화염마법사의 기본 공격." },
            { "flame_cloak", "몸 둘레에 불 고리를 둘러 닿는 적을 계속 태운다." },
            { "meteor", "그림자로 떨어질 자리를 알린 뒤 운석이 떨어져 넓게 터진다." },
            { "throwing_knife", "움직이는 방향으로 단검을 던진다. 어느 직업이나 배울 수 있다." },
            { "powder_trap", "발밑에 화약 덫을 깔아 두고, 적이 밟으면 터진다." },
            { "leap_shockwave", "혼 분신이 적이 몰린 곳으로 뛰어올라 착지하며 고리 충격파를 낸다. 이동형: 구르기 대신 장착할 수 있다." },
            { "sword_storm", "검사의 필살기. 사방 열두 갈래로 대검기를 날려 화면의 적을 전부 꿰뚫는다." },
            { "sky_volley", "궁수의 필살기. 적이 몰린 여섯 곳에 동시에 화살비를 쏟는다." },
            { "great_meteor", "화염마법사의 필살기. 거대한 운석이 떨어져 넓은 땅을 불바다로 만든다." },
        };

        static readonly string[,] TalentText =
        {
            // 그릇 재능 22 (기획서 4.7) — 가진 스킬 전부의 모양을 바꿈
            { "piercing_breath", "발사체가 적을 꿰뚫고 지나가 뒤의 적까지 맞힌다." },
            { "thick_soul", "발사체와 검기가 굵어져 더 넓게 맞힌다." },
            { "wide_vessel", "폭발·장판·고리 같은 원형 범위가 실제로 커진다." },
            { "quick_pulse", "가진 스킬이 전부 더 자주 나간다." },
            { "pulling_hand", "경험치 구슬을 더 멀리서 끌어온다." },
            { "second_look", "이번 판 카드 다시 뽑기 횟수가 늘어난다." },
            { "lasting_ground", "장판과 오라가 더 오래 남는다." },
            { "mark_hunt", "정예·보스에 표식을 박고, 발사체가 표식 쪽으로 휜다." },
            { "splitting_soul", "모든 발사체가 부채꼴로 갈라져 더 많이 나간다." },
            { "rebounding_soul", "발사체가 적 사이를 튀며 여러 마리를 맞힌다." },
            { "echo", "스킬이 확률로 0.4초 뒤 반투명하게 한 번 더 나간다." },
            { "aftershock", "범위 스킬이 터진 자리 옆에 작은 2차 폭발이 일어난다." },
            { "soul_storm", "일정 시간마다 화면의 구슬을 전부 빨아들인다." },
            { "hungry_vessel", "구슬을 주울 때 확률로 몸에서 혼불 파동이 터진다." },
            { "seal", "카드를 봉인해 이번 판에 다시 안 나오게 한다." },
            { "hold", "카드 한 장을 보류해 다음 레벨업에 다시 나오게 한다." },
            { "soul_orbit", "담은 영혼마다 혼불 구슬 하나가 몸 주위를 돈다." },
            { "overlapping_shadow", "이동형 스킬의 혼 분신이 늘어난다." },
            { "last_flame", "체력 30% 아래에서 모든 스킬이 푸른 불꽃이 되고 범위가 커진다." },
            { "fourth_card", "레벨업 카드가 4장 나온다." },
            { "overflowing_soul", "스킬을 몇 번 쓸 때마다 다음 스킬이 2배 크기로 나간다." },
            { "big_vessel", "영혼 칸이 늘고 몸 변화 효과가 커진다." },
            // 직업 재능 6 — 그 직업 스킬만
            { "blade_edge", "검사 스킬의 검기·베기 폭과 범위가 넓어진다." },
            { "blade_rhythm", "검사 스킬이 더 자주 나간다." },
            { "hawk_eye", "궁수 스킬의 화살이 굵어지고 더 멀리 날아간다." },
            { "full_quiver", "궁수 스킬이 더 자주 나간다." },
            { "spreading_fire", "화염마법사 스킬의 불길 범위가 넓어진다." },
            { "kindling", "화염마법사 스킬이 더 자주 나간다." },
        };

        static readonly string[,] PassiveText =
        {
            { "vampiric", "적을 처치할 때마다 체력을 조금씩 되찾는다." },
            { "deep_breath", "모든 스킬의 재사용 대기가 줄어든다." },
            { "sharp_eye", "치명타가 더 자주 터진다." },
            { "finishing_blow", "체력이 30% 아래로 떨어진 적에게 더 큰 피해를 준다." },
            { "sturdy_legs", "더 빨리 움직인다." },
            { "tough_body", "최대 체력이 늘어난다." },
            { "vital_strike", "치명타 확률과 치명타 피해가 함께 오른다." },
            { "hunter_sense", "구슬에서 얻는 경험치가 늘어난다." },
        };

        static readonly string[,] SoulText =
        {
            { "soul_slime_green", "끈적한 초록 슬라임의 혼. 몸이 묵직해지고 체력이 는다. 발사체가 끈적하게 굵어진다." },
            { "soul_slime_blue", "번지는 푸른 슬라임의 혼. 구슬을 멀리서 끌어오고 범위가 퍼진다." },
            { "soul_wolf", "날랜 그림자 늑대의 혼. 몸이 가볍고 길어져 빨라지고, 스킬이 자주 나간다." },
            { "soul_void_eye", "멀리 보는 공허의 눈의 혼. 치명타가 늘고 사거리가 길어진다." },
            { "soul_boar", "우직한 멧돼지의 혼. 몸이 크고 무거워져 적을 멀리 밀쳐 낸다." },
            { "soul_berserker", "고블린 광전사의 혼. 몸이 커지고 공격이 거세진다." },
        };

        static readonly string[,] ImprintText =
        {
            { "tough_skin", "판을 시작할 때 최대 체력이 늘어나 있다." },
            { "honed_edge", "모든 스킬의 피해가 늘어난다." },
            { "swift_feet", "더 빨리 움직인다." },
            { "wide_hands", "구슬·영혼을 더 멀리서 줍는다." },
            { "bright_eyes", "구슬에서 얻는 경험치가 늘어난다." },
            { "long_breath", "모든 스킬의 재사용 대기가 줄어든다." },
            { "stubborn_soul", "판마다 쓰러져도 다시 일어난다." },
            { "choose_again", "판마다 카드 다시 뽑기가 늘어난다." },
            { "deep_vessel_active", "액티브 스킬 칸이 하나 늘어난다." },
            { "deep_vessel_passive", "패시브 칸이 하나 늘어난다." },
            { "ember_scent", "판이 끝날 때 받는 혼불이 늘어난다." },
            { "soul_lure", "적이 영혼을 더 자주 떨어뜨린다." },
            { "first_breath", "더 높은 레벨에서 판을 시작한다." },
        };

        static string Find(string[,] table, string id)
        {
            if (id == null) return "";
            for (int i = 0; i < table.GetLength(0); i++) if (table[i, 0] == id) return table[i, 1];
            return "";
        }

        /// <summary>스킬이 무엇인지. 합성 결과는 합성 설명(재료 A의 모양 + 새 성질).</summary>
        public static string Skill(SkillDef d)
        {
            if (d == null) return "";
            if (d.IsFusion && d.FusionIndex >= 0 && d.FusionIndex < Fusions.All.Length)
                return Fusions.All[d.FusionIndex].Name + ": " + Fusions.All[d.FusionIndex].Text + ". " + d.FusedFrom.Name + "의 갈래 모양을 그대로 잇는다.";
            return Find(SkillText, d.Id);
        }

        public static string Skill(string id) { return Find(SkillText, id); }
        public static string Talent(string id) { return Find(TalentText, id); }
        public static string Passive(string id) { return Find(PassiveText, id); }
        public static string Soul(string id) { return Find(SoulText, id); }
        public static string Imprint(string id) { return Find(ImprintText, id); }

        /// <summary>영혼 계통 이름 (SoulDef.Lineage).</summary>
        public static string Lineage(string lineage)
        {
            switch (lineage)
            {
                case "slime": return "슬라임 계통";
                case "beast": return "짐승 계통";
                case "void": return "공허 계통";
                case "brute": return "거한 계통";
                default: return lineage ?? "";
            }
        }

        /// <summary>합성 종류 이름(카드 띠).</summary>
        public static string FusionKindName(FusionKind k)
        {
            switch (k)
            {
                case FusionKind.Awaken: return "각성 · 스킬 + 패시브";
                case FusionKind.Merge: return "융합 · 스킬 + 스킬";
                default: return "변이 · 스킬 + 영혼";
            }
        }

        /// <summary>
        /// 이 스킬·패시브·영혼(id)이 재료로 들어가는 합성 한 줄들("회전 베기 Lv.5 + 흡혈 본능 → 피안개 선풍").
        /// 카드·영혼 창에서 "합성 짝"을 미리 알려 줌(기획서 4.9 "미리 알기"). 화면을 열 때만 부름.
        /// </summary>
        public static System.Collections.Generic.List<string> FusionUses(string id)
        {
            var list = new System.Collections.Generic.List<string>();
            if (id == null) return list;
            var all = Fusions.All;
            for (int i = 0; i < all.Length; i++)
            {
                FusionDef f = all[i];
                if (f.SkillA != id && f.MaterialB != id) continue;
                SkillDef a = SkillCatalog.Get(f.SkillA);
                list.Add((a != null ? a.Name : f.SkillA) + " Lv.5 + " + BuildSummary.MaterialName(f) + " → " + f.Name);
            }
            return list;
        }
    }
}
