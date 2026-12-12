namespace Vessel.View
{
    using System.Globalization;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Meta;

    /// <summary>
    /// S14 혼의 각인 (기획서 12.3·5.5). 격자: 각인 13칸(첫 플레이어블 6종만 살 수 있음, 나머지는 흐리게 "다음 빌드") —
    /// 아이콘·이름·단계 점·다음 가격, 살 수 있으면 밝게. 옆: 포커스한 각인의 "지금 → 다음" 값과 구매 버튼
    /// (Enter/A를 꾹 누르면 0.15초마다 연속 구매). 아래: 전부 되돌리기(확인 창, 전액 환불).
    /// 구매·환불 판단과 저장 시점은 코어 Flow.BuyImprint/RefundImprints.
    /// </summary>
    public sealed class ImprintScreen
    {
        const int Cols = 4;
        int focusedImprint;
        bool confirmRefund;
        float holdTime, repeat;
        float flash;
        string message = "";

        public void Enter(VesselGame g)
        {
            confirmRefund = false;
            message = "";
            g.Nav.Reset(0);
            g.Nav.Columns = Cols;
        }

        /// <summary>꾹 누르면 연속 구매 (포커스한 각인).</summary>
        public void Update(VesselGame g)
        {
            bool held = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) || Input.GetKey(KeyCode.JoystickButton0) || Input.GetMouseButton(0);
            if (!held || confirmRefund || g.Nav.Focus >= ImprintTable.All.Length) { holdTime = 0f; repeat = 0f; return; }
            holdTime += Time.unscaledDeltaTime;
            if (holdTime < 0.45f) return;
            repeat -= Time.unscaledDeltaTime;
            if (repeat > 0f) return;
            repeat = 0.15f;
            var all = ImprintTable.All;
            if (focusedImprint >= 0 && focusedImprint < all.Length) Buy(g, all[focusedImprint]);
        }

        void Buy(VesselGame g, ImprintDef d)
        {
            if (g.Flow.BuyImprint(g.Meta, d.Id))
            {
                g.Audio.Play("imprint");
                flash = 0.3f;
                message = d.Name + " " + g.Meta.ImprintLevel(d.Id) + "단계";
            }
        }

        public void Draw(VesselGame g)
        {
            float sc = GuiKit.Scale;
            MetaState m = g.Meta;
            g.Nav.Columns = Cols;
            if (Event.current.type == EventType.Repaint) flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime);
            GuiKit.Shadowed(new Rect(0, 24 * sc, Screen.width, 50 * sc), "혼의 각인", GuiKit.Big);
            GuiKit.Shadowed(new Rect(Screen.width - 420 * sc, 28 * sc, 380 * sc, 40 * sc), "<color=#8cd9ff>혼불 " + m.Embers + "</color>", GuiKit.Label);
            if (flash > 0f) GuiKit.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.55f, 0.85f, 1f, flash * 0.25f));

            if (confirmRefund)
            {
                var box = GuiKit.Centered(700, 300, 340);
                GuiKit.Rect(box, GuiKit.PanelLight);
                GUI.Label(new Rect(box.x + 30 * sc, box.y + 24 * sc, box.width - 60 * sc, 100 * sc), "각인을 전부 되돌릴까?\n쓴 혼불 " + Imprints.Spent(m) + "을 그대로 돌려받음.", GuiKit.Label);
                if (g.Nav.Item(new Rect(box.x + 30 * sc, box.y + 140 * sc, box.width - 60 * sc, 60 * sc), "전부 되돌리기", true, true))
                {
                    int back = g.Flow.RefundImprints(m);
                    g.Audio.Play("UI_Popup_Close");
                    message = "혼불 +" + back + " 돌려받음";
                    confirmRefund = false;
                    g.Nav.Reset(0);
                    return;
                }
                if (g.Nav.Item(new Rect(box.x + 30 * sc, box.y + 214 * sc, box.width - 60 * sc, 60 * sc), "취소")) { g.Click(true); confirmRefund = false; g.Nav.Reset(0); }
                return;
            }

            var all = ImprintTable.All;
            float cw = 260 * sc, ch = 150 * sc, gap = 12 * sc;
            float gx = Screen.width * 0.5f - 880 * sc, gy = 100 * sc;
            for (int i = 0; i < all.Length; i++)
            {
                ImprintDef d = all[i];
                var r = new Rect(gx + (i % Cols) * (cw + gap), gy + (i / Cols) * (ch + gap), cw, ch);
                bool focused;
                bool pressed = g.Nav.Slot(r, out focused);
                if (focused) focusedImprint = i;
                int lv = m.ImprintLevel(d.Id);
                int price = Imprints.NextPrice(m, d);
                bool can = Imprints.CanBuy(m, d);
                GuiKit.Rect(r, can ? new Color(0.2f, 0.18f, 0.3f, 0.97f) : GuiKit.Panel);
                float a = d.Active ? 1f : 0.35f;
                IconBridge.Draw(new Rect(r.x + 10 * sc, r.y + 10 * sc, 64 * sc, 64 * sc), g.Icons != null ? g.Icons.Icon(d.IconKey) : null, new Color(1f, 1f, 1f, a));
                GUI.Label(new Rect(r.x + 84 * sc, r.y + 8 * sc, r.width - 90 * sc, 28 * sc), d.Active ? d.Name : "<color=#777777>" + d.Name + "</color>", GuiKit.Small);
                GUI.Label(new Rect(r.x + 84 * sc, r.y + 34 * sc, r.width - 90 * sc, 40 * sc), "<color=#bbbbbb>" + d.Text + "</color>", GuiKit.Tiny);
                // 단계 점
                float dot = Mathf.Min(16f * sc, (r.width - 20 * sc) / d.MaxLevel - 4 * sc);
                for (int k = 0; k < d.MaxLevel; k++)
                    GuiKit.Rect(new Rect(r.x + 10 * sc + k * (dot + 4 * sc), r.y + 86 * sc, dot, dot), k < lv ? GuiKit.Gold : new Color(1f, 1f, 1f, 0.15f));
                string priceText = !d.Active ? "다음 빌드" : price < 0 ? "최고 단계" : "다음 " + price;
                GUI.Label(new Rect(r.x + 10 * sc, r.y + 110 * sc, r.width - 20 * sc, 30 * sc), can ? "<color=#8cd9ff>" + priceText + "</color>" : "<color=#888888>" + priceText + "</color>", GuiKit.Small);
                if (focused) GuiKit.Frame(r, can ? GuiKit.Gold : GuiKit.Faded, 3f * sc);
                if (pressed)
                {
                    if (can) Buy(g, d);
                    else g.Audio.Play("UI_Click_Back");
                }
            }

            // ---- 옆: 고른 각인의 지금 → 다음 ----
            ImprintDef f = all[Mathf.Clamp(focusedImprint, 0, all.Length - 1)];
            var side = new Rect(Screen.width * 0.5f + 240 * sc, 100 * sc, 640 * sc, 400 * sc);
            GuiKit.Rect(side, GuiKit.Panel);
            float sx = side.x + 24 * sc, sy = side.y + 20 * sc, sw = side.width - 48 * sc;
            IconBridge.Draw(new Rect(sx, sy, 96 * sc, 96 * sc), g.Icons != null ? g.Icons.Icon(f.IconKey) : null, Color.white);
            GUI.Label(new Rect(sx + 110 * sc, sy, sw - 110 * sc, 36 * sc), "<b>" + f.Name + "</b>", GuiKit.Label);
            GUI.Label(new Rect(sx + 110 * sc, sy + 36 * sc, sw - 110 * sc, 30 * sc), f.Text + " / 단계", GuiKit.Small);
            int flv = m.ImprintLevel(f.Id);
            sy += 120 * sc;
            GUI.Label(new Rect(sx, sy, sw, 34 * sc), "지금  " + Value(f, flv) + "   →   다음  " + (flv >= f.MaxLevel ? "최고" : Value(f, flv + 1)), GuiKit.Label);
            sy += 44 * sc;
            GUI.Label(new Rect(sx, sy, sw, 30 * sc), "단계 " + flv + " / " + f.MaxLevel, GuiKit.Small);
            sy += 40 * sc;
            if (!string.IsNullOrEmpty(message)) GUI.Label(new Rect(sx, sy, sw, 30 * sc), "<color=#8cd9ff>" + message + "</color>", GuiKit.Small);
            GUI.Label(new Rect(sx, side.yMax - 60 * sc, sw, 50 * sc), "<color=#888888>Enter·A·클릭 = 구매 · 꾹 누르면 연속 구매</color>", GuiKit.Tiny);

            // ---- 아래: 전부 되돌리기 · 뒤로 ----
            float by = 900 * sc;
            if (g.Nav.Item(new Rect(Screen.width * 0.5f - 420 * sc, by, 400 * sc, 72 * sc), "전부 되돌리기", Imprints.Spent(m) > 0)) { g.Click(); confirmRefund = true; g.Nav.Reset(1); return; }
            if (g.Nav.Item(new Rect(Screen.width * 0.5f + 20 * sc, by, 400 * sc, 72 * sc), "뒤로")) { g.Click(true); g.Flow.Back(m); }
        }

        /// <summary>단계 lv에서의 누적 값 문구(+12% / +2회 / 칸 +1).</summary>
        static string Value(ImprintDef d, int lv)
        {
            float v = d.PerLevel * lv;
            switch (d.Stat)
            {
                case ImprintStat.Reroll: case ImprintStat.Revive: case ImprintStat.StartLevel: return "+" + Mathf.RoundToInt(v) + (d.Stat == ImprintStat.StartLevel ? "레벨" : "회");
                case ImprintStat.ActiveSlot: case ImprintStat.PassiveSlot: return "칸 +" + Mathf.RoundToInt(v);
                case ImprintStat.Cooldown: return "−" + (v * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";
                default: return "+" + (v * 100f).ToString("0", CultureInfo.InvariantCulture) + "%";
            }
        }
    }
}
