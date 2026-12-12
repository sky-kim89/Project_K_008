using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>스킬 조준 도우미: 가까운 k마리, 밀집한 칸 n곳. 할당 없음(RunState 재사용 배열).</summary>
    public static class Targeting
    {
        /// <summary>중심 거리 range 안 살아 있는 적을 가까운 순으로 최대 k마리(풀 번호). 수 반환.</summary>
        public static int NearestK(RunState s, Vec2 center, float range, int k, int[] outIdx)
        {
            if (k > outIdx.Length) k = outIdx.Length;
            float[] dist = s.TargetDistScratch;
            int found = 0;
            float maxSq = range * range;
            var grid = s.Grid;
            int x0 = SpatialGrid.CellCoord(center.X - range), x1 = SpatialGrid.CellCoord(center.X + range);
            int y0 = SpatialGrid.CellCoord(center.Y - range), y1 = SpatialGrid.CellCoord(center.Y + range);
            for (int cy = y0; cy <= y1; cy++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    int c = cy * SpatialGrid.Side + cx;
                    for (int q = grid.Start[c], end = grid.Start[c + 1]; q < end; q++)
                    {
                        int idx = grid.Items[q];
                        Enemy e = s.Enemies[idx];
                        if (!e.Alive) continue;
                        float d = Vec2.DistanceSq(center, e.Pos);
                        if (d > maxSq) continue;
                        if (found < k) { Insert(outIdx, dist, found, idx, d); found++; }
                        else if (d < dist[k - 1] || (d == dist[k - 1] && idx < outIdx[k - 1])) Insert(outIdx, dist, k - 1, idx, d);
                    }
                }
            return found;
        }

        static void Insert(int[] idxs, float[] dist, int slot, int idx, float d)
        {
            int j = slot;
            while (j > 0 && (dist[j - 1] > d || (dist[j - 1] == d && idxs[j - 1] > idx)))
            {
                dist[j] = dist[j - 1];
                idxs[j] = idxs[j - 1];
                j--;
            }
            dist[j] = d;
            idxs[j] = idx;
        }

        /// <summary>
        /// center에서 range 안에서 적이 많이 몰린 곳 순으로 n곳. 칸 하나가 아니라 3×3칸 합으로 점수를 매겨
        /// 칸 경계에 걸친 무리도 한 덩어리로 봄. 고른 곳(3×3)은 다음 후보에서 빼서 서로 다른 곳이 됨.
        /// 위치 = 그 3×3칸 안 적들의 가운데. 수 반환.
        /// </summary>
        public static int DensestSpots(RunState s, Vec2 center, float range, int n, Vec2[] outPos)
        {
            if (n > outPos.Length) n = outPos.Length;
            var grid = s.Grid;
            int[] raw = s.CellScratch;
            int[] score = s.CellScoreScratch;
            int side = SpatialGrid.Side;
            int x0 = SpatialGrid.CellCoord(center.X - range), x1 = SpatialGrid.CellCoord(center.X + range);
            int y0 = SpatialGrid.CellCoord(center.Y - range), y1 = SpatialGrid.CellCoord(center.Y + range);
            int bx0 = x0 > 0 ? x0 - 1 : 0, bx1 = x1 < side - 1 ? x1 + 1 : side - 1;
            int by0 = y0 > 0 ? y0 - 1 : 0, by1 = y1 < side - 1 ? y1 + 1 : side - 1;
            float rSq = range * range;
            for (int cy = by0; cy <= by1; cy++)
                for (int cx = bx0; cx <= bx1; cx++)
                {
                    int c = cy * side + cx;
                    int cnt = 0;
                    for (int q = grid.Start[c], end = grid.Start[c + 1]; q < end; q++)
                    {
                        Enemy e = s.Enemies[grid.Items[q]];
                        if (e.Alive && Vec2.DistanceSq(e.Pos, center) <= rSq) cnt++;
                    }
                    raw[c] = cnt;
                }
            for (int cy = y0; cy <= y1; cy++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    int sum = 0;
                    for (int dy = -1; dy <= 1; dy++)
                        for (int dx = -1; dx <= 1; dx++)
                        {
                            int nx = cx + dx, ny = cy + dy;
                            if (nx < bx0 || ny < by0 || nx > bx1 || ny > by1) continue;
                            sum += raw[ny * side + nx];
                        }
                    score[cy * side + cx] = raw[cy * side + cx] > 0 ? sum : 0;
                }
            int made = 0;
            for (int j = 0; j < n; j++)
            {
                int best = -1, bestScore = 0;
                for (int cy = y0; cy <= y1; cy++)
                    for (int cx = x0; cx <= x1; cx++)
                    {
                        int c = cy * side + cx;
                        if (score[c] > bestScore) { bestScore = score[c]; best = c; }
                    }
                if (best < 0) break;
                int bcx = best % side, bcy = best / side;
                Vec2 sum = Vec2.Zero;
                int m = 0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int nx = bcx + dx, ny = bcy + dy;
                        if (nx < bx0 || ny < by0 || nx > bx1 || ny > by1) continue;
                        int c = ny * side + nx;
                        if (nx >= x0 && nx <= x1 && ny >= y0 && ny <= y1) score[c] = -1; // 고른 곳 주변은 다음 후보에서 뺌
                        for (int q = grid.Start[c], end = grid.Start[c + 1]; q < end; q++)
                        {
                            Enemy e = s.Enemies[grid.Items[q]];
                            if (!e.Alive || Vec2.DistanceSq(e.Pos, center) > rSq) continue;
                            sum = sum + e.Pos;
                            m++;
                        }
                    }
                outPos[made++] = m > 0 ? sum / m : new Vec2((bcx + 0.5f) * Balance.GridCell, (bcy + 0.5f) * Balance.GridCell);
            }
            return made;
        }

        /// <summary>가장 밀집한 한 곳. 적이 없으면 center 근처 아무 데나.</summary>
        public static Vec2 DensestNear(RunState s, Vec2 center, float range, Rng rng)
        {
            Vec2[] spots = s.SpotScratch;
            if (DensestSpots(s, center, range, 1, spots) > 0) return spots[0];
            return Movement.ClampToMap(center + Vec2.FromAngle(rng.Range(0f, 360f)) * rng.Range(1f, range * 0.5f), 1f);
        }

        /// <summary>조준 방향: 가장 가까운 적 쪽, 없으면 바라보는 쪽.</summary>
        public static Vec2 AimAtNearest(RunState s, float range)
        {
            int t = s.Grid.Nearest(s.Player.Pos, range);
            if (t < 0) return s.Player.Facing;
            Vec2 d = (s.Enemies[t].Pos - s.Player.Pos).Normalized;
            return d.LengthSq > 0f ? d : s.Player.Facing;
        }
    }
}
