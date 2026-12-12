using Vessel.Core.Content;
using Vessel.Core.Skills;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 혼의 분신 (기획서 4.6): 본체 위치는 안 바뀜(회피 버튼 장착일 때만 본체가 실려 감).
    /// 돌진(일섬): 출발점→끝점 선 위를 지나며 벰. 도약(도약 충격파): 포물선으로 날아가 착지 충격파.
    /// 격자 질의 결과 배열은 CloneScratch.
    /// </summary>
    public static class Clones
    {
        const float Dt = Balance.Dt;

        public static Clone Spawn(RunState s, CloneKind kind, int skillIndex, int slot, int tier, SkillParams p, Vec2 from, Vec2 to, float wait, float damage)
        {
            Clone c = s.Clones.Add();
            if (c == null) return null;
            c.Id = s.NextId();
            c.Kind = kind;
            c.SkillIndex = skillIndex;
            c.Slot = slot;
            c.ColorTier = tier;
            c.P = p;
            c.From = Movement.ClampToMap(from, 0.4f);
            c.To = Movement.ClampToMap(to, 0.4f);
            c.Pos = c.From;
            c.PrevPos = c.From;
            c.Wait = wait;
            c.T = 0f;
            c.Duration = kind == CloneKind.Leap ? Balance.CloneLeapSeconds : (p != null && p.Duration > 0f ? p.Duration : 0.25f);
            c.Damage = damage;
            c.Width = p != null && p.Size > 0f ? p.Size : 0.6f;
            c.Returning = false;
            c.HopsLeft = p != null ? p.Repeats : 0;
            c.CarriesPlayer = false;
            c.IsExtra = false;
            c.HitCount = 0;
            c.Dead = false;
            return c;
        }

        public static void Update(RunState s)
        {
            var clones = s.Clones;
            int count = clones.Count;
            for (int i = 0; i < count; i++)
            {
                Clone c = clones[i];
                if (c.Dead) continue;
                if (c.Wait > 0f) { c.Wait -= Dt; continue; }
                Vec2 before = c.Pos;
                c.T += Dt / MathX.Max(0.05f, c.Duration);
                float t = MathX.Clamp01(c.T);
                c.Pos = Vec2.Lerp(c.From, c.To, t);
                if (c.CarriesPlayer)
                {
                    s.Player.Pos = c.Pos;
                    s.Player.Carried = true;
                }
                if (c.Kind == CloneKind.Dash) Sweep(s, c, before, c.Pos);
                else if (c.P != null && c.P.ChargeSweep) SweepAside(s, c, before, c.Pos); // 엄니 질주: 직선 돌진
                if (c.T >= 1f) Arrive(s, c);
            }
        }

        static void Sweep(RunState s, Clone c, Vec2 a, Vec2 b)
        {
            int[] hits = s.CloneScratch;
            int n = s.Grid.QueryCapsule(a, b, c.Width, hits);
            Vec2 dir = (c.To - c.From).Normalized;
            for (int k = 0; k < n; k++)
            {
                Enemy e = s.Enemies[hits[k]];
                if (!e.Alive || c.AlreadyHit(e.Id)) continue;
                c.RememberHit(e.Id);
                Combat.DamageEnemy(s, e, c.Damage, dir, c.P != null ? c.P.Knockback : 0f, c.Slot);
            }
        }

        /// <summary>엄니 질주: 도약 분신이 땅을 밀고 직선으로 달리며 길 위 적을 양옆으로 튕겨 냄(착지 충격은 그대로).</summary>
        static void SweepAside(RunState s, Clone c, Vec2 a, Vec2 b)
        {
            int[] hits = s.CloneScratch;
            int n = s.Grid.QueryCapsule(a, b, MathX.Max(0.9f, c.Width), hits);
            Vec2 dir = (c.To - c.From).Normalized;
            Vec2 side = new Vec2(-dir.Y, dir.X);
            float knock = c.P.Knockback > 0f ? c.P.Knockback : 1f;
            for (int k = 0; k < n; k++)
            {
                Enemy e = s.Enemies[hits[k]];
                if (!e.Alive || c.AlreadyHit(e.Id)) continue;
                c.RememberHit(e.Id);
                Vec2 aside = Vec2.Dot(e.Pos - c.Pos, side) >= 0f ? side : side * -1f;
                Combat.DamageEnemy(s, e, c.Damage * 0.6f, aside, knock, c.Slot);
            }
        }

        static void Arrive(RunState s, Clone c)
        {
            SkillParams p = c.P;
            if (c.Kind == CloneKind.Dash)
            {
                if (p != null)
                {
                    if (p.LingerSeconds > 0f)
                        Fields.SpawnLine(s, c.SkillIndex, c.Slot, c.ColorTier, c.From, c.To, c.Width, p.LingerSeconds, p.LingerDps, 0f, 0f);
                    if (p.DelayedBurst > 0f)
                        Fields.SpawnLine(s, c.SkillIndex, c.Slot, c.ColorTier, c.From, c.To, c.Width, p.DelayedBurst + 0.2f, 0f, p.DelayedBurst, c.Damage * 0.8f);
                    if (p.Returns && !c.Returning && !c.CarriesPlayer)
                    {
                        // 귀환: 끝점에서 출발점으로 한 번 더 벰
                        c.Returning = true;
                        Vec2 tmp = c.From; c.From = c.To; c.To = tmp;
                        c.T = 0f;
                        c.HitCount = 0;
                        return;
                    }
                    if (p.EndSpin)
                        Fields.SpawnImpact(s, c.SkillIndex, c.Slot, c.ColorTier, c.Pos, 2f, 0f, c.Damage * 0.8f, 0.8f, null);
                }
                Finish(s, c);
                return;
            }

            // 도약 착지
            float radius = p != null && p.Radius > 0f ? p.Radius : 2f;
            s.Events.Add(SimEventType.CloneLanded, c.Id, c.Pos, radius, c.SkillIndex);
            Fields.SpawnImpact(s, c.SkillIndex, c.Slot, c.ColorTier, c.Pos, radius, 0f, c.Damage, p != null ? p.Knockback : 0.5f, null);
            if (p != null)
            {
                if (p.CrackSeconds > 0f)
                {
                    var crack = Fields.SpawnArea(s, c.SkillIndex, c.Slot, c.ColorTier, c.Pos, radius, p.CrackSeconds, MathX.Max(p.LingerDps, c.Damage * 0.15f), 0f, false);
                    if (crack != null) crack.Kind = FieldKind.Crack;
                    for (int k = 0; k < p.CrackSpikes; k++)
                    {
                        // 금에서 돌기둥: 반경 안 고른 자리에 차례로 솟음
                        Vec2 at = c.Pos + Vec2.FromAngle(360f * k / p.CrackSpikes + 20f) * (radius * 0.6f);
                        Fields.SpawnImpact(s, c.SkillIndex, c.Slot, c.ColorTier, Movement.ClampToMap(at, 0.5f), 0.9f, 0.3f + 0.12f * k, c.Damage * 0.6f, 0.6f, null);
                    }
                    if (p.ExpandTo > 0f)
                        Fields.SpawnRing(s, c.SkillIndex, c.Slot, c.ColorTier, c.Pos, radius, p.ExpandTo, 0.5f, c.Damage * 0.6f, 0.8f, false, 0.5f);
                }
                if (c.HopsLeft > 0 && !c.CarriesPlayer)
                {
                    // 연속 도약: 착지점 근처의 다음 밀집 지점으로
                    c.HopsLeft--;
                    Vec2 next = Targeting.DensestNear(s, c.Pos, 6f, s.CombatRng);
                    if (Vec2.DistanceSq(next, c.Pos) < 1f) next = c.Pos + Vec2.FromAngle(s.CombatRng.Range(0f, 360f)) * 3f;
                    c.From = c.Pos;
                    c.To = Movement.ClampToMap(next, 0.4f);
                    c.T = 0f;
                    c.Duration = Balance.CloneLeapSeconds * 0.85f;
                    return;
                }
                if (p.ExtraClonesOnLast > 0 && !c.IsExtra && !c.CarriesPlayer)
                {
                    for (int k = 0; k < p.ExtraClonesOnLast; k++)
                    {
                        Vec2 to = c.Pos + Vec2.FromAngle(s.CombatRng.Range(0f, 360f)) * s.CombatRng.Range(3f, 5f);
                        var extra = Spawn(s, CloneKind.Leap, c.SkillIndex, c.Slot, c.ColorTier, p, c.Pos, to, 0.05f * k, c.Damage);
                        if (extra != null) { extra.IsExtra = true; extra.HopsLeft = 0; }
                    }
                }
            }
            Finish(s, c);
        }

        static void Finish(RunState s, Clone c)
        {
            c.Dead = true;
            if (c.CarriesPlayer) s.Player.Carried = false;
        }
    }
}
