namespace Vessel.View
{
    using System.Collections.Generic;
    using System.Globalization;
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Bridge;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Sim;

    /// <summary>
    /// S08 영혼 흡수 (기획서 12.3·4.8) — M7b: 레벨업 카드와 같은 원작 카드 모양(uGUI), 영혼 보라.
    /// 넓은 카드 한 장: 보라 띠 + **영혼 아이콘** 판 · 계통 리본 · 이름 · (이미 담았으면 영혼 Lv.n → n+1) ·
    /// 설명 상자(무슨 영혼인지 + 변형) · 왼쪽 **[원작 스탯 아이콘] 담으면 바뀌는 것**(특징·변형 수치, 몸무게, 키 = 몸 크기 전 → 후) ·
    /// 오른쪽 내 몸 "전 → 후"(직업 아이콘을 몸 크기 비율로, 뒤쪽은 영혼 색) · 합성 짝 한 줄.
    /// 버튼: 담는다(초록) / 태운다(경험치). 칸이 찼으면 내 영혼 칸들(아이콘·이름·Lv)을 눌러 교체.
    /// 입력: 1·Enter/패드 A 담는다 · 2·Backspace/패드 B 태운다 · 칸이 찼으면 1~5(또는 클릭)로 교체할 칸.
    /// 로직은 코어(SoulRules)에만 — 여기는 그리기와 입력 전달만.
    /// </summary>
    public sealed class SoulChoicePanel
    {
        const float InputDelay = 0.4f;
        const float W = 1000f, H = 640f, Top = 150f, BandH = 150f;

        RectTransform layer, root;
        IconBridge icons;
        float openedAt;
        bool open;
        int pending = -99;            // 마우스: -1 담기 · -2 태우기 · 0~ 교체할 칸
        RectTransform card;
        CanvasGroup group;

        public void Attach(RectTransform panelLayer, IconBridge iconBridge) { layer = panelLayer; icons = iconBridge; }

        public bool IsOpen { get { return open; } }

        public void Open(RunState s)
        {
            openedAt = Time.unscaledTime;
            pending = -99;
            Build(s);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            if (root != null) { SoulUi.Clear(root); root.gameObject.SetActive(false); }
        }

        /// <summary>판이 끝날 때: 창 뿌리까지 원작 풀로 돌려줌.</summary>
        public void Destroy()
        {
            Close();
            if (root != null) SoulUiPool.Release(root.gameObject);
            root = null;
        }

        bool Ready { get { return Time.unscaledTime - openedAt >= InputDelay; } }

