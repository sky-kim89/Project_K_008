namespace Vessel.Core.Skills
{
    /// <summary>스킬 칸 하나의 상태 (계획 M2).</summary>
    public sealed class SkillRuntime
    {
        public SkillDef Def;
        public int Level;
        public Branch Branch;
        public SkillParams Current;
        public float CooldownLeft;
        public float DamageDealt;
        public int Version;          // 단계가 바뀔 때마다 +1 (상시 궤도·장판을 다시 깔 때 씀)

        // 연사 진행
        public int VolleysLeft;
        public int VolleyIndex;
        public float VolleyTimer;
        public float AimX, AimY;     // 연사 동안 유지할 조준 방향
        public float EchoTimer;      // 메아리: 남은 시간(0이면 없음)

        public bool IsEmpty { get { return Def == null; } }

        public void Clear()
        {
            Def = null; Level = 0; Branch = Branch.None; Current = null;
            CooldownLeft = 0f; DamageDealt = 0f; Version++;
            VolleysLeft = 0; VolleyIndex = 0; VolleyTimer = 0f; AimX = 0f; AimY = 0f; EchoTimer = 0f;
        }
    }
}
