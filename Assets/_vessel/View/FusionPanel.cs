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
    using Vessel.Core.Skills;

    /// <summary>
    /// S09 합성 (기획서 12.3·4.9) — M7b: 원작 카드 모양(uGUI), 합성 색 주황(빨강은 적 전용).
    /// 카드 1~3장: 띠에 **재료 A 아이콘 + 재료 B 아이콘 → 결과 아이콘**, 종류 리본(각성·융합·변이), 이름, "A/B 갈래 모양 유지",
    /// 설명 상자(보이는 변화), [아이콘] 피해 ×n · (융합) 칸 1개 반환. 버튼 넘기기(스킬 강화 1 + 체력 30%).
    /// 입력: 1~3·Enter/패드 A 합성, ←→로 고르기, Backspace/패드 B 넘기기. 맞는 합성이 없으면 넘기기만.
    /// </summary>
    public sealed class FusionPanel
    {
        const float InputDelay = 0.4f;
        const float CardW = 520f, CardH = 560f, Gap = 30f, Top = 170f, BandH = 150f;
        static readonly Color Shade = new Color(1f, 0.55f, 0.25f);

        RectTransform layer, root;
        IconBridge icons;
        float openedAt;
        int selected;
        bool open, axisHeld;
        int pending = -99;              // 마우스: 0~ 합성 · -2 넘기기
        readonly List<RectTransform> cards = new List<RectTransform>();
        readonly List<Image> frames = new List<Image>();
        readonly List<CanvasGroup> groups = new List<CanvasGroup>();
        readonly List<Vector2> homes = new List<Vector2>();

        public void Attach(RectTransform panelLayer, IconBridge iconBridge) { layer = panelLayer; icons = iconBridge; }

        public bool IsOpen { get { return open; } }

        public void Open(RunState s)
        {
            openedAt = Time.unscaledTime;
            selected = 0;
            pending = -99;
            Build(s);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            cards.Clear(); frames.Clear(); groups.Clear(); homes.Clear();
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
            if (s.Phase != RunPhase.ChoosingFusion || !Ready) return false;
            int n = s.FusionOfferCount;
            if (mouse >= 0 && mouse < n) return Done(sim, sim.ChooseFusion(mouse));
            if (mouse == -2) return Done(sim, sim.SkipFusion());
            float h = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(h) < 0.5f) axisHeld = false;
            else if (!axisHeld && n > 0) { axisHeld = true; selected = (selected + (h > 0 ? 1 : n - 1)) % n; }
            for (int k = 0; k < n; k++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + k) || Input.GetKeyDown(KeyCode.Keypad1 + k)) return Done(sim, sim.ChooseFusion(k));
            if (n > 0 && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0))) return Done(sim, sim.ChooseFusion(selected));
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton1) || (n == 0 && Input.GetKeyDown(KeyCode.Return)))
                return Done(sim, sim.SkipFusion());
            return false;
        }

        bool Done(RunSim sim, bool ok)
        {
            if (!ok) return false;
            if (sim.State.Phase == RunPhase.ChoosingFusion) Open(sim.State);
            else Close();
            return true;
        }

        public void Update()
        {
            if (!open) return;
            float now = Time.unscaledTime;
            for (int i = 0; i < cards.Count; i++)
            {
                float t = Mathf.Clamp01((now - openedAt - i * 0.07f) / 0.22f);
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                float lift = i == selected ? 1f : 0f;
                groups[i].alpha = eased;
                cards[i].anchoredPosition = new Vector2(homes[i].x, -homes[i].y + Mathf.Lerp(-28f, 0f, eased) + 12f * lift);
                frames[i].color = i == selected ? VUi.Gold : Shade;
            }
        }

        void Build(RunState s)
        {
            if (layer == null) return;
            if (root == null)
            {
                root = VUi.Rect(layer, "Fusion");
                VUi.Stretch(root);
            }
            SoulUi.Clear(root);
            root.gameObject.SetActive(true);
            cards.Clear(); frames.Clear(); groups.Clear(); homes.Clear();
            open = true;

            VUi.Dim(root, 0.8f, new Color(0.08f, 0.03f, 0.02f));
            var stage = VUi.Stage(root);
            var head = VUi.Heading(stage, "영혼로 불씨", 960f, 70f);
            head.color = Shade;
            int n = s.FusionOfferCount;
            var sub = VUi.Line(stage, n > 0 ? "합성할 것을 골라 — 재료 A의 갈래 모양을 그대로 이어받는다" : "지금 맞는 합성이 없어 — 넘기면 스킬 강화 1 + 체력 30%", 24f, VUi.Sub, TextAlignmentOptions.Center);
            VUi.Place(sub.rectTransform, 360f, 100f, 1200f, 34f);

            float total = n * CardW + Mathf.Max(0, n - 1) * Gap;
            float x0 = 960f - total * 0.5f;
            for (int i = 0; i < n; i++) BuildCard(stage, s, i, x0 + i * (CardW + Gap) + CardW * 0.5f, Top + CardH * 0.5f);

            float by = n > 0 ? Top + CardH + 30f : 420f;
            var b = VUi.Panel(stage, n > 0 ? VUi.Quiet : VUi.Blue, true, "Skip");
            VUi.Place(b.rectTransform, 960f - 280f, by, 560f, 68f);
            var bi = VUi.Icon(b.transform, icons != null ? icons.Icon("ui:level") : null);
            VUi.Place(bi.rectTransform, 16f, 12f, 44f, 44f);
            var bt = VUi.Line(b.transform, "넘기기  ·  스킬 강화 1 + 체력 30%   (Backspace)", 22f, Color.white, TextAlignmentOptions.Center);
            VUi.Place(bt.rectTransform, 60f, 0f, 484f, 68f);
            UiHit.On(b).Click = () => pending = -2;
        }

        void BuildCard(RectTransform stage, RunState s, int i, float cx, float cy)
        {
            FusionOption o = s.FusionOffer[i];
            FusionDef f = o.Def;
            SkillRuntime a = s.Slots[o.SlotA];
            var card = VUi.Framed(stage, VUi.Tint(Shade, 0.13f), Shade, 3f, "FusionCard");
            VUi.PlaceCentered(card, cx, cy, CardW, CardH);
            var frame = card.GetComponent<Image>();
            int index = i;
            var hit = UiHit.On(frame);
            hit.Enter = () => selected = index;
            hit.Click = () => pending = index;

            // 띠: A + B → 결과
            var band = VUi.Panel(card, VUi.Tint(Shade, 0.32f), true, "Band");
            VUi.Place(band.rectTransform, 3f, 3f, CardW - 6f, BandH - 3f);
            float py = (BandH - 3f) * 0.5f, ps = 86f;
            Plate(band.rectTransform, f.SkillA != null ? IconOf(SkillCatalog.Get(f.SkillA)) : null, 90f, py, ps, Shade);
            Mark(band.rectTransform, "+", 165f, py);
            Plate(band.rectTransform, MaterialIcon(f), 240f, py, ps, Shade);
            Mark(band.rectTransform, "→", 320f, py);
            Plate(band.rectTransform, IconOf(o.Result), 410f, py, 104f, VUi.Gold);
            var key = VUi.Line(band.transform, (i + 1).ToString(), 22f, new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.TopLeft);
            VUi.Place(key.rectTransform, 12f, 8f, 40f, 30f);

            string kind = About.FusionKindName(f.Kind);
            var ribbon = VUi.Panel(card, Shade, true, "Kind");
            var label = VUi.Line(ribbon.transform, kind, 19f, new Color(0.08f, 0.04f, 0.02f), TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            VUi.PlaceCentered(ribbon.rectTransform, CardW * 0.5f, BandH, Mathf.Max(160f, label.GetPreferredValues(kind).x + 44f), 40f);
            VUi.Stretch(label.rectTransform);

            float y = BandH + 30f;
            var name = VUi.Line(card, f.Name, 32f, Color.white, TextAlignmentOptions.Center);
            name.fontStyle = FontStyles.Bold;
            VUi.Place(name.rectTransform, 14f, y, CardW - 28f, 42f);
            y += 42f;
            SkillDef skillA = SkillCatalog.Get(f.SkillA);
            string keep = (skillA != null ? skillA.Name : f.SkillA) + " Lv.5 + " + BuildSummary.MaterialName(f);
            var under = VUi.Line(card, keep, 21f, VUi.Sub, TextAlignmentOptions.Center, 14f);
            VUi.Place(under.rectTransform, 14f, y, CardW - 28f, 30f);
            y += 40f;

            var box = VUi.Panel(card, new Color(0f, 0f, 0f, 0.3f), true, "About");
            float ty = 10f;
            var tag = VUi.Line(box.transform, (a.Branch == Branch.B ? "B" : "A") + " 갈래 모양 유지  ·  보이는 변화", 17f, VUi.Gold, TextAlignmentOptions.TopLeft);
            VUi.Place(tag.rectTransform, 14f, ty, CardW - 64f, 22f);
            ty += 24f;
            ty += VUi.Paragraph(box.transform, f.Text, 14f, ty, CardW - 64f, 21f, Color.white);
            VUi.Place(box.rectTransform, 18f, y, CardW - 36f, ty + 12f);
            y += ty + 24f;

            Row(card, "stat:Attack", "피해", "완성 ×1", "×" + f.DamageMul.ToString("0.#", CultureInfo.InvariantCulture), y);
            y += 34f;
            if (f.Kind == FusionKind.Merge) { Row(card, "ui:skill", "스킬 칸", null, "1칸 비워짐", y); y += 34f; }
            if (f.ExtraTags != null && f.ExtraTags.Length > 0) Row(card, "stat:FireAttack", "성질", null, f.ExtraTags[0] == "fire" ? "불" : f.ExtraTags[0], y);

            var group = card.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            cards.Add(card); frames.Add(frame); groups.Add(group); homes.Add(new Vector2(cx, cy));
        }

        void Plate(RectTransform parent, Sprite sprite, float cx, float cy, float size, Color border)
        {
            var plate = VUi.Framed(parent, VUi.Tint(Shade, 0.12f), border, 2f, "Plate");
            VUi.PlaceCentered(plate, cx, cy, size, size);
            var pic = VUi.Icon(plate, sprite);
            VUi.PlaceCentered(pic.rectTransform, size * 0.5f, size * 0.5f, size * 0.8f, size * 0.8f);
        }

        static void Mark(RectTransform parent, string text, float cx, float cy)
        {
            var t = VUi.Text(parent, text, 34f, VUi.Gold, TextAlignmentOptions.Center);
            t.fontStyle = FontStyles.Bold;
            VUi.PlaceCentered(t.rectTransform, cx, cy, 50f, 50f);
        }

        void Row(RectTransform parent, string icon, string labelText, string from, string to, float y)
        {
            const float h = 30f, x = 24f, w = CardW - 48f;
            var ic = VUi.Icon(parent, icons != null ? icons.Icon(icon) : null);
            VUi.Place(ic.rectTransform, x, y + 1f, h - 2f, h - 2f);
            var lab = VUi.Line(parent, labelText, 20f, VUi.Sub, TextAlignmentOptions.MidlineLeft);
            VUi.Place(lab.rectTransform, x + h + 6f, y, w * 0.45f, h);
            string value = from == null ? VUi.Colored(to, VUi.Good) : from + "  →  " + VUi.Colored(to, VUi.Good);
            var val = VUi.Line(parent, value, 20f, Color.white, TextAlignmentOptions.MidlineRight);
            VUi.Place(val.rectTransform, x + h + 6f + w * 0.45f, y, w * 0.55f - h - 6f, h);
        }

        Sprite IconOf(SkillDef d) { return d != null && icons != null ? icons.Icon(d.IconKey) : null; }

        Sprite MaterialIcon(FusionDef f)
        {
            if (icons == null) return null;
            switch (f.Kind)
            {
                case FusionKind.Awaken: { var p = Passives.Get(f.MaterialB); return p != null ? icons.Icon(p.IconKey) : null; }
                case FusionKind.Merge: return IconOf(SkillCatalog.Get(f.MaterialB));
                default: { var so = Souls.Get(f.MaterialB); return so != null ? icons.Icon(so.IconKey) : null; }
            }
        }
    }
}
