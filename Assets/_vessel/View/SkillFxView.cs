namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Content;
    using Vessel.Core.Skills;

    /// <summary>
    /// 스킬 색 규칙 (기획서 4.5): 내 스킬은 순수 빨강 금지 — 불 주황·노랑, 강철 흰색, 화살 연두빛 노랑, 이동형(분신) 연보라.
    /// 단계 색: 0 = 기본 2색, 1 = 밝은 핵 추가, 2 = 완성(윤곽이 반짝임). 크기·개수는 코어 값 그대로 그린다(여기서 바꾸지 않음).
    /// </summary>
    public static class SkillFxView
    {
        /// <summary>설정 "이펙트 밝기" 100/70/40% (기획서 4.5·12.3 S16): 내 스킬 그림(발사체·장판·순간 이펙트)의 불투명도에 곱함. 붉은 장판엔 안 곱함.</summary>
        public static float Brightness = 1f;

        public static Color Dimmed(Color c) { c.a *= Brightness; return c; }

        public static readonly Color Fire = new Color(1f, 0.58f, 0.15f);
        public static readonly Color Steel = new Color(0.9f, 0.94f, 1f);
        public static readonly Color Arrow = new Color(0.82f, 1f, 0.45f);
        public static readonly Color Soul = new Color(0.78f, 0.68f, 1f);
        public static readonly Color Neutral = new Color(0.95f, 0.9f, 0.6f);
        /// <summary>적의 탄·붉은 장판 (적 전용 빨강).</summary>
        public static readonly Color Hostile = new Color(0.95f, 0.15f, 0.25f);
        /// <summary>합성 스킬 둘째 색 띠(기획서 4.5 "합성 스킬은 두 원소 색이 섞인 띠").</summary>
        public static readonly Color FusionBand = new Color(1f, 0.45f, 0.75f);

        /// <summary>스킬 번호(SkillCatalog.All) → 원소 색.</summary>
        public static Color ColorOf(int skillIndex)
        {
            var all = SkillCatalog.All;
            if (skillIndex < 0 || skillIndex >= all.Length) return Neutral;
            SkillDef d = all[skillIndex];
            if (d.IsMovement) return Soul;
            string[] tags = d.Tags;
            for (int i = 0; i < tags.Length; i++)
            {
                if (tags[i] == "fire") return Fire;
                if (tags[i] == "arrow") return Arrow;
                if (tags[i] == "steel") return Steel;
            }
            return Neutral;
        }

        /// <summary>단계 색의 핵 색(밝게).</summary>
        public static Color CoreOf(Color c)
        {
            return Color.Lerp(c, Color.white, 0.7f);
        }

        /// <summary>완성(2) 윤곽 반짝임 알파.</summary>
        public static float Sparkle(float time)
        {
            return 0.45f + 0.35f * Mathf.Sin(time * 14f);
        }

        /// <summary>장판 불투명도 상한(기획서 4.5: 40% 이하).</summary>
        public const float FieldAlphaMax = 0.4f;

        public static string FxShape(int skillIndex)
        {
            var all = SkillCatalog.All;
            if (skillIndex < 0 || skillIndex >= all.Length) return "";
            return all[skillIndex].ShapeId; // 합성 결과는 재료 A의 모양
        }
    }
}
