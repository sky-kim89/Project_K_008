namespace Vessel.Core.Growth
{
    /// <summary>패시브 하나: 3단계 × 수정치(누적값). 평범한 데이터 클래스 (계획 M3).</summary>
    public sealed class PassiveDef
    {
        public string Id, Name, IconKey;
        public string Job = "";            // "" = 공통
        public Modifier[][] Stages;
        public string[] StageText;
        public int Index;

        public int MaxLevel { get { return Stages != null ? Stages.Length : 0; } }

        public Modifier[] At(int level)
        {
            if (level <= 0 || Stages == null) return null;
            return Stages[(level > Stages.Length ? Stages.Length : level) - 1];
        }
    }

    public sealed class OwnedPassive
    {
        public PassiveDef Def;
        public int Level;
    }
}
