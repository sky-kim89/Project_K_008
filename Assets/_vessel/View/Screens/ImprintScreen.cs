namespace Vessel.View
{
    using System.Globalization;
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Core.Content;
    using Vessel.Core.Meta;

    /// <summary>
    /// S14 혼의 각인 (기획서 12.3·5.5) — M7b uGUI. 왼쪽 원작 판 안 격자: 각인 13칸(첫 플레이어블 6종만 살 수 있음, 나머지는 흐리게 "다음 빌드") —
    /// 원작 아이콘·이름·한 줄·단계 점·다음 가격([혼불 아이콘] n), 살 수 있으면 밝게.
    /// 오른쪽 판: 포커스한 각인 — 큰 아이콘, 무엇인지(설명 문장), **[아이콘] 지금 → 다음** 값, 단계, 구매 버튼(꾹 누르면 0.15초마다 연속 구매).
    /// 아래: 전부 되돌리기(확인 창, 전액 환불) · 뒤로. 구매·환불 판단과 저장 시점은 코어 Flow.BuyImprint/RefundImprints.
    /// </summary>
    public sealed class ImprintScreen : MenuScreen
    {
        const int Cols = 4;
        const float CellW = 250f, CellH = 168f, Gap = 12f, GridX = 60f, GridY = 120f;
        int focusedImprint;
        bool confirmRefund;
        float holdTime, repeat, flash;
        string message = "";
        RectTransform side;
        Image flashImage;
        int shownSide = -1;

        protected override void OnEnter()
        {
            confirmRefund = false;
            message = "";
            G.Nav.Reset(0);
            shownSide = -1;
        }

        void Buy(ImprintDef d)
        {
            if (G.Flow.BuyImprint(G.Meta, d.Id))
            {
                G.Audio.Play("imprint");
                flash = 0.3f;
                message = d.Name + " " + G.Meta.ImprintLevel(d.Id) + "단계";
                MarkDirty();
            }
            else G.Audio.Play("UI_Click_Back");
        }

        protected override void Build(RectTransform root)
        {
            MetaState m = G.Meta;
            Backdrop(root, 0.82f);
            var stage = VUi.Stage(root);
            Title(stage, "혼의 각인");
            side = null;
            shownSide = -1;

            if (confirmRefund)
            {
                var box = Pane(stage, 960f - 380f, 340f, 760f, 330f, "Confirm");
                VUi.Paragraph(box, "각인을 전부 되돌릴까?\n쓴 혼불 " + Imprints.Spent(m) + "을 그대로 돌려받음.", 30f, 26f, 700f, 26f, Color.white);
                G.Nav.Button(box, "전부 되돌리기", 30f, 130f, 700f, 80f, VUi.Bad, () =>
                {
                    int back = G.Flow.RefundImprints(G.Meta);
                    G.Audio.Play("UI_Popup_Close");
                    message = "혼불 +" + back + " 돌려받음";
                    confirmRefund = false;
                    G.Nav.Reset(0);
                    MarkDirty();
                });
                G.Nav.Button(box, "취소", 30f, 226f, 700f, 80f, VUi.Quiet, () => { G.Click(true); confirmRefund = false; G.Nav.Reset(0); MarkDirty(); });
                return;
            }

            var all = ImprintTable.All;
            int rows = (all.Length + Cols - 1) / Cols;
            var grid = Pane(stage, GridX - 18f, GridY - 18f, Cols * (CellW + Gap) - Gap + 36f, rows * (CellH + Gap) - Gap + 36f, "Grid");
            for (int i = 0; i < all.Length; i++)
            {
                ImprintDef d = all[i];
                int lv = m.ImprintLevel(d.Id);
                int price = Imprints.NextPrice(m, d);
                bool can = Imprints.CanBuy(m, d);
                Color fill = can ? VUi.Selected : VUi.Slot;
                var cell = VUi.Framed(grid, fill, can ? VUi.Blue : VUi.Border, 2f, "Imprint");
                VUi.Place(cell, 18f + (i % Cols) * (CellW + Gap), 18f + (i / Cols) * (CellH + Gap), CellW, CellH);
                float a = d.Active ? 1f : 0.35f;
                var ic = VUi.Icon(cell, Icon(d.IconKey), new Color(1f, 1f, 1f, a));
                VUi.Place(ic.rectTransform, 10f, 10f, 64f, 64f);
                var n = VUi.Line(cell, d.Name, 20f, d.Active ? Color.white : VUi.Section, TextAlignmentOptions.MidlineLeft, 13f);
                n.fontStyle = FontStyles.Bold;
                VUi.Place(n.rectTransform, 82f, 8f, CellW - 90f, 28f);
                var t = VUi.Text(cell, d.Text, 15f, d.Active ? VUi.Sub : VUi.Section, TextAlignmentOptions.TopLeft);
                VUi.Place(t.rectTransform, 82f, 38f, CellW - 90f, 40f);
                float dot = Mathf.Min(14f, (CellW - 20f) / d.MaxLevel - 4f);
                for (int k = 0; k < d.MaxLevel; k++)
                {
                    var p = VUi.Panel(cell, k < lv ? VUi.Gold : VUi.PipOff, true, "Pip");
                    SoulUi.Round(p, 0.5f);
                    VUi.Place(p.rectTransform, 10f + k * (dot + 4f), 88f, dot, dot);
                }
                string priceText = !d.Active ? "다음 빌드" : price < 0 ? "최고 단계" : price.ToString();
                if (d.Active && price >= 0)
                {
                    var pi = VUi.Icon(cell, Icon("ui:soul"));
                    VUi.Place(pi.rectTransform, 10f, CellH - 50f, 36f, 36f);
                }
                var pt = VUi.Line(cell, priceText, 22f, can ? VUi.Ember : VUi.Section, TextAlignmentOptions.MidlineLeft);
                VUi.Place(pt.rectTransform, d.Active && price >= 0 ? 50f : 12f, CellH - 50f, CellW - 60f, 36f);
                ImprintDef def = d;
                int index = i;
                G.Nav.RegisterFramed(cell, null, fill, can ? VUi.Blue : VUi.Border, () =>
                {
                    focusedImprint = index;
                    if (Imprints.CanBuy(G.Meta, def)) Buy(def);
                    else G.Audio.Play("UI_Click_Back");
                });
            }

            var pane = Pane(stage, 1140f, 120f, 720f, 520f, "Side");
            side = VUi.Rect(pane, "Body");
            VUi.Stretch(side);

            float by = 900f;
            G.Nav.Button(stage, "전부 되돌리기", 960f - 440f, by, 420f, 82f, VUi.Quiet, () => { G.Click(); confirmRefund = true; G.Nav.Reset(1); MarkDirty(); }, Imprints.Spent(m) > 0, null, 26f);
            G.Nav.Button(stage, "뒤로", 960f + 20f, by, 420f, 82f, VUi.Quiet, () => { G.Click(true); G.Flow.Back(G.Meta); }, true, null, 26f);

            flashImage = VUi.Panel(root, new Color(0.55f, 0.85f, 1f, 0f), false, "Flash");
            VUi.Stretch(flashImage.rectTransform);
            KeyHint(stage, "방향키·스틱 고르기 · Enter·A·클릭 = 구매(꾹 누르면 연속) · Esc·B 뒤로");
        }

        protected override void OnUpdate()
        {
            var all = ImprintTable.All;
            if (!confirmRefund && G.Nav.Focus < all.Length) focusedImprint = G.Nav.Focus;
            flash = Mathf.Max(0f, flash - Time.unscaledDeltaTime);
            if (flashImage != null) flashImage.color = new Color(0.55f, 0.85f, 1f, flash * 0.25f);

            // 오른쪽 판: 포커스가 바뀌거나 다시 지었을 때만
            int key = Mathf.Clamp(focusedImprint, 0, all.Length - 1);
            if (side != null && key != shownSide)
            {
                shownSide = key;
                SoulUi.Clear(side);
                BuildSide(side, all[key]);
            }

            // 꾹 누르면 연속 구매 (포커스한 각인)
            bool held = Input.GetKey(KeyCode.Return) || Input.GetKey(KeyCode.KeypadEnter) || Input.GetKey(KeyCode.JoystickButton0) || Input.GetMouseButton(0);
            if (!held || confirmRefund || G.Nav.Focus >= all.Length) { holdTime = 0f; repeat = 0f; return; }
            holdTime += Time.unscaledDeltaTime;
            if (holdTime < 0.45f) return;
            repeat -= Time.unscaledDeltaTime;
            if (repeat > 0f) return;
            repeat = 0.15f;
            if (focusedImprint >= 0 && focusedImprint < all.Length && Imprints.CanBuy(G.Meta, all[focusedImprint])) Buy(all[focusedImprint]);
        }

        void BuildSide(RectTransform pane, ImprintDef f)
        {
            MetaState m = G.Meta;
            const float x = 28f, w = 720f - 56f;
            VUi.Tile(pane, Icon(f.IconKey), x, 24f, 110f, f.Active ? VUi.Gold : VUi.Border, 8f);
            var n = VUi.Line(pane, f.Name, 34f, Color.white, TextAlignmentOptions.MidlineLeft);
            n.fontStyle = FontStyles.Bold;
            VUi.Place(n.rectTransform, x + 128f, 24f, w - 128f, 44f);
            var t = VUi.Line(pane, f.Text + " / 단계", 20f, VUi.Sub, TextAlignmentOptions.MidlineLeft);
            VUi.Place(t.rectTransform, x + 128f, 70f, w - 128f, 30f);
            float y = 150f;
            float h = VUi.Paragraph(pane, About.Imprint(f.Id), x, y, w, 21f, new Color(0.92f, 0.93f, 0.96f));
            y += h + 22f;
            int lv = m.ImprintLevel(f.Id);
            var row = VUi.Panel(pane, VUi.Slot, true, "Value");
            VUi.Place(row.rectTransform, x, y, w, 64f);
            var ri = VUi.Icon(row.transform, Icon(f.IconKey));
            VUi.Place(ri.rectTransform, 10f, 10f, 44f, 44f);
            var rl = VUi.Line(row.transform, "지금", 20f, VUi.Sub);
            VUi.Place(rl.rectTransform, 64f, 0f, 80f, 64f);
            string next = lv >= f.MaxLevel ? VUi.Colored("최고", VUi.Gold) : VUi.Colored(Value(f, lv + 1), VUi.Good);
            var rv = VUi.Line(row.transform, Value(f, lv) + "   →   " + next, 26f, Color.white, TextAlignmentOptions.MidlineRight);
            VUi.Place(rv.rectTransform, 140f, 0f, w - 160f, 64f);
            y += 80f;
            var st = VUi.Line(pane, "단계 " + lv + " / " + f.MaxLevel + (Imprints.NextPrice(m, f) >= 0 && f.Active ? "  ·  다음 가격 " + VUi.Colored(Imprints.NextPrice(m, f).ToString(), VUi.Ember) : ""), 21f, Color.white);
            VUi.Place(st.rectTransform, x, y, w, 30f);
            y += 40f;
            if (!f.Active)
            {
                var nb = VUi.Line(pane, "다음 빌드에서 열림", 20f, VUi.Section);
                VUi.Place(nb.rectTransform, x, y, w, 28f);
            }
            if (!string.IsNullOrEmpty(message))
            {
                var mt = VUi.Line(pane, message, 21f, VUi.Ember);
                VUi.Place(mt.rectTransform, x, 520f - 60f, w, 30f);
            }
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
