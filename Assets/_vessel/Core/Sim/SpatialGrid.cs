using Vessel.Core.Content;
using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 적 공간 격자 (계획 1.3). 칸 2.0 → 32×32. 매번 계수 정렬로 다시 담음(할당 없음).
    /// 담기는 값 = 적 풀의 칸 번호(index). 다시 담은 뒤 적 풀 순서가 바뀌면 안 됨(사망 정리는 틱 끝에).
    /// 질의는 살아 있는 적만 돌려준다.
    /// </summary>
    public sealed class SpatialGrid
    {
        public const int Side = Balance.GridSide;
        public const int CellCount = Side * Side;
        const float InvCell = 1f / Balance.GridCell;

        /// <summary>칸 c의 적은 Items[Start[c] .. Start[c+1]).</summary>
        public readonly int[] Start = new int[CellCount + 1];
        public readonly int[] Items = new int[Balance.MaxEnemies];
        readonly int[] cellOf = new int[Balance.MaxEnemies];
        Pool<Enemy> enemies;

        public static int CellCoord(float v)
        {
            int c = (int)(v * InvCell);
            if (v < 0f) c = 0;
            return c < 0 ? 0 : (c >= Side ? Side - 1 : c);
        }

        public static int CellIndex(Vec2 p) { return CellCoord(p.Y) * Side + CellCoord(p.X); }

        public int CellOf(int enemyIndex) { return cellOf[enemyIndex]; }

        public void Rebuild(Pool<Enemy> pool)
        {
            enemies = pool;
            int n = pool.Count;
            for (int c = 0; c <= CellCount; c++) Start[c] = 0;
            for (int i = 0; i < n; i++)
            {
                int c = CellIndex(pool[i].Pos);
                cellOf[i] = c;
                Start[c + 1]++;
            }
            for (int c = 0; c < CellCount; c++) Start[c + 1] += Start[c];
            // 각 칸의 시작에서부터 채우며 Start[c]를 끝까지 밀었다가, 한 칸씩 되돌린다.
            for (int i = 0; i < n; i++) Items[Start[cellOf[i]]++] = i;
            for (int c = CellCount; c > 0; c--) Start[c] = Start[c - 1];
            Start[0] = 0;
        }

        /// <summary>원(center, r)과 몸이 겹치는(거리 ≤ r + 적 반지름) 살아 있는 적. 결과 수 반환.</summary>
        public int QueryCircle(Vec2 center, float r, int[] results)
        {
            int count = 0;
            float reach = r + Balance.GridMaxEnemyRadius;
            int x0 = CellCoord(center.X - reach), x1 = CellCoord(center.X + reach);
            int y0 = CellCoord(center.Y - reach), y1 = CellCoord(center.Y + reach);
            for (int cy = y0; cy <= y1; cy++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    int c = cy * Side + cx;
                    for (int k = Start[c], end = Start[c + 1]; k < end; k++)
                    {
                        Enemy e = enemies[Items[k]];
                        if (!e.Alive) continue;
                        float rr = r + e.Radius;
                        if (Vec2.DistanceSq(center, e.Pos) <= rr * rr)
                        {
                            if (count >= results.Length) return count;
                            results[count++] = Items[k];
                        }
                    }
                }
            return count;
        }

        /// <summary>선분 a→b 를 반지름 r로 두껍게 한 캡슐과 몸이 겹치는 살아 있는 적.</summary>
        public int QueryCapsule(Vec2 a, Vec2 b, float r, int[] results)
        {
            int count = 0;
            float reach = r + Balance.GridMaxEnemyRadius;
            int x0 = CellCoord(MathX.Min(a.X, b.X) - reach), x1 = CellCoord(MathX.Max(a.X, b.X) + reach);
            int y0 = CellCoord(MathX.Min(a.Y, b.Y) - reach), y1 = CellCoord(MathX.Max(a.Y, b.Y) + reach);
            for (int cy = y0; cy <= y1; cy++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    int c = cy * Side + cx;
                    for (int k = Start[c], end = Start[c + 1]; k < end; k++)
                    {
                        Enemy e = enemies[Items[k]];
                        if (!e.Alive) continue;
                        float rr = r + e.Radius;
                        if (SegmentDistanceSq(a, b, e.Pos) <= rr * rr)
                        {
                            if (count >= results.Length) return count;
                            results[count++] = Items[k];
                        }
                    }
                }
            return count;
        }

        public static float SegmentDistanceSq(Vec2 a, Vec2 b, Vec2 p)
        {
            Vec2 ab = b - a;
            float len = ab.LengthSq;
            float t = len > 1e-9f ? MathX.Clamp01(Vec2.Dot(p - a, ab) / len) : 0f;
            return Vec2.DistanceSq(p, a + ab * t);
        }

        /// <summary>중심 거리가 maxR 안인 가장 가까운 살아 있는 적의 풀 번호. 없으면 -1. 같은 거리면 풀 번호가 작은 쪽.</summary>
        public int Nearest(Vec2 center, float maxR)
        {
            int best = -1;
            float maxSq = maxR * maxR, bestSq = float.MaxValue;
            int x0 = CellCoord(center.X - maxR), x1 = CellCoord(center.X + maxR);
            int y0 = CellCoord(center.Y - maxR), y1 = CellCoord(center.Y + maxR);
            for (int cy = y0; cy <= y1; cy++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    int c = cy * Side + cx;
                    for (int k = Start[c], end = Start[c + 1]; k < end; k++)
                    {
                        int idx = Items[k];
                        Enemy e = enemies[idx];
                        if (!e.Alive) continue;
                        float d = Vec2.DistanceSq(center, e.Pos);
                        if (d <= maxSq && (d < bestSq || (d == bestSq && idx < best)))
                        {
                            bestSq = d;
                            best = idx;
                        }
                    }
                }
            return best;
        }

        /// <summary>center에서 r 안에 가운데가 있는 칸 중 적이 가장 많은 칸의 가운데. 적이 없으면 false.</summary>
        public bool DensestCell(Vec2 center, float r, out Vec2 cellCenter)
        {
            int bestCount = 0, bestCell = -1;
            int x0 = CellCoord(center.X - r), x1 = CellCoord(center.X + r);
            int y0 = CellCoord(center.Y - r), y1 = CellCoord(center.Y + r);
            for (int cy = y0; cy <= y1; cy++)
                for (int cx = x0; cx <= x1; cx++)
                {
                    var mid = new Vec2((cx + 0.5f) * Balance.GridCell, (cy + 0.5f) * Balance.GridCell);
                    if (Vec2.DistanceSq(mid, center) > r * r) continue;
                    int c = cy * Side + cx;
                    int n = 0;
                    for (int k = Start[c], end = Start[c + 1]; k < end; k++) if (enemies[Items[k]].Alive) n++;
                    if (n > bestCount) { bestCount = n; bestCell = c; }
                }
            if (bestCell < 0) { cellCenter = center; return false; }
            cellCenter = new Vec2((bestCell % Side + 0.5f) * Balance.GridCell, (bestCell / Side + 0.5f) * Balance.GridCell);
            return true;
        }
    }

    /// <summary>구슬 격자 (계획 1.3: 칸 4.0 → 16×16). 담기는 값 = 구슬 풀 번호.</summary>
    public sealed class PickupGrid
    {
        public const int Side = Balance.PickupGridSide;
        public const int CellCount = Side * Side;
        const float InvCell = 1f / Balance.PickupGridCell;

        public readonly int[] Start = new int[CellCount + 1];
        public readonly int[] Items = new int[Balance.MaxPickups];
        readonly int[] cellOf = new int[Balance.MaxPickups];

        public static int CellCoord(float v)
        {
            int c = (int)(v * InvCell);
            if (v < 0f) c = 0;
            return c < 0 ? 0 : (c >= Side ? Side - 1 : c);
        }

        public void Rebuild(Pool<Pickup> pool)
        {
            int n = pool.Count;
            for (int c = 0; c <= CellCount; c++) Start[c] = 0;
            for (int i = 0; i < n; i++)
            {
                Vec2 p = pool[i].Pos;
                int c = CellCoord(p.Y) * Side + CellCoord(p.X);
                cellOf[i] = c;
                Start[c + 1]++;
            }
            for (int c = 0; c < CellCount; c++) Start[c + 1] += Start[c];
            for (int i = 0; i < n; i++) Items[Start[cellOf[i]]++] = i;
            for (int c = CellCount; c > 0; c--) Start[c] = Start[c - 1];
            Start[0] = 0;
        }
    }
}
