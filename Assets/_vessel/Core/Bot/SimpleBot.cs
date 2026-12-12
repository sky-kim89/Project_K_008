using Vessel.Core.Content;
using Vessel.Core.Growth;
using Vessel.Core.Sim;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Bot
{
    /// <summary>카드 고르기 정책 (계획 M4의 3종을 미리).</summary>
    public enum CardPolicy { FocusBasic, Spread, Random }

    /// <summary>
    /// 자동 플레이 봇: 가장 가까운 적 5마리의 반대쪽으로, 가까운 구슬이 있고 적이 멀면 구슬 쪽으로.
    /// 가장자리·기둥은 피하고, 적이 아주 가까우면 구르기. 이동은 할당 없음.
    /// M2: 카드 고르기(정책), 갈래는 BranchPick(기본: 시드에 따라 A/B).
    /// M3: 영혼·합성 창 처리, 재능·패시브 카드 점수(합성 짝 우대), 붉은 장판·적의 탄 피하기, 영혼·불씨 줍기.
    /// M6: 보스전 — 직선 장판은 선에서 수직으로 빠짐(장판 회피가 다른 이동보다 먼저).
    /// </summary>
    public sealed class SimpleBot
    {
        const int Watch = 5;
        readonly int[] nearIdx = new int[Watch];
        readonly float[] nearDist = new float[Watch];
        readonly Rng rng;

        public CardPolicy Policy = CardPolicy.FocusBasic;
        /// <summary>갈래 고르기: None = 시드로 정함, A·B = 항상 그쪽.</summary>
        public Branch BranchPick = Branch.None;

        public SimpleBot() : this(1UL) { }

        public SimpleBot(ulong seed)
        {
            rng = new Rng(seed).Fork(99);
        }

        /// <summary>한 번 행동: 선택 창(카드·영혼·합성)이 떠 있으면 고르고, 아니면 한 틱 진행.</summary>
        public void Play(RunSim sim)
        {
            if (Resolve(sim)) return;
            sim.Step(Decide(sim.State));
        }

        /// <summary>
        /// 선택 창 하나를 처리(계획 M4 봇 정책: 영혼은 항상 담기 — 칸이 차면 가장 낮은 Lv와 교체, 합성은 항상 실행).
        /// 처리했으면 true. Playing·Ended면 false.
        /// </summary>
        public bool Resolve(RunSim sim)
        {
            RunState s = sim.State;
            switch (s.Phase)
            {
                case RunPhase.ChoosingCard:
                    if (sim.Choose(PickCard(s))) return true;
                    for (int i = 0; i < s.OfferCount; i++) if (sim.Choose(i)) return true;
                    sim.Skip();
                    return true;
                case RunPhase.ChoosingSoul:
                    if (!sim.ChooseSoul(SoulAction.Absorb))
                    {
                        int low = 0;
                        for (int i = 1; i < s.SoulCount; i++) if (s.Souls[i].Level < s.Souls[low].Level) low = i;
                        if (!sim.ChooseSoul(SoulAction.Replace, low)) sim.ChooseSoul(SoulAction.Burn);
                    }
                    return true;
                case RunPhase.ChoosingFusion:
                    if (s.FusionOfferCount > 0) sim.ChooseFusion(0);
                    else sim.SkipFusion();
                    return true;
            }
            return false;
        }

        public int PickCard(RunState s)
        {
            if (Policy == CardPolicy.Random) return rng.Range(0, s.OfferCount);
            int best = 0;
            float bestScore = float.MinValue;
            for (int i = 0; i < s.OfferCount; i++)
            {
                float score = Score(s, s.Offer[i]);
                if (score > bestScore) { bestScore = score; best = i; }
            }
            return best;
        }

        float Score(RunState s, Card c)
        {
            switch (c.Kind)
            {
                case CardKind.Ultimate: return 100f;
                case CardKind.Stat: return 0f;
                case CardKind.Talent: return (Policy == CardPolicy.Spread ? 40f : 35f) + (c.FusionPair ? 15f : 0f) - c.FromLevel;
                case CardKind.Passive: return (Policy == CardPolicy.Spread ? 38f : 25f) + (c.FusionPair ? 15f : 0f) - c.FromLevel;
                case CardKind.NewSkill: return (Policy == CardPolicy.Spread ? 60f : (s.ActiveCount < 3 ? 45f : 20f)) + (c.FusionPair ? 15f : 0f); // M6: 새 스킬 카드의 "짝"도 재능·패시브처럼 우대
                case CardKind.SkillUpgrade:
                {
                    float score = (c.Slot == 0 && Policy == CardPolicy.FocusBasic ? 50f : 30f) + c.ToLevel + (c.FusionPair ? 10f : 0f);
                    if (c.IsBranch)
                    {
                        Branch want = BranchPick != Branch.None ? BranchPick : (((ulong)c.Skill.Index + s.Config.Seed) % 2UL == 0UL ? Branch.A : Branch.B);
                        score += c.Branch == want ? 1f : -1f;
                    }
                    return score;
                }
            }
            return 0f;
        }

        public InputFrame Decide(RunState s)
        {
            Player pl = s.Player;
            int found = 0;
            for (int i = 0; i < s.Enemies.Count; i++)
            {
                Enemy e = s.Enemies[i];
                if (!e.Alive) continue;
                float d = Vec2.DistanceSq(e.Pos, pl.Pos);
                if (found < Watch) { Insert(found, i, d); found++; }
                else if (d < nearDist[Watch - 1]) Insert(Watch - 1, i, d);
            }

            Vec2 flee = Vec2.Zero;
            float closest = float.MaxValue;
            for (int k = 0; k < found; k++)
            {
                Enemy e = s.Enemies[nearIdx[k]];
                Vec2 away = pl.Pos - e.Pos;
                float dist = MathX.Sqrt(nearDist[k]);
                if (dist < closest) closest = dist;
                float w = 1f / MathX.Max(dist, 0.5f);
                flee = flee + away.Normalized * w;
            }

            // 가장자리 피하기
            const float edge = 8f;
            Vec2 wall = Vec2.Zero;
            if (pl.Pos.X < edge) wall.X += (edge - pl.Pos.X) / edge;
            if (pl.Pos.X > Balance.MapSize - edge) wall.X -= (pl.Pos.X - (Balance.MapSize - edge)) / edge;
            if (pl.Pos.Y < edge) wall.Y += (edge - pl.Pos.Y) / edge;
            if (pl.Pos.Y > Balance.MapSize - edge) wall.Y -= (pl.Pos.Y - (Balance.MapSize - edge)) / edge;

            // 기둥 피하기
            for (int i = 0; i < s.Pillars.Length; i++)
            {
                Vec2 d = pl.Pos - s.Pillars[i].Pos;
                float gap = d.Length - s.Pillars[i].Radius - pl.Radius;
                if (gap < 1.5f) wall = wall + d.Normalized * ((1.5f - gap) / 1.5f);
            }

            Vec2 dir = flee + wall * 1.5f;

            // 붉은 장판 피하기(계획 M4 봇: 예고 중인 적 장판 안이면 바깥으로, 곧 터지면 구르기)
            bool inDanger = false;
            float soonest = float.MaxValue;
            for (int i = 0; i < s.Fields.Count; i++)
            {
                Field f = s.Fields[i];
                if (f.Dead || !f.Hostile || f.Triggered || f.ImpactDamage <= 0f) continue;
                if (!Telegraph.Contains(f, pl.Pos, pl.Radius + 0.6f)) continue;
                inDanger = true;
                if (f.Delay < soonest) soonest = f.Delay;
                Vec2 away = pl.Pos - f.Pos;
                if (f.Kind == FieldKind.Line)
                {
                    // 직선(보스 수정 창·일제사·육방 파쇄 줄, M6): 선에서 수직으로 빠짐
                    Vec2 ab = f.B - f.Pos;
                    Vec2 n = new Vec2(-ab.Y, ab.X);
                    away = Vec2.Dot(pl.Pos - f.Pos, n) >= 0f ? n : n * -1f;
                }
                else if (f.HalfAngleDeg > 0f)
                {
                    // 부채꼴: 옆으로 빠짐
                    Vec2 side = new Vec2(-f.Dir.Y, f.Dir.X);
                    away = Vec2.Dot(away, side) >= 0f ? side : side * -1f;
                }
                dir = dir * 0.3f + away.Normalized * 4f;
            }
            // 적의 탄 피하기(가까운 것만)
            for (int i = 0; i < s.Projectiles.Count; i++)
            {
                Projectile p = s.Projectiles[i];
                if (!p.Hostile || p.Dead) continue;
                Vec2 d = pl.Pos - p.Pos;
                if (d.LengthSq > 4f || Vec2.Dot(d, p.Vel) <= 0f) continue;
                Vec2 side = new Vec2(-p.Vel.Y, p.Vel.X).Normalized;
                dir = dir + (Vec2.Dot(d, side) >= 0f ? side : side * -1f) * 1.5f;
            }

            // 영혼·불씨는 12칸 안이면 주우러 감(위험하지 않을 때)
            if (!inDanger && s.SpecialPickups > 0)
            {
                int best = -1;
                float bestSq = 144f;
                for (int i = 0; i < s.Pickups.Count; i++)
                {
                    Pickup q = s.Pickups[i];
                    if (q.Kind == PickupKind.Xp) continue;
                    float d = Vec2.DistanceSq(q.Pos, pl.Pos);
                    if (d < bestSq) { bestSq = d; best = i; }
                }
                if (best >= 0) dir = (s.Pickups[best].Pos - pl.Pos).Normalized * 1.5f + dir * 0.4f;
            }

            // 가까운 구슬 (적이 3칸보다 멀 때만)
            if (closest > 3f && !inDanger)
            {
                int best = -1;
                float bestSq = 25f;
                for (int i = 0; i < s.Pickups.Count; i++)
                {
                    float d = Vec2.DistanceSq(s.Pickups[i].Pos, pl.Pos);
                    if (d < bestSq) { bestSq = d; best = i; }
                }
                if (best >= 0) dir = (s.Pickups[best].Pos - pl.Pos).Normalized * 1.2f + dir * 0.5f;
            }

            if (found == 0 && dir.LengthSq < 1e-4f)
                dir = new Vec2(Balance.MapSize * 0.5f, Balance.MapSize * 0.5f) - pl.Pos;

            bool dodge = pl.DodgeCooldown <= 0f && (closest < 1.2f || (inDanger && soonest < 0.35f));
            return new InputFrame(dir.LengthSq > 1e-4f ? dir.Normalized : Vec2.Zero, dodge);
        }

        void Insert(int slot, int idx, float d)
        {
            // slot 자리에 넣고 거리순 유지(삽입 정렬)
            int k = slot;
            while (k > 0 && nearDist[k - 1] > d)
            {
                nearDist[k] = nearDist[k - 1];
                nearIdx[k] = nearIdx[k - 1];
                k--;
            }
            nearDist[k] = d;
            nearIdx[k] = idx;
        }
    }
}
