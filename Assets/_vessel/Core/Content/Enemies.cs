using Vessel.Core.Sim;

namespace Vessel.Core.Content
{
    /// <summary>
    /// 1구역 잡몹 6종 (계획 M1, 기획서 7.2·8.2).
    /// 기본 적(초록 슬라임) = 체력 10·접촉 5·속도 플레이어의 70%가 기획서 값. 나머지 5종 수치는 (정함).
    /// </summary>
    public static class Enemies
    {
        public const int SlimeGreen = 0;
        public const int ShadowWolf = 1;
        public const int VoidEye = 2;
        public const int LavaTroll = 3;
        public const int Boar = 4;
        public const int SlimeBlue = 5;
        public const int Count = 6;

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
            list[SlimeGreen] = new EnemyDef { Id = "slime_green", Hp = 10f, Speed = basic, Radius = 0.4f, Weight = 1f, ContactDamage = 5f, XpMul = 1f, Role = EnemyRole.Swarm, SpriteKey = "Slime" };
            list[ShadowWolf] = new EnemyDef { Id = "shadow_wolf", Hp = 12f, Speed = Balance.PlayerSpeed * 0.9f, Radius = 0.4f, Weight = 0.8f, ContactDamage = 6f, XpMul = 1f, Role = EnemyRole.Chase, SpriteKey = "ShadowWolf" };
            list[VoidEye] = new EnemyDef { Id = "void_eye", Hp = 10f, Speed = Balance.PlayerSpeed * 0.6f, Radius = 0.4f, Weight = 0.8f, ContactDamage = 4f, XpMul = 1.2f, Role = EnemyRole.Ranged, SpriteKey = "VoidEye" };
            list[LavaTroll] = new EnemyDef { Id = "lava_troll", Hp = 60f, Speed = Balance.PlayerSpeed * 0.5f, Radius = 0.8f, Weight = 5f, ContactDamage = 10f, XpMul = 3f, Role = EnemyRole.Tank, SpriteKey = "LavaTroll" };
            list[Boar] = new EnemyDef { Id = "boar", Hp = 20f, Speed = Balance.PlayerSpeed * 0.8f, Radius = 0.5f, Weight = 2f, ContactDamage = 8f, XpMul = 1.5f, Role = EnemyRole.Charge, SpriteKey = "Boar" };
            list[SlimeBlue] = new EnemyDef { Id = "slime_blue", Hp = 14f, Speed = Balance.PlayerSpeed * 0.65f, Radius = 0.45f, Weight = 1.2f, ContactDamage = 5f, XpMul = 1f, Role = EnemyRole.Split, SpriteKey = "SlimeBlue" };
            return list;
        }
    }
}
