namespace Vessel.Core.Sim
{
    /// <summary>적 역할 (기획서 7.2). 행동은 EnemyBehaviors(M3).</summary>
    public enum EnemyRole { Swarm, Chase, Charge, Ranged, Split, Tank, Elite, Boss }

    /// <summary>적 종류 하나의 기본값. 평범한 데이터 클래스(메서드 없음).</summary>
    public sealed class EnemyDef
    {
        public string Id;
        public float Hp;            // 0분·1구역 기준
        public float Speed;         // 칸/초
        public float Radius;
        public float Weight;        // 밀쳐 냄 비율에 씀
        public float ContactDamage; // 1구역 기준
        public float XpMul;         // 구슬 값 배율
        /// <summary>
        /// M7a: 공격 준비(초) — 몸이 닿은 뒤 이만큼 붙어 있어야 접촉 피해가 들어감(닿자마자 때리지 않게, 하늘 2026-12-13).
        /// 원작 몬스터 공격 패턴의 선딜(SoulPatternData.WindUp = ActionTime × 몫)에서 옮김 — Enemies.cs 표 주석.
        /// </summary>
        public float AttackWindup;
        public EnemyRole Role;
        public string SpriteKey;    // 보이는 쪽 힌트(원작 시트 이름). 해석은 Bridge(M5)
        public string SoulId;       // 떨어뜨리는 영혼(Content.Souls id). null이면 없음
    }
}
