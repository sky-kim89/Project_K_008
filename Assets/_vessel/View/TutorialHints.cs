namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Core.Meta;
    using Vessel.Core.Sim;

    /// <summary>
    /// 첫 실행 튜토리얼 말풍선 (기획서 12.3 S17): 판 안에서 조건이 되면 한 번씩만, 4초. 판단은 코어 Tutorial.Next,
    /// 본 것은 MetaState.TutorialShown(판 끝 저장에 같이 들어감). 문구 마무리는 M6.
    /// 원작 SoulHudTutorial·SoulTutorialTargets는 원작 HUD 대상에 묶여 있어 안 씀 — 말풍선만 직접 그림.
    /// </summary>
    public sealed class TutorialHints
    {
        const float Show = 4f;
        string text;
        float left;

        public void Update(RunState s, MetaState meta)
        {
            if (s == null || meta == null) return;
            if (left > 0f) { left -= Time.unscaledDeltaTime; return; }
            string key = Tutorial.Next(s, meta.TutorialShown);
            if (key == null) return;
            text = Tutorial.Text(key);
            left = Show;
        }

        public void Draw()
        {
            if (left <= 0f || string.IsNullOrEmpty(text)) return;
            float sc = GuiKit.Scale;
            float a = Mathf.Clamp01(left / 0.4f) * Mathf.Clamp01((Show - left) / 0.2f + 0.2f);
            var r = GuiKit.Centered(760, 64, 120);
            GuiKit.Rect(r, new Color(0.98f, 0.95f, 0.85f, 0.92f * a));
            GuiKit.Rect(new Rect(r.center.x - 10 * sc, r.yMax, 20 * sc, 12 * sc), new Color(0.98f, 0.95f, 0.85f, 0.92f * a));
            Color old = GuiKit.Center.normal.textColor;
            GuiKit.Center.normal.textColor = new Color(0.1f, 0.08f, 0.15f, a);
            GUI.Label(r, text, GuiKit.Center);
            GuiKit.Center.normal.textColor = old;
        }
    }
}
