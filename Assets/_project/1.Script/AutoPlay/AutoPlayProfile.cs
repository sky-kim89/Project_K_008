#if UNITY_EDITOR || SOUL_AUTOPLAY // test tool only: the editor and the auto-play build, never the game
using SoulMercenaries;

namespace SoulAutoPlay
{
    // How the bot plays: one set of habits. Several profiles × several seeds = different plays of the same game.
    // Nothing here touches the game; the bot reads these numbers when it decides.
    public sealed class AutoPlayProfile
    {
        public string Name = "균형";
        public int GoldReserve = 150;          // never spend below this (an emergency heal)
        public int TripsBeforeWave = 1;        // trips of each party after a wave opens before calling it (0: at once)
        public int TripsAfterFailedWave = 3;   // trips of growth before trying a lost wave again
        public int FarmTripsPerFloor = 1;      // trips spent on a newly cleared floor before aiming deeper
        public int PushDepth = 2;              // target = the party's depth + this (it clears up to target - 1, hunts at target)
        public float MinCondition = 35;        // a party waits (or buys 컨디션) below this average
        public bool BuyCondition = true;       // pay the church for 컨디션 instead of waiting
        public int MinTripMinutes = 60;        // do not go down when the dungeon would throw the party out sooner
        public int PotionStockPerParty = 3;    // heal potions kept in the store for each party
        public float PickNoise = .3f;          // randomness in level-up choices (0: always the best scored card)
        public SoulExploreMode Mode = SoulExploreMode.Hunt;
        public int MaxDays = 60;
        public bool UseBossPortal = true;      // the boss portal once a day with the strongest party
        public float WaveGiveUpMinutes = 30;   // a wave still going after this (village minutes): 탈출 (a party never leaves one by itself)

        // 파티 설정 every party gets (SoulPartyOrders): 탐색 전략.
        public SoulPartyStrategy Strategy = SoulPartyStrategy.Balanced;
        // 지휘 판단: the tester commands like a player watching its parties (AutoPlayBot.Command).
        //  · a wave is called once the defence's 전투력 reaches what the wave needs (the power it lost with × WaveMargin,
        //    or the last wave held scaled by the horde) — or after WaveRetryTripsMax trips a party, whatever;
        //  · parties far under the best (WaveBenchGap levels) or under MinPartySize stay back while the rest is enough;
        //  · down in the dungeon it orders 탈출: a comrade fallen where death is final (or under MinPartySize left), the
        //    survivors under EscapeHealth in a fight, someone under EscapeLowHp with no potion and no healer standing;
        //  · in a wave, WaveFleeShare of the defence down while the horde still stands: every squad out.
        //  · a party of fewer than MinPartySize does not go down unless the company has no more people (then floor 1).
        public bool Command = true;
        public float WaveMargin = 1.25f;
        public float WaveBenchGap = 4f;
        public int WaveRetryTripsMax = 9;
        public int MinPartySize = 3;
        public float EscapeHealth = .35f;
        public float EscapeLowHp = .2f;
        public float WaveFleeShare = .4f;
        public float ReviveWaitMinutes = 4f;  // a comrade down and a revive at hand: this long for it before 탈출
        // 부활의 두루마리 (최상 only, from the shop at Lv.2): a must from this floor (and wave) down — one, two from two
        // floors deeper; a party without one aims no deeper than the floor above. (Last 최상 batch: deaths a trip 0.26 on
        // floors 1–3, 0.5 on 4, 0.95 on 5, 1.6 on 6.)
        public int ReviveScrollFloor = 4;
        // The guild: spare hands kept on the bench where death is final (최상), hire-list rerolls a day while rich, and the
        // weakest let go for a much better candidate once the roster is full.
        public int ReserveHires = 2;
        public int OfferRerollsPerDay = 3;
        public float ReplaceRatio = 1.3f;

        // The order money goes into the village: guild seats first, then parties, buildings.
        public AutoPlayInvest[] Invest =
        {
            AutoPlayInvest.Perk(SoulPerk.PartySize, 1),
            AutoPlayInvest.Build(SoulBuildingKind.Training, 1),
            AutoPlayInvest.Perk(SoulPerk.PartyCount, 1),
            AutoPlayInvest.Perk(SoulPerk.PartySize, 2),
            AutoPlayInvest.Build(SoulBuildingKind.Guild, 2),
            AutoPlayInvest.Build(SoulBuildingKind.Church, 2),
            AutoPlayInvest.Perk(SoulPerk.PartyCount, 2),
            AutoPlayInvest.Build(SoulBuildingKind.Guild, 3),
            AutoPlayInvest.Build(SoulBuildingKind.Shop, 2),
            AutoPlayInvest.Build(SoulBuildingKind.Storage, 2),   // 무기고 강화 up to +5
            AutoPlayInvest.Perk(SoulPerk.PartyCount, 3),
            AutoPlayInvest.Build(SoulBuildingKind.Church, 3),
            AutoPlayInvest.Build(SoulBuildingKind.Guild, 4),
            AutoPlayInvest.Build(SoulBuildingKind.FlagStand, 2), // a second flag (guild Lv.5, after wave 1)
            AutoPlayInvest.Perk(SoulPerk.PartyCount, 4),
            AutoPlayInvest.Build(SoulBuildingKind.Guild, 5),
            AutoPlayInvest.Perk(SoulPerk.PartyCount, 5),
            AutoPlayInvest.Build(SoulBuildingKind.Storage, 3),   // 강화 up to +10 (guild Lv.7)
            AutoPlayInvest.Build(SoulBuildingKind.FlagStand, 3),
            AutoPlayInvest.Build(SoulBuildingKind.Alchemy, 1),   // 연금술 공방 (guild Lv.12)
        };

        public static AutoPlayProfile Named(string name)
        {
            switch (name)
            {
                case "러시":
                case "rush":
                    return new AutoPlayProfile { Name = "러시", TripsBeforeWave = 0, TripsAfterFailedWave = 1, FarmTripsPerFloor = 0, PushDepth = 8, GoldReserve = 80, MinCondition = 25,
                        Strategy = SoulPartyStrategy.Bold, Command = false, ReserveHires = 0 };
                case "신중":
                case "careful":
                    // 균형's habits, every party on 신중, and a tester quicker to pull out and slower to call a wave
                    return new AutoPlayProfile { Name = "신중", Strategy = SoulPartyStrategy.Careful, WaveMargin = 1.4f, EscapeHealth = .45f, EscapeLowHp = .3f, WaveFleeShare = .3f };
                case "성장":
                case "grow":
                    return new AutoPlayProfile { Name = "성장", TripsBeforeWave = 2, TripsAfterFailedWave = 3, FarmTripsPerFloor = 1, PushDepth = 2, GoldReserve = 250, MinCondition = 45 };
                default:
                    return new AutoPlayProfile();
            }
        }
    }

    // One step of the village plan: a building to a level, or a guild ability to a rank.
    public sealed class AutoPlayInvest
    {
        public bool IsPerk;
        public SoulBuildingKind Building;
        public SoulPerk PerkId;
        public int Level;

        public static AutoPlayInvest Build(SoulBuildingKind kind, int level) => new AutoPlayInvest { Building = kind, Level = level };
        public static AutoPlayInvest Perk(SoulPerk perk, int rank) => new AutoPlayInvest { IsPerk = true, PerkId = perk, Level = rank };
        public string Label => IsPerk ? $"특성:{PerkId} {Level}" : $"건물:{Building} Lv.{Level}";
    }
}
#endif
