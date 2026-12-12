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
        // ---- M3 ----
        TalentRaised,    // Id·Arg = 재능 번호(Growth.Talents.All), Value = 새 단계
        PassiveRaised,   // Id·Arg = 패시브 번호, Value = 새 단계
        SoulBurned,      // Id·Arg = 영혼 번호, Value = 얻은 경험치
        EmberDropped,    // Pos = 불씨 위치
        ObjectUsed,      // Id = 오브젝트 칸, Arg = MapObjectKind, Pos
        LifeDrop,        // 핏방울: Pos = 맞은 적(여기서 나에게 날아옴), Value = 회복량
        Revived,         // 질긴 혼으로 부활
        WaveStarted,     // 포위 물결: Pos = 플레이어, Value = 반경, Arg = 마릿수
        EnemyShot,       // 원거리 적이 쏨: Id = 탄 id, Pos
        // ---- M6 ----
        BossPattern,     // 보스가 패턴 예고 시작: Id = 보스 id, Arg = 패턴 번호(Content.CrystalGolem.Patterns), Pos = 보스
        BossEnraged,     // 보스 광폭: Id = 보스 id, Arg = 단계(1 체력 50% · 2 제한 3분)
        // ---- M7a ----
        ChoiceShield,    // 카드·영혼·합성 창이 닫혀 판으로 돌아옴: Pos = 플레이어, Value = 무적(초)
        SlashSwing,      // 베기 한 번: Id = 장판 id, Pos = 중심, Value = 반경, Arg = 스킬 번호 (방향·반각은 장판 Dir·HalfAngleDeg)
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
