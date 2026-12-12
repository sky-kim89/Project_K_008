namespace Vessel.Core.Util
{
    /// <summary>
    /// 결정론 난수 (PCG32, XSH-RR). 같은 시드 = 같은 수열. 할당 없음.
    /// 코어의 난수는 전부 이것만 쓴다.
    /// </summary>
    public sealed class Rng
    {
        const ulong Multiplier = 6364136223846793005UL;

        ulong state;
        readonly ulong inc;
        readonly ulong seed;

        public Rng(ulong seed) : this(seed, 0UL) { }

        public Rng(ulong seed, ulong stream)
        {
            this.seed = seed;
            inc = (stream << 1) | 1UL;
            state = 0UL;
            NextUInt();
            state += seed;
            NextUInt();
        }

        /// <summary>현재 내부 상태(결정론 비교용).</summary>
        public ulong State { get { return state; } }

        public uint NextUInt()
        {
            ulong old = state;
            state = old * Multiplier + inc;
            uint xorshifted = (uint)(((old >> 18) ^ old) >> 27);
            int rot = (int)(old >> 59);
            return (xorshifted >> rot) | (xorshifted << ((-rot) & 31));
        }

        /// <summary>[min, maxExclusive). 범위가 비면 min.</summary>
        public int Range(int min, int maxExclusive)
        {
            if (maxExclusive <= min) return min;
            uint bound = (uint)(maxExclusive - min);
            // 치우침 없는 거절 표본 추출
            uint threshold = unchecked(0u - bound) % bound;
            while (true)
            {
                uint r = NextUInt();
                if (r >= threshold) return min + (int)(r % bound);
            }
        }

        /// <summary>[0, 1).</summary>
        public float Float01()
        {
            return (NextUInt() >> 8) * (1f / 16777216f);
        }

        /// <summary>[min, max).</summary>
        public float Range(float min, float max)
        {
            return min + (max - min) * Float01();
        }

        public bool Chance(float p)
        {
            return Float01() < p;
        }

        /// <summary>weights[0..count) 가중치로 칸 하나. 합이 0 이하면 -1.</summary>
        public int PickWeighted(float[] weights, int count)
        {
            float sum = 0f;
            for (int i = 0; i < count; i++) if (weights[i] > 0f) sum += weights[i];
            if (sum <= 0f) return -1;
            float r = Float01() * sum;
            int last = -1;
            for (int i = 0; i < count; i++)
            {
                float w = weights[i];
                if (w <= 0f) continue;
                last = i;
                if (r < w) return i;
                r -= w;
            }
            return last;
        }

        /// <summary>같은 시드에서 갈라진 독립 흐름. 부모 상태와 무관(같은 시드·stream이면 항상 같음).</summary>
        public Rng Fork(int stream)
        {
            ulong s = SplitMix64(seed ^ SplitMix64((ulong)(uint)stream + 0x632BE59BD9B4E019UL));
            return new Rng(s, (ulong)(uint)stream + 1UL);
        }

        public static ulong SplitMix64(ulong x)
        {
            x += 0x9E3779B97F4A7C15UL;
            x = (x ^ (x >> 30)) * 0xBF58476D1CE4E5B9UL;
            x = (x ^ (x >> 27)) * 0x94D049BB133111EBUL;
            return x ^ (x >> 31);
        }
    }
}
