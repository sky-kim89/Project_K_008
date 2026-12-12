namespace Vessel.View
{
    using UnityEngine;

    /// <summary>
    /// 보스 등장 (기획서 12.3 S12): 화면이 어두워지고 보스 이름 띠 1.5초 → 보스 체력 막대(HudView). BGM Boss.
    /// M6: 코어 Sim.Boss가 12:00에 BossSpawned를 내면 뜸. 그동안 코어는 Phase = BossIntro로 판을 멈춤(같은 1.5초).
    /// </summary>
    public sealed class BossIntro
    {
        const float Length = 1.5f;
        float left;
        string name = "";

        public void Start(string bossName)
        {
            name = bossName ?? "";
            left = Length;
        }

        public bool Active { get { return left > 0f; } }

        public void Draw()
        {
            if (left <= 0f) return;
            if (Event.current.type == EventType.Repaint) left -= Time.unscaledDeltaTime;
            float t = 1f - left / Length;
            float a = t < 0.2f ? t / 0.2f : t > 0.8f ? (1f - t) / 0.2f : 1f;
            float sc = GuiKit.Scale;
            GuiKit.Dim(0.45f * a);
            var band = new Rect(0, Screen.height * 0.4f, Screen.width, 120 * sc);
            GuiKit.Rect(band, new Color(0.05f, 0f, 0.02f, 0.85f * a));
            GuiKit.Rect(new Rect(0, band.y, Screen.width, 3 * sc), new Color(0.9f, 0.2f, 0.2f, a));
            GuiKit.Rect(new Rect(0, band.yMax - 3 * sc, Screen.width, 3 * sc), new Color(0.9f, 0.2f, 0.2f, a));
            Color old = GuiKit.Title.normal.textColor;
            GuiKit.Title.normal.textColor = new Color(1f, 0.92f, 0.85f, a);
            GUI.Label(band, name, GuiKit.Title);
            GuiKit.Title.normal.textColor = old;
        }
    }
}
