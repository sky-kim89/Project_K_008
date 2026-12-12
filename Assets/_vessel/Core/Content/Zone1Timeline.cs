namespace Vessel.Core.Content
{
    /// <summary>
    /// 1구역 잡몹 시간표 (기획서 3.2). 시각(초)부터 그 종류가 섞여 나온다.
    /// 가중치는 (정함). 정예(3·6·9분)·포위 물결·최종 물결·보스는 M3·M6.
    /// </summary>
    public static class Zone1Timeline
    {
        public struct Entry
        {
            public float FromSeconds;
            public int TypeIndex;
            public float Weight;
            public Entry(float from, int type, float weight) { FromSeconds = from; TypeIndex = type; Weight = weight; }
        }

        public static readonly Entry[] Entries =
        {
            new Entry(0f,   Enemies.SlimeGreen, 6f),  // 0:00 약한 적 1종
            new Entry(90f,  Enemies.ShadowWolf, 3f),  // 1:30 2번째 종류
            new Entry(270f, Enemies.VoidEye,    2f),  // 4:30 원거리 합류
            new Entry(360f, Enemies.LavaTroll,  1f),  // 6:00 (정함: 정예 2의 호위 무리 무렵 버팀형)
            new Entry(450f, Enemies.Boar,       2f),  // 7:30 돌격형
            new Entry(450f, Enemies.SlimeBlue,  3f),  // 7:30 분열형
        };
    }
}
