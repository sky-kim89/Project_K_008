using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 경험치 구슬: 흡수 반경 안 구슬을 끌어당겨 줍기 → 경험치 누적(레벨업은 Growth.Leveling).
    /// 400개를 넘으면 같은 칸(4×4)의 끌려오지 않는 구슬끼리 하나로 합침(값 유지, 기획서 12.9).
    /// </summary>
    public static class Pickups
    {
        const float Dt = Balance.Dt;

        /// <summary>구슬 하나를 떨굼. 풀이 가득 차면 합친 뒤 다시 시도, 그래도 차면 버림.</summary>
        public static Pickup Drop(RunState s, Vec2 pos, float value)
        {
            if (s.Pickups.IsFull) Merge(s);
            Pickup p = s.Pickups.Add();
            if (p == null) return null;
            p.Id = s.NextId();
            p.Kind = PickupKind.Xp;
            p.SoulIndex = -1;
            p.Pos = pos;
            p.PrevPos = pos;
            p.Value = value;
            p.Attracted = false;
            p.PullSpeed = 0f;
            p.Taken = false;
            return p;
        }

        /// <summary>영혼·불씨 구슬(주우면 정지). 합쳐지지 않음.</summary>
        public static Pickup DropSpecial(RunState s, Vec2 pos, PickupKind kind, int soulIndex)
        {
            Pickup p = Drop(s, Movement.ClampToMap(pos, 0.5f), 0f);
            if (p == null) return null;
            p.Kind = kind;
            p.SoulIndex = soulIndex;
            s.SpecialPickups++;
            return p;
        }

        public static void Update(RunState s)
        {
            var pickups = s.Pickups;
            if (pickups.Count > Balance.PickupMergeThreshold) Merge(s);

            Player pl = s.Player;
            var grid = s.PickupGrid;
            grid.Rebuild(pickups);

            // 1) 흡수 반경 안 구슬 → 끌려옴 (격자로 근처 칸만 봄)
            float r = pl.PickupRadius;
            int x0 = PickupGrid.CellCoord(pl.Pos.X - r), x1 = PickupGrid.CellCoord(pl.Pos.X + r);
            int y0 = PickupGrid.CellCoord(pl.Pos.Y - r), y1 = PickupGrid.CellCoord(pl.Pos.Y + r);
            float rSq = r * r;
            for (int cy = y0; cy <= y1; cy++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    int c = cy * PickupGrid.Side + cx;
                    for (int k = grid.Start[c], end = grid.Start[c + 1]; k < end; k++)
                    {
                        Pickup p = pickups[grid.Items[k]];
                        if (!p.Attracted && Vec2.DistanceSq(p.Pos, pl.Pos) <= rSq) p.Attracted = true;
                    }
                }

            // 1-2) 영혼·불씨는 더 멀리서 끌려옴(있을 때만 훑음)
            if (s.SpecialPickups > 0)
            {
                float sr = r * Balance.SoulPickupRadiusMul;
                for (int i = 0; i < pickups.Count; i++)
                {
                    Pickup p = pickups[i];
                    if (p.Kind != PickupKind.Xp && !p.Attracted && Vec2.DistanceSq(p.Pos, pl.Pos) <= sr * sr) p.Attracted = true;
                }
            }

            // 2) 끌려오는 구슬 이동·줍기
            float collectSq = Balance.PickupCollectRadius * Balance.PickupCollectRadius;
            for (int i = 0; i < pickups.Count; i++)
            {
                Pickup p = pickups[i];
                if (!p.Attracted || p.Taken) continue;
                p.PullSpeed += Balance.PickupPullAccel * Dt;
                if (p.PullSpeed < Balance.PickupPullSpeed) p.PullSpeed = Balance.PickupPullSpeed;
                Vec2 to = pl.Pos - p.Pos;
                float dist = to.Length;
                float step = p.PullSpeed * Dt;
                p.Pos = step >= dist ? pl.Pos : p.Pos + to * (step / dist);
                if (Vec2.DistanceSq(p.Pos, pl.Pos) <= collectSq)
                {
                    p.Taken = true;
                    switch (p.Kind)
                    {
                        case PickupKind.Xp:
                            float v = p.Value * s.XpMul * (s.XpBoostLeft > 0f ? Balance.AltarXpMul : 1f);
                            s.Xp += v;
                            s.TotalXp += v;
                            s.OrbsTaken++;
                            s.Events.Add(SimEventType.PickupTaken, p.Id, p.Pos, v);
                            break;
                        case PickupKind.Soul:
                            s.SpecialPickups--;
                            Growth.SoulRules.Enqueue(s, p.SoulIndex);
                            s.Events.Add(SimEventType.PickupTaken, p.Id, p.Pos, 0f, 1);
                            break;
                        case PickupKind.Ember:
                            s.SpecialPickups--;
                            s.PendingEmbers++;
                            s.Events.Add(SimEventType.PickupTaken, p.Id, p.Pos, 0f, 2);
                            break;
                    }
                }
            }

            RemoveTaken(s);
        }

        /// <summary>같은 격자 칸의 끌려오지 않는 구슬을 그 칸 첫 구슬 하나로 합침.</summary>
        public static void Merge(RunState s)
        {
            var pickups = s.Pickups;
            var grid = s.PickupGrid;
            grid.Rebuild(pickups);
            for (int c = 0; c < PickupGrid.CellCount; c++)
            {
                Pickup keep = null;
                for (int k = grid.Start[c], end = grid.Start[c + 1]; k < end; k++)
                {
                    Pickup p = pickups[grid.Items[k]];
                    if (p.Attracted || p.Taken || p.Kind != PickupKind.Xp) continue;
                    if (keep == null) { keep = p; continue; }
                    keep.Value += p.Value;
                    p.Taken = true;
                }
            }
            RemoveTaken(s);
        }

        static void RemoveTaken(RunState s)
        {
            for (int i = s.Pickups.Count - 1; i >= 0; i--)
                if (s.Pickups[i].Taken) s.Pickups.RemoveAt(i);
        }
    }
}
