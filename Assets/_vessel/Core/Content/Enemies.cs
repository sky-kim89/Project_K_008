using Vessel.Core.Sim;

namespace Vessel.Core.Content
{
    /// <summary>
    /// 1구역 잡몹 6종 + 정예 1종 + 보스 1종(M6) (계획 M1·M3, 기획서 7.2·8.2). 용암 트롤은 영혼이 없음(영혼 6종에 없어서).
    /// 기본 적(초록 슬라임) = 체력 10·접촉 5·속도 플레이어의 70%가 기획서 값. 나머지 5종 수치는 (정함).
    /// M7a 공격 준비(AttackWindup, 닿은 뒤 피해까지): 원작 몬스터의 공격 패턴 선딜을 그대로 옮김 —
    /// SoulPatternData.WindUp(ActionTime) = ActionTime × 몫(좁은 찌르기·사거리 2.5 이상 0.2 / 휘두르기 부채꼴 70° 0.35·90° 0.38).
    ///   초록 슬라임 ← MonsterPlagueSlime PoisonSting(1.1초, 찌르기) 0.22 · 그림자 늑대 ← MonsterWolf Thrust(1.2, 찌르기) 0.24
    ///   공허의 눈 ← MonsterVoidEye MobVoidRay(1.2, 사거리 3.6) 0.24 · 용암 트롤 ← MonsterLavaTroll Swing(1.4, 타격) 0.49
    ///   멧돼지 ← MonsterBoar Swing(1.4) 0.49(돌진 중엔 0 — 돌진은 예고선이 선딜) · 푸른 슬라임 ← MonsterFrostSlime FrostSpit(1.1, 냉기) 0.38
    ///   정예 ← MonsterNightBeast MobNightClaw(1.0, 베기 90°) 0.38 · 결정 골렘 ← CrystalGolemSwipe(1.0, 사거리 2.8) 0.2
    /// </summary>
    public static class Enemies
    {
        public const int SlimeGreen = 0;
        public const int ShadowWolf = 1;
        public const int VoidEye = 2;
        public const int LavaTroll = 3;
        public const int Boar = 4;
        public const int SlimeBlue = 5;
        public const int Elite = 6;            // M3: 정예 1종(고블린 광전사), 체력은 스폰 때 ×30
        public const int Boss = 7;             // M6: 1구역 보스 결정 골렘, 체력은 스폰 때 Balance.BossHp
        public const int Count = 8;

        static EnemyDef[] all;

        public static EnemyDef[] All
        {
            get
            {
                if (all == null) all = Build();
                return all;
            }
        }

        public static EnemyDef Get(int typeIndex) { return All[typeIndex]; }

        static EnemyDef[] Build()
        {
            float basic = Balance.PlayerSpeed * Balance.BasicEnemySpeedShare; // 3.5
            var list = new EnemyDef[Count];
            list[SlimeGreen] = new EnemyDef { Id = "slime_green", Hp = 10f, Speed = basic, Radius = 0.4f, Weight = 1f, ContactDamage = 5f, AttackWindup = 0.22f, XpMul = 1f, Role = EnemyRole.Swarm, SpriteKey = "Slime", SoulId = "soul_slime_green" };
            list[ShadowWolf] = new EnemyDef { Id = "shadow_wolf", Hp = 12f, Speed = Balance.PlayerSpeed * 0.9f, Radius = 0.4f, Weight = 0.8f, ContactDamage = 6f, AttackWindup = 0.24f, XpMul = 1f, Role = EnemyRole.Chase, SpriteKey = "ShadowWolf", SoulId = "soul_wolf" };
            list[VoidEye] = new EnemyDef { Id = "void_eye", Hp = 10f, Speed = Balance.PlayerSpeed * 0.6f, Radius = 0.4f, Weight = 0.8f, ContactDamage = 4f, AttackWindup = 0.24f, XpMul = 1.2f, Role = EnemyRole.Ranged, SpriteKey = "VoidEye", SoulId = "soul_void_eye" };
            list[LavaTroll] = new EnemyDef { Id = "lava_troll", Hp = 60f, Speed = Balance.PlayerSpeed * 0.5f, Radius = 0.8f, Weight = 5f, ContactDamage = 10f, AttackWindup = 0.49f, XpMul = 3f, Role = EnemyRole.Tank, SpriteKey = "LavaTroll" };
            list[Boar] = new EnemyDef { Id = "boar", Hp = 20f, Speed = Balance.PlayerSpeed * 0.8f, Radius = 0.5f, Weight = 2f, ContactDamage = 8f, AttackWindup = 0.49f, XpMul = 1.5f, Role = EnemyRole.Charge, SpriteKey = "Boar", SoulId = "soul_boar" };
            list[SlimeBlue] = new EnemyDef { Id = "slime_blue", Hp = 14f, Speed = Balance.PlayerSpeed * 0.65f, Radius = 0.45f, Weight = 1.2f, ContactDamage = 5f, AttackWindup = 0.38f, XpMul = 1f, Role = EnemyRole.Split, SpriteKey = "SlimeBlue", SoulId = "soul_slime_blue" };
            // 정예: 체력 = 기본 적(10) × EliteHpMul(30), 느리고 무거움. 수치 (정함)
            list[Elite] = new EnemyDef { Id = "goblin_berserker", Hp = 10f, Speed = Balance.PlayerSpeed * 0.55f, Radius = 0.9f, Weight = 6f, ContactDamage = 12f, AttackWindup = 0.38f, XpMul = 1f, Role = EnemyRole.Elite, SpriteKey = "GoblinBerserker", SoulId = "soul_berserker" };
            // 보스: 체력·패턴은 Sim.Boss(스폰 때 Balance.BossHp). 영혼은 판이 끝나므로 없음 (정함)
            list[Boss] = new EnemyDef { Id = CrystalGolem.Id, Hp = Balance.BossHp, Speed = Balance.PlayerSpeed * Balance.BossSpeedShare, Radius = Balance.BossRadius, Weight = Balance.BossWeight, ContactDamage = Balance.BossContactDamage, AttackWindup = Balance.BossContactWindup, XpMul = 1f, Role = EnemyRole.Boss, SpriteKey = "CrystalGolem" };
            return list;
        }
    }
}
