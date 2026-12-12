using Vessel.Core.Content;

namespace Vessel.Core.Sim
{
    /// <summary>
    /// 판 밖 강화(각인·윤회·해금)가 판 안에 주는 보너스 (M4: Meta.Imprints.ToBonuses가 채움).
    /// 전부 0이면 보너스 없음(구조체 기본값 = 중립). 비율은 0.12 = +12%.
    /// </summary>
    public struct MetaBonuses
    {
        public float MaxHpPct, DamagePct, MoveSpeedPct, PickupPct, XpPct, CooldownPct, SoulDropPct;
        public float RebirthStatPct;      // 윤회 단계: 기본 스탯(최대 체력·피해) +%
        public int ExtraRerolls, Revives, ExtraActiveSlots, ExtraPassiveSlots, ExtraSoulSlots, StartLevels;
        public int StartBasicLevel;       // 0 또는 1 = Lv.1, 2 = 전생의 기억(기본 스킬 Lv.2로 시작)
    }

    /// <summary>판 하나를 시작하는 설정.</summary>
    public sealed class RunConfig
    {
        public ulong Seed = 1;
        public string JobId = "swordsman";
        public int ZoneIndex = 1;
        public MetaBonuses MetaBonuses;
        /// <summary>판의 마지막 한계(이때 끝나면 TimeUp = 패배). 기본 = 12:00 보스 + 6분. 테스트·리포트에서 짧게 잘라 씀.</summary>
        public float DurationSeconds = Balance.BossSpawnSeconds + Balance.BossHardLimit;

        /// <summary>동시 적 상한. 기본은 첫 플레이어블 150. 테스트·성능 측정에서만 바꿈.</summary>
        public int EnemyCap = Balance.EnemyCap;

        /// <summary>개발용: 플레이어가 피해를 안 받음 (기획서 12.9 치트 "무적").</summary>
        public bool GodMode;

        /// <summary>개발용: false면 적이 자동으로 안 생김(테스트에서 직접 놓을 때).</summary>
        public bool AutoSpawn = true;

        /// <summary>필살기를 준비되면 자동 발동(설정 "필살기 자동 발동", 기획서 12.3 S16). 기본 끔.</summary>
        public bool AutoUltimate;

        /// <summary>false면 기둥을 안 만듦(테스트용).</summary>
        public bool Pillars = true;

        /// <summary>false면 공터 오브젝트(샘·제단)를 안 놓음(테스트용).</summary>
        public bool MapObjects = true;

        /// <summary>false면 정예·포위 물결·최종 물결·보스 시간표를 안 돌림(테스트용). AutoSpawn이 false여도 안 돎.</summary>
        public bool Events = true;

        /// <summary>판 밖에서 연 그릇 재능 해금 id (TalentDef.UnlockId). M4 MetaState가 채움.</summary>
        public string[] UnlockedTalents = new string[0];
    }
}
