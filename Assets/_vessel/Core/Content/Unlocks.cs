namespace Vessel.Core.Content
{
    /// <summary>해금 조건 종류: 환생 횟수 ≥ n / 구역 n 보스 처치 / 직업 숙달(보스 처치 수) ≥ n / 누적·최대 수치 ≥ n / 숙달한 직업 수 ≥ n / 고행 단계 ≥ n.</summary>
    public enum UnlockCond { Reincarnations, ZoneBoss, JobMastery, Counter, MasteredJobs, Ascension }

    public struct UnlockReq
    {
        public UnlockCond Kind;
        public string Arg;      // 직업 id 또는 수치 이름
        public int Value;
        public UnlockReq(UnlockCond kind, int value, string arg = null) { Kind = kind; Value = value; Arg = arg; }
    }

    /// <summary>해금 하나: 대상 id + 조건 전부(AND). 조건이 없으면 처음부터 열림.</summary>
    public sealed class UnlockRule
    {
        public string Target;
        public UnlockReq[] Reqs;
        public string Text;     // 잠김 표시 문구("4구역 보스 처치")
    }

    /// <summary>
    /// 해금 규칙을 데이터로 (기획서 5.3 직업 묶음 · 5.4 계승 칸 · 8.6 해금 시점 · 4.7 그릇 재능 해금 조건).
    /// 대상 id: "job:…" 직업 · "zone:n" 구역 · "talent:…" 그릇 재능(TalentDef.UnlockId) · "inherit:n" 계승 칸 ·
    /// "soulslot:n" 영혼 칸 · "feature:…" 기능. 첫 플레이어블에 없는 직업·구역도 규칙은 둠(대상만 아직 없음).
    /// 첫 플레이어블: 궁수·화염마법사는 첫 환생에 함께 열림(기획서 5.3 "화염마법사만 앞당김"을 첫 환생으로 읽음 — 하늘 확인 목록).
    /// </summary>
    public static class UnlockTable
    {
        static UnlockRule[] all;

        public static UnlockRule[] All
        {
            get
            {
                if (all == null) all = Build();
                return all;
            }
        }

        static UnlockRule R(string target, string text, params UnlockReq[] reqs) { return new UnlockRule { Target = target, Text = text, Reqs = reqs }; }
        static UnlockReq Rein(int n) { return new UnlockReq(UnlockCond.Reincarnations, n); }
        static UnlockReq Boss(int zone) { return new UnlockReq(UnlockCond.ZoneBoss, zone); }
        static UnlockReq Count(string name, int n) { return new UnlockReq(UnlockCond.Counter, n, name); }

        static UnlockRule[] Build()
        {
            return new[]
            {
                // 직업 (5.3) — 첫 실행은 검사 고정
                R("job:swordsman", "처음부터"),
                R("job:archer", "첫 환생", Rein(1)),
                R("job:fire_mage", "첫 환생 (첫 플레이어블에서 앞당김)", Rein(1)),
                R("job:guardian", "첫 환생", Rein(1)),
                R("job:fighter", "1구역 보스 처치", Boss(1)), R("job:mage", "1구역 보스 처치", Boss(1)),
                R("job:cleric", "1구역 보스 처치", Boss(1)), R("job:pathfinder", "1구역 보스 처치", Boss(1)),
                R("job:ice_mage", "4구역 보스 처치", Boss(4)), R("job:lancer", "4구역 보스 처치", Boss(4)),
                R("job:assassin", "4구역 보스 처치", Boss(4)), R("job:paladin", "4구역 보스 처치", Boss(4)),
                R("job:hexer", "8구역 보스 처치", Boss(8)), R("job:summoner", "8구역 보스 처치", Boss(8)),
                R("job:necromancer", "8구역 보스 처치", Boss(8)), R("job:spellblade", "8구역 보스 처치", Boss(8)),
                R("job:dragoon", "10구역 보스 처치", Boss(10)), R("job:soulbinder", "10구역 보스 처치", Boss(10)),
                // 구역: 앞 구역 보스
                R("zone:1", "처음부터"),
                R("zone:2", "1구역 보스 처치", Boss(1)), R("zone:3", "2구역 보스 처치", Boss(2)), R("zone:4", "3구역 보스 처치", Boss(3)),
                R("zone:5", "4구역 보스 처치", Boss(4)), R("zone:6", "5구역 보스 처치", Boss(5)), R("zone:7", "6구역 보스 처치", Boss(6)),
                R("zone:8", "7구역 보스 처치", Boss(7)), R("zone:9", "8구역 보스 처치", Boss(8)), R("zone:10", "9구역 보스 처치", Boss(9)),
                // 기능 (8.6)
                R("feature:imprints", "첫 환생", Rein(1)),
                R("feature:fusion_codex", "1구역 보스 처치", Boss(1)),
                R("feature:past_life", "환생 5회", Rein(5)),
                R("feature:boss_rush", "4구역 보스 처치", Boss(4)),
                R("feature:ascension", "8구역 보스 처치(1막 엔딩)", Boss(8)),
                R("feature:abyss", "10구역 보스 처치(진 엔딩)", Boss(10)),
                // 계승 칸 (5.4), 영혼 칸 (8.6)
                R("inherit:1", "환생 5회 + 3구역 보스", Rein(5), Boss(3)),
                R("inherit:2", "환생 15회 + 6구역 보스", Rein(15), Boss(6)),
                R("inherit:3", "1막 엔딩 + 직업 5개 숙달", Boss(8), new UnlockReq(UnlockCond.MasteredJobs, 5)),
                R("inherit:4", "진 엔딩 + 고행 5단계", Boss(10), new UnlockReq(UnlockCond.Ascension, 5)),
                R("soulslot:4", "환생 15회 + 6구역 보스", Rein(15), Boss(6)),
                R("soulslot:5", "10구역 보스 처치", Boss(10)),
                // 그릇 재능 (4.7 표의 해금 조건)
                R("talent:lasting_ground", "1구역 보스", Boss(1)),
                R("talent:mark_hunt", "정예 30마리 처치", Count("elite_kills", 30)),
                R("talent:splitting_soul", "환생 3회", Rein(3)),
                R("talent:rebounding_soul", "궁수 숙달", new UnlockReq(UnlockCond.JobMastery, Balance.MasteryBossKills, "archer")),
                R("talent:echo", "환생 5회", Rein(5)),
                R("talent:aftershock", "2구역 보스", Boss(2)),
                R("talent:soul_storm", "한 판에 구슬 2,000개", Count("max_orbs_run", 2000)),
                R("talent:hungry_vessel", "영혼 20종 담아 보기", Count("soul_kinds", 20)),
                R("talent:seal", "환생 8회", Rein(8)),
                R("talent:hold", "환생 12회", Rein(12)),
                R("talent:soul_orbit", "3구역 보스", Boss(3)),
                R("talent:overlapping_shadow", "분신으로 500마리 처치", Count("clone_kills", 500)),
                R("talent:last_flame", "10번 죽기", Count("deaths", 10)),
                R("talent:fourth_card", "4구역 보스", Boss(4)),
                R("talent:overflowing_soul", "한 판에 합성 3회", Count("max_fusions_run", 3)),
                R("talent:big_vessel", "1막 엔딩", Boss(8)),
            };
        }
    }
}
