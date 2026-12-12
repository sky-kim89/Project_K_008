using Vessel.Core.Util;

namespace Vessel.Core.Sim
{
    public enum SimEventType
    {
        EnemySpawned, EnemyHit, EnemyDied, PlayerHit, SkillFired, ProjectileHit, FieldPlaced, PickupTaken,
        LevelUp, CardChosen, SkillStageUp, SoulDropped, SoulAbsorbed, FusionDone, EliteSpawned, BossSpawned,
        TelegraphStart, TelegraphHit, RunEnded, PlayerDodged,
        Explosion,       // Pos, Value = 반경, Arg = 스킬 번호, Id = 색 단계
        CloneLanded,     // Pos, Value = 충격 반경, Arg = 스킬 번호
        RingStart,       // Pos, Value = 끝 반경, Arg = 스킬 번호
        UltimateFired,   // Arg = 스킬 번호
    }

    /// <summary>사건 하나: id·위치·값만.</summary>
    public struct SimEvent
    {
        public SimEventType Type;
        public int Id;         // 관련 엔티티 id (없으면 0)
        public int Arg;        // 종류 번호 등
        public Vec2 Pos;
        public float Value;    // 피해량·경험치 등
    }

    /// <summary>
    /// 한 틱 동안 생긴 사건(구조체 배열, 틱 시작마다 비움). View는 Step 직후 읽는다.
    /// 가득 차면 더 받지 않고 Dropped를 센다.
    /// </summary>
    public sealed class SimEvents
    {
        readonly SimEvent[] items;
        int count;

        public SimEvents(int capacity) { items = new SimEvent[capacity]; }

        public int Count { get { return count; } }
        public int Dropped { get; private set; }

        public SimEvent this[int index] { get { return items[index]; } }

        public void Clear() { count = 0; Dropped = 0; }

        public void Add(SimEventType type, int id, Vec2 pos, float value, int arg = 0)
        {
            if (count >= items.Length) { Dropped++; return; }
            items[count].Type = type;
            items[count].Id = id;
            items[count].Arg = arg;
            items[count].Pos = pos;
            items[count].Value = value;
            count++;
        }
    }
}
