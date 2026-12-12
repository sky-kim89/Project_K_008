namespace Vessel.Core.Util
{
    /// <summary>합산이 끝난 피해 숫자 하나.</summary>
    public struct TallyOut
    {
        public Vec2 Pos;
        public float Amount;
        public bool Big;       // 완성 스킬·치명타 등 크게 보일 숫자
    }

    /// <summary>
    /// 피해 숫자 합산 (기획서 4.5·12.6 "적 한 마리당 0.2초 합산해 1개만"). 화면 쪽이 EnemyHit 사건마다 Add,
    /// 매 프레임 Flush로 다 모인 것을 꺼냄. 고정 크기 배열(할당 없음). 칸이 차면 새 적은 버림(숫자 예산).
    /// </summary>
    public sealed class HitTally
    {
        public const float Window = 0.2f;

        readonly int[] ids;
        readonly float[] start, amount;
        readonly Vec2[] pos;
        readonly bool[] big;
        int count;

        public HitTally(int capacity = 128)
        {
            ids = new int[capacity];
            start = new float[capacity];
            amount = new float[capacity];
            pos = new Vec2[capacity];
            big = new bool[capacity];
        }

        public int Count { get { return count; } }

        public void Add(int id, Vec2 at, float value, bool isBig, float now)
        {
            if (value <= 0f) return;
            for (int i = 0; i < count; i++)
            {
                if (ids[i] != id) continue;
                amount[i] += value;
                pos[i] = at;
                big[i] |= isBig;
                return;
            }
            if (count >= ids.Length) return;
            ids[count] = id;
            start[count] = now;
            amount[count] = value;
            pos[count] = at;
            big[count] = isBig;
            count++;
        }

        /// <summary>창(0.2초)이 지난 것을 output에 넣고 지움. 넣은 수 반환.</summary>
        public int Flush(float now, TallyOut[] output)
        {
            int n = 0;
            for (int i = count - 1; i >= 0 && n < output.Length; i--)
            {
                if (now - start[i] < Window) continue;
                output[n].Pos = pos[i];
                output[n].Amount = amount[i];
                output[n].Big = big[i];
                n++;
                int last = --count;
                ids[i] = ids[last]; start[i] = start[last]; amount[i] = amount[last]; pos[i] = pos[last]; big[i] = big[last];
            }
            return n;
        }

        public void Clear() { count = 0; }
    }
}
