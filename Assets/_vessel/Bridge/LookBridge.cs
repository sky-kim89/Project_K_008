namespace Vessel.Bridge
{
    using UnityEngine;

    /// <summary>
    /// 영혼 외형 키(SoulDef.LookKey) → 캐릭터 겉모습 (계획 M3: 색·크기만. 실제 PixelHeroes 부품 교체는 M5).
    /// 크기는 코어의 BodyScale(= Player.Radius에 이미 반영)을 그대로 씀 — 여기선 색만 고름.
    /// 영혼 색 테두리(기획서 4.8 "내 스킬 이펙트에 영혼 색 테두리")도 이 색을 씀. 빨강은 적 전용이라 안 씀.
    /// </summary>
    public static class LookBridge
    {
        public static readonly Color Base = new Color(0.55f, 0.8f, 1f);

        public static Color Tint(string lookKey)
        {
            switch (lookKey)
            {
                case "slime_green": return new Color(0.5f, 0.9f, 0.45f);
                case "slime_blue": return new Color(0.4f, 0.65f, 1f);
                case "wolf": return new Color(0.55f, 0.5f, 0.75f);
                case "void_eye": return new Color(0.78f, 0.5f, 1f);
                case "boar": return new Color(0.72f, 0.55f, 0.38f);
                case "berserker": return new Color(0.95f, 0.65f, 0.3f);
                default: return Base;
            }
        }

        /// <summary>몸 색: 기본 하늘색에 마지막 영혼 색을 섞음(담을수록 사람이 아니게).</summary>
        public static Color Body(string lookKey, int soulCount)
        {
            if (string.IsNullOrEmpty(lookKey) || soulCount <= 0) return Base;
            return Color.Lerp(Base, Tint(lookKey), Mathf.Clamp01(0.45f + 0.15f * soulCount));
        }
    }
}
