using Vessel.Core.Content;

namespace Vessel.Core.Sim
{
    /// <summary>판 밖 강화가 판 안에 주는 보너스. M4에서 채움.</summary>
    public struct MetaBonuses
    {
    }

    /// <summary>판 하나를 시작하는 설정.</summary>
    public sealed class RunConfig
    {
        public ulong Seed = 1;
        public string JobId = "swordsman";
        public int ZoneIndex = 1;
        public MetaBonuses MetaBonuses;
        public float DurationSeconds = Balance.RunDurationSeconds;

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
    }
}