        public bool HandleInput(RunSim sim)
        {
            RunState s = sim.State;
            int mouse = pending;
            pending = -99;
            if (s.Phase != RunPhase.ChoosingSoul || !Ready) return false;
            bool replace = SoulRules.NeedsReplace(s);
            if (mouse == -1 && !replace) return Done(sim, sim.ChooseSoul(SoulAction.Absorb));
            if (mouse == -2) return Done(sim, sim.ChooseSoul(SoulAction.Burn));
            if (mouse >= 0 && replace) return Done(sim, sim.ChooseSoul(SoulAction.Replace, mouse));
            if (replace)
            {
                for (int k = 0; k < s.SoulCount && k < 5; k++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + k) || Input.GetKeyDown(KeyCode.Keypad1 + k)) return Done(sim, sim.ChooseSoul(SoulAction.Replace, k));
            }
            else if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Keypad1) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0))
                return Done(sim, sim.ChooseSoul(SoulAction.Absorb));
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton1) || (!replace && (Input.GetKeyDown(KeyCode.Alpha2) || Input.GetKeyDown(KeyCode.Keypad2))))
                return Done(sim, sim.ChooseSoul(SoulAction.Burn));
            return false;
        }

        bool Done(RunSim sim, bool ok)
        {
            if (!ok) return false;
            if (sim.State.Phase == RunPhase.ChoosingSoul) Open(sim.State); // 다음 영혼
            else Close();
            return true;
        }

        /// <summary>매 프레임: 떠오름.</summary>
        public void Update()
        {
            if (!open || card == null) return;
            float t = Mathf.Clamp01((Time.unscaledTime - openedAt) / 0.22f);
            float eased = 1f - (1f - t) * (1f - t) * (1f - t);
            group.alpha = eased;
            card.anchoredPosition = new Vector2(960f, -(Top + H * 0.5f) + Mathf.Lerp(-28f, 0f, eased));
        }

        void Build(RunState s)
        {
            SoulDef d = SoulRules.Current(s);
            if (layer == null || d == null) return;
            if (root == null)
            {
                root = VUi.Rect(layer, "Soul");
                VUi.Stretch(root);
            }
            SoulUi.Clear(root);
            root.gameObject.SetActive(true);
            open = true;

            VUi.Dim(root, 0.8f, new Color(0.05f, 0.02f, 0.1f));
            var stage = VUi.Stage(root);
            var head = VUi.Heading(stage, "영혼", 960f, 70f);
            head.color = VUi.Soul;
            var sub = VUi.Line(stage, "담으면 몸이 바뀐다", 24f, VUi.Sub, TextAlignmentOptions.Center);
            VUi.Place(sub.rectTransform, 560f, 100f, 800f, 34f);

            int have = SoulRules.SlotOf(s, d);
            int level = have >= 0 ? s.Souls[have].Level : 0;
            bool replace = SoulRules.NeedsReplace(s);

            card = VUi.Framed(stage, VUi.Tint(VUi.Soul, 0.13f), VUi.Soul, 3f, "SoulCard");
            VUi.PlaceCentered(card, 960f, Top + H * 0.5f, W, H);
            group = card.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;

            var band = VUi.Panel(card, VUi.Tint(VUi.Soul, 0.32f), true, "Band");
            VUi.Place(band.rectTransform, 3f, 3f, W - 6f, BandH - 3f);
            var plate = VUi.Framed(band.transform, VUi.Tint(VUi.Soul, 0.12f), LookBridge.Tint(d.LookKey), 3f, "Plate");
            VUi.PlaceCentered(plate, (W - 6f) * 0.5f, (BandH - 3f) * 0.5f, 112f, 112f);
            var pic = VUi.Icon(plate, icons != null ? icons.Icon(d.IconKey) : null);
            VUi.PlaceCentered(pic.rectTransform, 56f, 56f, 90f, 90f);

            string lineage = About.Lineage(d.Lineage);
            var ribbon = VUi.Panel(card, VUi.Soul, true, "Kind");
            var label = VUi.Line(ribbon.transform, lineage, 19f, new Color(0.06f, 0.04f, 0.1f), TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            VUi.PlaceCentered(ribbon.rectTransform, W * 0.5f, BandH, Mathf.Max(140f, label.GetPreferredValues(lineage).x + 44f), 40f);
            VUi.Stretch(label.rectTransform);

            float y = BandH + 30f;
            var name = VUi.Line(card, d.Name, 32f, Color.white, TextAlignmentOptions.Center);
            name.fontStyle = FontStyles.Bold;
            VUi.Place(name.rectTransform, 20f, y, W - 40f, 42f);
            y += 42f;
            string subText = have >= 0 ? "이미 담은 영혼  ·  영혼 Lv." + level + "  →  " + VUi.Colored("Lv." + (level + 1), VUi.Gold) + "  (칸을 안 씀)"
                : "영혼 칸 " + s.SoulCount + " / " + s.SoulSlotLimit + (replace ? "  ·  " + VUi.Colored("칸이 찼어", VUi.Bad) : "");
            var under = VUi.Line(card, subText, 22f, VUi.Sub, TextAlignmentOptions.Center);
            VUi.Place(under.rectTransform, 20f, y, W - 40f, 30f);
            y += 40f;

            // 설명 상자
            var box = VUi.Panel(card, new Color(0f, 0f, 0f, 0.3f), true, "About");
            float ty = 10f;
            ty += VUi.Paragraph(box.transform, About.Soul(d.Id), 16f, ty, W - 72f, 21f, new Color(0.92f, 0.93f, 0.96f)) + 4f;
            var tag = VUi.Line(box.transform, "변형", 17f, VUi.Gold, TextAlignmentOptions.TopLeft);
            VUi.Place(tag.rectTransform, 16f, ty, 80f, 22f);
            var vt = VUi.Line(box.transform, d.VariantText, 21f, Color.white, TextAlignmentOptions.TopLeft);
            VUi.Place(vt.rectTransform, 70f, ty - 2f, W - 130f, 26f);
            ty += 30f;
            VUi.Place(box.rectTransform, 20f, y, W - 40f, ty + 6f);
            y += ty + 18f;

            // 왼쪽: 담으면 바뀌는 것 (원작 스탯 아이콘 줄)
            var head2 = VUi.Line(card, "담으면 바뀌는 것", 19f, VUi.Section, TextAlignmentOptions.MidlineLeft);
            VUi.Place(head2.rectTransform, 30f, y, 400f, 26f);
            float ly = y + 30f, lw = W * 0.58f;
            float before = s.BodyScale, after = Mathf.Clamp(before + d.HeightAdd, 0.7f, 1.8f);
            StatRow(card, "ui:height", "몸 크기(키)", before.ToString("0.00", CultureInfo.InvariantCulture), after.ToString("0.00", CultureInfo.InvariantCulture), 30f, ly, lw);
            ly += 32f;
            var entries = CardDiff.SoulEntries(d, level);
            for (int k = 0; k < entries.Count && k < 4; k++)
            {
                StatRow(card, entries[k].Icon, entries[k].Label, entries[k].From, entries[k].To, 30f, ly, lw);
                ly += 32f;
            }
            var uses = About.FusionUses(d.Id);
            if (uses.Count > 0)
            {
                var fu = VUi.Line(card, "합성: " + uses[0], 17f, VUi.Soul, TextAlignmentOptions.MidlineLeft, 12f);
                VUi.Place(fu.rectTransform, 30f, ly + 2f, lw, 26f);
            }

            // 오른쪽: 내 몸 전 → 후 (직업 아이콘을 몸 크기 비율로)
            float px = W * 0.64f, pw = W - px - 30f, ph = H - y - 24f;
            var well = VUi.Panel(card, VUi.Inset, true, "Body");
            VUi.Place(well.rectTransform, px, y, pw, ph);
            Sprite me = icons != null ? icons.Icon("job:" + s.Job.Id) : null;
            float baseSize = Mathf.Min(pw * 0.32f, ph * 0.55f);
            Body(well.rectTransform, me, pw * 0.25f, ph * 0.62f, baseSize * before, new Color(0.85f, 0.92f, 1f, 0.9f), "지금");
            var arrow = VUi.Text(well.transform, "→", 30f, VUi.Gold, TextAlignmentOptions.Center);
            VUi.PlaceCentered(arrow.rectTransform, pw * 0.5f, ph * 0.5f, 40f, 40f);
            Body(well.rectTransform, me, pw * 0.75f, ph * 0.62f, baseSize * after, LookBridge.Tint(d.LookKey), "담은 뒤");

            BuildButtons(stage, s, replace);
        }

        static void Body(RectTransform parent, Sprite sprite, float cx, float feetY, float size, Color tint, string label)
        {
            var image = VUi.Icon(parent, sprite, tint, "Body");
            var rt = image.rectTransform;
            rt.anchorMin = rt.anchorMax = new Vector2(0f, 1f);
            rt.pivot = new Vector2(0.5f, 0f);
            rt.anchoredPosition = new Vector2(cx, -feetY);
            rt.sizeDelta = new Vector2(size, size);
            var t = VUi.Line(parent, label, 16f, VUi.Sub, TextAlignmentOptions.Center);
            VUi.PlaceCentered(t.rectTransform, cx, feetY + 18f, 120f, 22f);
        }

        void StatRow(RectTransform parent, string icon, string labelText, string from, string to, float x, float y, float w)
        {
            const float h = 30f;
            var ic = VUi.Icon(parent, icons != null ? icons.Icon(icon) : null);
            VUi.Place(ic.rectTransform, x, y + 1f, h - 2f, h - 2f);
            var lab = VUi.Line(parent, labelText, 20f, VUi.Sub, TextAlignmentOptions.MidlineLeft, 13f);
            VUi.Place(lab.rectTransform, x + h + 6f, y, w * 0.5f, h);
            string value = from == null ? VUi.Colored(to, VUi.Good) : from + "  →  " + VUi.Colored(to, VUi.Good);
            var val = VUi.Line(parent, value, 20f, Color.white, TextAlignmentOptions.MidlineRight, 13f);
            VUi.Place(val.rectTransform, x + h + 6f + w * 0.5f, y, w * 0.5f - h - 6f, h);
        }

        void BuildButtons(RectTransform stage, RunState s, bool replace)
        {
            float y = Top + H + 26f;
            if (!replace)
            {
                Button(stage, "1  담는다", "ui:soul", VUi.Confirm, 960f - 20f - 380f, y, 380f, -1);
                Button(stage, "2  태운다  ·  경험치", "ui:level", VUi.Quiet, 960f + 20f, y, 380f, -2);
                return;
            }
            // 칸이 찼으면: 바꿀 영혼(아이콘 · 이름 · Lv)
            var t = VUi.Line(stage, "영혼 칸이 찼어 — 바꿀 영혼을 골라 (1~" + s.SoulCount + ")", 22f, VUi.Gold, TextAlignmentOptions.Center);
            VUi.Place(t.rectTransform, 460f, y - 4f, 1000f, 30f);
            y += 32f;
            float bw = 300f, gap = 14f, total = s.SoulCount * bw + (s.SoulCount - 1) * gap;
            float x = 960f - total * 0.5f;
            for (int k = 0; k < s.SoulCount; k++)
            {
                OwnedSoul o = s.Souls[k];
                var b = VUi.Panel(stage, VUi.Slot, true, "Replace");
                VUi.Place(b.rectTransform, x + k * (bw + gap), y, bw, 64f);
                var ic = VUi.Icon(b.transform, icons != null ? icons.Icon(o.Def.IconKey) : null);
                VUi.Place(ic.rectTransform, 10f, 8f, 48f, 48f);
                var n = VUi.Line(b.transform, (k + 1) + "  " + o.Def.Name + "  Lv." + o.Level, 19f, Color.white, TextAlignmentOptions.MidlineLeft, 12f);
                VUi.Place(n.rectTransform, 66f, 0f, bw - 76f, 64f);
                int slot = k;
                UiHit.On(b).Click = () => pending = slot;
            }
            Button(stage, "Backspace  태운다  ·  경험치", "ui:level", VUi.Quiet, 960f - 220f, y + 78f, 440f, -2);
        }

        void Button(RectTransform stage, string text, string icon, Color color, float x, float y, float w, int action)
        {
            var b = VUi.Panel(stage, color, true, "Button");
            VUi.Place(b.rectTransform, x, y, w, 68f);
            var ic = VUi.Icon(b.transform, icons != null ? icons.Icon(icon) : null);
            VUi.Place(ic.rectTransform, 16f, 12f, 44f, 44f);
            var t = VUi.Line(b.transform, text, 24f, Color.white, TextAlignmentOptions.Center);
            VUi.Place(t.rectTransform, 60f, 0f, w - 76f, 68f);
            UiHit.On(b).Click = () => pending = action;
        }
    }
}
