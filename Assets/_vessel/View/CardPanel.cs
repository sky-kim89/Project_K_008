namespace Vessel.View
{
    using System.Collections.Generic;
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
    /// S07 레벨업 카드 (기획서 12.3) — M7b: 원작 SoulLevelUpPopup 모양 그대로(uGUI, 코드 조립).
    /// 어둡게 깐 판 위 가운데 카드 3장(재능으로 4장), 종류 색: 스탯 파랑 · 재능 보라 · 스킬 주황(원작과 같음), 갈래 A 파랑 / B 주황 띠.
    /// 카드 한 장(위 → 아래): 종류 색 띠 + 가운데 아이콘 판 · 종류 리본 · **이름** · Lv.n → n+1 + 단계 점 ·
    /// **설명 상자**(무슨 스킬인지 + 이번 단계에서 바뀌는 것 — 하늘 "설명이 더 중요") ·
    /// **[원작 스탯 아이콘] 이름  지금 → 다음** 줄(CardDiff, 원작 카드의 스탯 줄과 같은 모양) · 합성 짝 한 줄 · 맨 아래 "지금 → 다음" 그림(CardSketch, 보조).
    /// 원작처럼 한 장씩 아래에서 떠오르고, 마우스를 올리거나 ←→로 고르면 살짝 들림 + 금빛 테두리.
    /// 입력(기획서 12.4): ←→ + Enter, 숫자 1~4, 마우스, 패드 스틱 + A · R/패드 X 다시 뽑기 · F/패드 Y 봉인 · H/패드 LB 보류
    /// (봉인·보류는 재능이 있을 때만 보임) · Backspace/패드 Back 건너뛰기(체력 15%). 뜬 직후 0.4초는 입력 무시.
    /// 카드를 열 때 한 번 짓고(원작 풀), 매 프레임은 움직임·반짝만.
    /// </summary>
    public sealed class CardPanel
    {
        const float InputDelay = 0.4f;
        const float CardH = 760f, BandH = 140f, Plate = 104f, IconSize = 84f, Gap = 26f, CardsTop = 132f, SketchH = 120f;
        const float Rise = 0.22f, Lift = 12f, Drop = 28f;

        sealed class CardView
        {
            public RectTransform Rect;
            public Image Frame, Band;
            public CanvasGroup Group;
            public Color FrameColor, BandColor, BandLit;
            public Vector2 Home;
            public float Delay, Hover;
        }

        RectTransform layer, root;
        IconBridge icons;
        int selected;
        float openedAt;
        bool axisHeld, open;
        int pendingPick = -1, pendingAction;      // 마우스: 카드 번호 / 1 다시 뽑기 · 2 건너뛰기 · 3 봉인 · 4 보류
        readonly List<CardView> views = new List<CardView>();
        readonly List<Image> pulses = new List<Image>();

        public void Attach(RectTransform panelLayer, IconBridge iconBridge) { layer = panelLayer; icons = iconBridge; }

        public bool IsOpen { get { return open; } }

        /// <summary>카드가 새로 떴을 때(레벨업·다시 뽑기·연속 레벨업) 부름 — 창을 새로 지음.</summary>
        public void Open(RunState s)
        {
            selected = 0;
            openedAt = Time.unscaledTime;
            pendingPick = -1;
            pendingAction = 0;
            Build(s);
        }

        public void Close()
        {
            if (!open) return;
            open = false;
            views.Clear();
            pulses.Clear();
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

        /// <summary>키보드·패드·마우스(눌러 둔 것). 고르거나 다시 뽑거나 건너뛰면 true.</summary>
        public bool HandleInput(RunSim sim)
        {
            RunState s = sim.State;
            if (s.Phase != RunPhase.ChoosingCard) { pendingPick = -1; pendingAction = 0; return false; }
            int mousePick = pendingPick, mouseAction = pendingAction;
            pendingPick = -1;
            pendingAction = 0;
            if (!Ready) return false;
            int n = s.OfferCount;
            if (mousePick >= 0 && mousePick < n) return Choose(sim, mousePick);
            if (mouseAction == 1) return Reroll(sim);
            if (mouseAction == 2) return Skip(sim);
            if (mouseAction == 3) return Seal(sim);
            if (mouseAction == 4) return Hold(sim);

            float h = Input.GetAxisRaw("Horizontal");
            if (Mathf.Abs(h) < 0.5f) axisHeld = false;
            else if (!axisHeld)
            {
                axisHeld = true;
                selected = (selected + (h > 0 ? 1 : n - 1)) % Mathf.Max(1, n);
            }
            for (int k = 0; k < n && k < 4; k++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + k) || Input.GetKeyDown(KeyCode.Keypad1 + k)) return Choose(sim, k);
            if (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.KeypadEnter) || Input.GetKeyDown(KeyCode.JoystickButton0)) return Choose(sim, selected);
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton2)) return Reroll(sim);
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton6)) return Skip(sim);
            // 봉인 F/Y · 보류 H/LB (재능 "봉인의 인장"·"붙드는 손"이 있을 때만, 기획서 12.4)
            if (Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.JoystickButton3)) return Seal(sim);
            if (Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.JoystickButton4)) return Hold(sim);
            return false;
        }

        bool Choose(RunSim sim, int index)
        {
            if (!sim.Choose(index)) return false;
            AfterPick(sim.State);
            return true;
        }

        bool Reroll(RunSim sim)
        {
            if (!sim.Reroll()) return false;
            Open(sim.State);
            return true;
        }

        bool Skip(RunSim sim)
        {
            sim.Skip();
            AfterPick(sim.State);
            return true;
        }

        bool Seal(RunSim sim)
        {
            if (!sim.Seal(selected)) return false;
            Open(sim.State);
            return true;
        }

        bool Hold(RunSim sim)
        {
            if (!sim.Hold(selected)) return false;
            Open(sim.State);
            return true;
        }

        void AfterPick(RunState s)
        {
            if (s.Phase == RunPhase.ChoosingCard) Open(s); // 레벨업이 쌓였으면 연달아
            else Close();
        }

        /// <summary>매 프레임(창이 열려 있을 때): 떠오름·들림·금빛 테두리·완성 반짝.</summary>
        public void Update()
        {
            if (!open) return;
            float now = Time.unscaledTime, dt = Time.unscaledDeltaTime;
            for (int i = 0; i < views.Count; i++)
            {
                CardView v = views[i];
                if (v.Rect == null) continue;
                float t = Mathf.Clamp01((now - openedAt - v.Delay) / Rise);
                float eased = 1f - (1f - t) * (1f - t) * (1f - t);
                v.Hover = Mathf.MoveTowards(v.Hover, i == selected ? 1f : 0f, dt * 8f);
                v.Group.alpha = eased;
                v.Rect.localScale = Vector3.one * (Mathf.Lerp(0.92f, 1f, eased) * (1f + 0.03f * v.Hover));
                v.Rect.anchoredPosition = new Vector2(v.Home.x, -v.Home.y + Mathf.Lerp(-Drop, 0f, eased) + Lift * v.Hover);
                v.Frame.color = Color.Lerp(v.FrameColor, VUi.Gold, v.Hover);
                v.Band.color = Color.Lerp(v.BandColor, v.BandLit, v.Hover);
            }
            CardSketch.Pulse(pulses, now);
        }

        // ------------------------------------------------------------------ 짓기

        void Build(RunState s)
        {
            if (layer == null) return;
            if (root == null)
            {
                root = VUi.Rect(layer, "Cards");
                VUi.Stretch(root);
            }
            SoulUi.Clear(root);
            root.gameObject.SetActive(true);
            views.Clear();
            pulses.Clear();
            open = true;

            VUi.Dim(root, 0.82f);
            var stage = VUi.Stage(root);
            VUi.Heading(stage, "레벨업", 960f, 62f);
            var sub = VUi.Line(stage, "Lv." + s.CardLevel + "  ·  하나를 골라", 24f, VUi.Sub, TextAlignmentOptions.Center);
            VUi.Place(sub.rectTransform, 560f, 92f, 800f, 34f);

            int n = s.OfferCount;
            float w = n >= 4 ? 430f : 480f;
            float total = n * w + (n - 1) * Gap;
            float x0 = 960f - total * 0.5f;
            for (int i = 0; i < n; i++)
            {
                float cx = x0 + i * (w + Gap) + w * 0.5f;
                BuildCard(stage, s, i, cx, CardsTop + CardH * 0.5f, w);
            }
            // 갈래 카드 A·B 사이 "택1" (기획서 12.3 S07)
            for (int i = 0; i + 1 < n; i++)
            {
                Card c = s.Offer[i];
                if (!c.IsBranch || c.Branch != Branch.A || !s.Offer[i + 1].IsBranch) continue;
                float gx = x0 + (i + 1) * (w + Gap) - Gap * 0.5f;
                var pill = VUi.Framed(stage, VUi.Header, VUi.Gold, 2f, "OneOf");
                VUi.PlaceCentered(pill, gx, CardsTop + CardH * 0.5f, 64f, 40f);
                var t = VUi.Line(pill, "택1", 20f, VUi.Gold, TextAlignmentOptions.Center);
                VUi.Stretch(t.rectTransform);
            }
            BuildFoot(stage, s);
        }

        void BuildCard(RectTransform stage, RunState s, int i, float cx, float cy, float w)
        {
            Card c = s.Offer[i];
            Describe(c, out Color shade, out Color frame, out string kind, out string sub, out Sprite icon);

            var card = VUi.Framed(stage, VUi.Tint(shade, 0.13f), frame, 3f, "Card");
            VUi.PlaceCentered(card, cx, cy, w, CardH);
            var frameImage = card.GetComponent<Image>();
            var hit = UiHit.On(frameImage);
            int index = i;
            hit.Enter = () => selected = index;
            hit.Click = () => pendingPick = index;

            // 띠 + 아이콘 판 (원작 Band · Plate)
            var band = VUi.Panel(card, VUi.Tint(shade, 0.32f), true, "Band");
            VUi.Place(band.rectTransform, 3f, 3f, w - 6f, BandH - 3f);
            var plate = VUi.Framed(band.transform, VUi.Tint(shade, 0.12f), frame, 2f, "Plate");
            VUi.PlaceCentered(plate, (w - 6f) * 0.5f, (BandH - 3f) * 0.5f, Plate, Plate);
            var pic = VUi.Icon(plate, icon);
            VUi.PlaceCentered(pic.rectTransform, Plate * 0.5f, Plate * 0.5f, IconSize, IconSize);
            var key = VUi.Line(band.transform, (i + 1).ToString(), 22f, new Color(1f, 1f, 1f, 0.55f), TextAlignmentOptions.TopLeft);
            VUi.Place(key.rectTransform, 12f, 8f, 40f, 30f);
            if (c.FusionPair)
            {
                var pair = VUi.Framed(band.transform, VUi.Inset, VUi.Soul, 2f, "FusionPair");
                VUi.Place(pair, w - 6f - 132f, 10f, 122f, 34f);
                var pi = VUi.Icon(pair, icons != null ? icons.Icon("ui:soul") : null);
                VUi.Place(pi.rectTransform, 6f, 4f, 26f, 26f);
                var pt = VUi.Line(pair, "합성 짝", 18f, VUi.Soul, TextAlignmentOptions.MidlineLeft);
                VUi.Place(pt.rectTransform, 36f, 0f, 82f, 34f);
            }

            // 종류 리본(띠 아래 가장자리에 걸침)
            var ribbon = VUi.Panel(card, shade, true, "Kind");
            var label = VUi.Line(ribbon.transform, kind, 19f, new Color(0.05f, 0.05f, 0.08f), TextAlignmentOptions.Center);
            label.fontStyle = FontStyles.Bold;
            float rw = Mathf.Clamp(label.GetPreferredValues(kind).x + 44f, 110f, w - 40f);
            VUi.PlaceCentered(ribbon.rectTransform, w * 0.5f, BandH, rw, 40f);
            VUi.Stretch(label.rectTransform);

            // 이름 · 단계
            float y = BandH + 30f;
            var name = VUi.Line(card, c.Name, 30f, Color.white, TextAlignmentOptions.Center, 20f);
            name.fontStyle = FontStyles.Bold;
            VUi.Place(name.rectTransform, 14f, y, w - 28f, 40f);
            y += 40f;
            var under = VUi.Line(card, sub, 22f, VUi.Sub, TextAlignmentOptions.Center);
            VUi.Place(under.rectTransform, 14f, y, w - 28f, 30f);
            y += 32f;
            if (c.Skill != null && c.Kind != CardKind.Ultimate)
            {
                int lv = c.Kind == CardKind.SkillUpgrade ? c.ToLevel : 1;
                VUi.Pips(card, w * 0.5f - (5 * 14f + 4 * 6f) * 0.5f, y, 14f, 6f, lv, Balance.MaxSkillLevel, c.Branch);
                y += 22f;
            }
            else if (c.Talent != null || c.Passive != null)
            {
                int max = c.Talent != null ? c.Talent.MaxLevel : c.Passive.MaxLevel;
                VUi.Pips(card, w * 0.5f - (max * 14f + (max - 1) * 6f) * 0.5f, y, 14f, 6f, c.ToLevel, max, Branch.None);
                y += 22f;
            }
            VUi.Rule(card, 22f, y + 4f, w - 44f, 1f, new Color(shade.r, shade.g, shade.b, 0.4f));
            y += 14f;

            // 설명 상자: 무슨 스킬인지 + 이번 단계 (원작 About 상자)
            bool sketch = c.Skill != null && c.After != null && c.Kind != CardKind.Ultimate;
            float bottom = CardH - (sketch ? SketchH + 24f : 18f);
            float pad = 14f, boxW = w - 36f;
            string about = AboutOf(c);
            string change = ChangeOf(c);
            var box = VUi.Panel(card, new Color(0f, 0f, 0f, 0.3f), true, "About");
            float ty = 10f;
            if (about.Length > 0) ty += VUi.Paragraph(box.transform, about, pad, ty, boxW - pad * 2f, 21f, new Color(0.92f, 0.93f, 0.96f)) + 6f;
            if (change.Length > 0)
            {
                var tag = VUi.Line(box.transform, ChangeTag(c), 17f, VUi.Gold, TextAlignmentOptions.TopLeft);
                VUi.Place(tag.rectTransform, pad, ty, boxW - pad * 2f, 22f);
                ty += 22f;
                ty += VUi.Paragraph(box.transform, change, pad, ty, boxW - pad * 2f, 21f, Color.white);
            }
            float boxH = Mathf.Min(ty + 10f, 190f);
            VUi.Place(box.rectTransform, 18f, y, boxW, boxH);
            y += boxH + 10f;

            // [원작 스탯 아이콘] 이름   지금 → 다음
            var entries = CardDiff.EntriesFor(c);
            if (c.Kind == CardKind.NewSkill || c.Kind == CardKind.Ultimate) entries = FirstLook(c);
            var uses = About.FusionUses(c.Key);
            const float rowH = 32f;
            int room = Mathf.Max(0, (int)((bottom - y - (uses.Count > 0 ? 30f : 0f)) / rowH));
            int shown = Mathf.Min(entries.Count, room);
            for (int k = 0; k < shown; k++)
            {
                var e = entries[k];
                if (k == shown - 1 && entries.Count > shown)
                {
                    var more = VUi.Line(card, "그 밖에 " + (entries.Count - shown + 1) + "가지 더", 18f, VUi.Sub, TextAlignmentOptions.MidlineLeft);
                    VUi.Place(more.rectTransform, 58f, y, w - 76f, rowH);
                    y += rowH;
                    break;
                }
                StatRow(card, e, 22f, y, w - 44f, rowH);
                y += rowH;
            }

            // 합성 짝 한 줄 (기획서 4.9 "미리 알기")
            if (uses.Count > 0 && y + 28f <= bottom)
            {
                var fu = VUi.Line(card, "합성: " + uses[0], 17f, VUi.Soul, TextAlignmentOptions.MidlineLeft, 12f);
                VUi.Place(fu.rectTransform, 22f, y + 2f, w - 44f, 26f);
            }

            // "지금 → 다음" 그림 (보조, M5 CardSketch)
            if (sketch)
            {
                var area = VUi.Rect(card, "Sketch");
                VUi.Place(area, 18f, CardH - SketchH - 16f, w - 36f, SketchH);
                CardSketch.Build(area, w - 36f, SketchH, c.Kind == CardKind.NewSkill ? null : c.Before, c.After, SkillFxView.ColorOf(c.Skill.Index), pulses);
            }

            var group = card.gameObject.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            views.Add(new CardView
            {
                Rect = card, Frame = frameImage, Band = band, Group = group, FrameColor = frame,
                BandColor = VUi.Tint(shade, 0.32f), BandLit = VUi.Tint(shade, 0.48f), Home = new Vector2(cx, cy), Delay = i * 0.07f,
            });
        }

        /// <summary>[아이콘] 이름 ....... 지금 → 다음(초록). 지금이 없으면(새로 얻음) 다음만.</summary>
        void StatRow(RectTransform parent, CardDiff.DiffLine e, float x, float y, float w, float h)
        {
            var ic = VUi.Icon(parent, icons != null ? icons.Icon(e.Icon) : null);
            VUi.Place(ic.rectTransform, x, y + 2f, h - 4f, h - 4f);
            var lab = VUi.Line(parent, e.Label, 20f, VUi.Sub, TextAlignmentOptions.MidlineLeft, 13f);
            VUi.Place(lab.rectTransform, x + h + 4f, y, w * 0.48f, h);
            string value = e.From == null ? VUi.Colored(e.To, VUi.Good) : e.From + "  →  " + VUi.Colored(e.To, VUi.Good);
            var val = VUi.Line(parent, value, 20f, Color.white, TextAlignmentOptions.MidlineRight, 13f);
            VUi.Place(val.rectTransform, x + h + 4f + w * 0.48f, y, w - (h + 4f) - w * 0.48f, h);
        }

        /// <summary>새 스킬·필살기: 비교할 "지금"이 없으니 Lv.1의 주요 값(피해·재사용·범위·개수)을 아이콘 줄로.</summary>
        static List<CardDiff.DiffLine> FirstLook(Card c)
        {
            var list = new List<CardDiff.DiffLine>();
            SkillParams p = c.After;
            if (p == null) return list;
            list.Add(new CardDiff.DiffLine("stat:Attack", "피해", null, p.Damage.ToString("0.#")));
            if (p.Cooldown > 0f) list.Add(new CardDiff.DiffLine("ui:cooldown", "재사용", null, p.Cooldown.ToString("0.#") + "초"));
            if (p.Count > 1) list.Add(new CardDiff.DiffLine("stat:DoubleHit", "개수", null, p.Count.ToString()));
            if (p.Radius > 0f) list.Add(new CardDiff.DiffLine("ui:range", "범위 반경", null, p.Radius.ToString("0.#") + "칸"));
            if (p.Range > 0f && p.Emit != Emit.AroundSelf && p.Emit != Emit.Arc) list.Add(new CardDiff.DiffLine("stat:Accuracy", "사거리", null, p.Range.ToString("0.#") + "칸"));
            if (p.Pierce != 0) list.Add(new CardDiff.DiffLine("ui:pierce", "관통", null, p.Pierce < 0 ? "전부" : p.Pierce.ToString()));
            return list;
        }

        static string AboutOf(Card c)
        {
            if (c.Skill != null) return About.Skill(c.Skill);
            if (c.Talent != null) return About.Talent(c.Talent.Id);
            if (c.Passive != null) return About.Passive(c.Passive.Id);
            return "최대 체력이 늘어난다.";
        }

        static string ChangeTag(Card c)
        {
            switch (c.Kind)
            {
                case CardKind.NewSkill: return "Lv.1";
                case CardKind.Ultimate: return "필살기 · Q / RB";
                case CardKind.SkillUpgrade: return c.IsBranch ? "Lv." + c.ToLevel + " 갈래 " + (c.Branch == Branch.B ? "B" : "A") + "  ·  고르면 이 길로 끝까지" : "Lv." + c.ToLevel + "에서 바뀌는 것";
                default: return c.FromLevel == 0 ? "1단계" : c.ToLevel + "단계에서";
            }
        }

        static string ChangeOf(Card c)
        {
            string t = c.Text ?? "";
            if (c.Kind == CardKind.Stat) return "";
            return t;
        }

        void Describe(Card c, out Color shade, out Color frame, out string kind, out string sub, out Sprite icon)
        {
            string iconKey;
            switch (c.Kind)
            {
                case CardKind.SkillUpgrade:
                    shade = VUi.SkillShade;
                    frame = c.IsBranch ? (c.Branch == Branch.B ? VUi.BranchB : VUi.BranchA) : VUi.Gold;
                    if (c.IsBranch)
                    {
                        kind = BuildSummary.BranchName(c.Skill, c.Branch);          // "A 쌍베기"
                        if (kind.Length <= 1) kind = "갈래 " + kind;
                    }
                    else kind = "스킬 강화";
                    sub = "Lv." + c.FromLevel + "  →  " + VUi.Colored("Lv." + c.ToLevel, VUi.Gold) + (c.ToLevel >= Balance.MaxSkillLevel ? "  " + VUi.Colored("완성", VUi.Gold) : "");
                    iconKey = c.Skill.IconKey;
                    break;
                case CardKind.NewSkill:
                    shade = VUi.SkillShade; frame = VUi.Gold; kind = "새 스킬";
                    sub = (c.Skill.Job == "" ? "공통" : Names.Job(c.Skill.Job)) + (c.Skill.IsMovement ? " · 이동형" : "") + "  ·  " + VUi.Colored("Lv.1", VUi.Gold);
                    iconKey = c.Skill.IconKey;
                    break;
                case CardKind.Ultimate:
                    shade = VUi.Gold; frame = VUi.Gold; kind = "필살기";
                    sub = Names.Job(c.Skill.Job) + " 필살기";
                    iconKey = c.Skill.IconKey;
                    break;
                case CardKind.Talent:
                    shade = VUi.TalentShade; frame = c.Talent.Rarity == TalentRarity.Legendary ? VUi.Gold : c.Talent.Rarity == TalentRarity.Rare ? VUi.TalentShade : VUi.Border;
                    kind = c.Talent.Kind == TalentKind.Job ? "직업 재능" : c.Talent.Kind == TalentKind.Inherited ? "계승 재능" : "그릇 재능";
                    sub = c.FromLevel == 0 ? "새로 얻음" : c.FromLevel + "단계  →  " + VUi.Colored(c.ToLevel + "단계", VUi.Gold);
                    if (c.ToLevel >= c.Talent.MaxLevel && c.FromLevel > 0) sub += "  " + VUi.Colored("마스터", VUi.Gold);
                    iconKey = c.Talent.IconKey;
                    break;
                case CardKind.Passive:
                    shade = VUi.SkillShade; frame = VUi.Good;
                    kind = c.FromLevel == 0 ? "새 패시브" : "패시브 강화";
                    sub = c.FromLevel == 0 ? "새로 얻음" : c.FromLevel + "단계  →  " + VUi.Colored(c.ToLevel + "단계", VUi.Gold);
                    iconKey = c.Passive.IconKey;
                    break;
                default:
                    shade = VUi.StatShade; frame = VUi.Hp; kind = "스탯";
                    sub = "최대 체력 +10";
                    iconKey = "stat:MaxHp";
                    break;
            }
            icon = icons != null ? icons.Icon(iconKey) : null;
        }

        void BuildFoot(RectTransform stage, RunState s)
        {
            // 원작 Foot: 다시 뽑기(파랑) · 나중에(회색) — 우리는 건너뛰기 + 재능이 있을 때 봉인·보류
            var buttons = new List<KeyValuePair<string, int>>();
            buttons.Add(new KeyValuePair<string, int>("다시 뽑기  R  ·  " + s.RerollsLeft, 1));
            buttons.Add(new KeyValuePair<string, int>("건너뛰기  ·  체력 15%", 2));
            if (s.SealsLeft > 0) buttons.Add(new KeyValuePair<string, int>("봉인  F  ·  " + s.SealsLeft, 3));
            if (s.HoldsLeft > 0) buttons.Add(new KeyValuePair<string, int>("보류  H  ·  " + s.HoldsLeft, 4));
            float bw = 330f, gap = 18f, total = buttons.Count * bw + (buttons.Count - 1) * gap;
            float x = 960f - total * 0.5f, y = CardsTop + CardH + 24f;
            for (int i = 0; i < buttons.Count; i++)
            {
                int action = buttons[i].Value;
                bool enabled = action != 1 || s.RerollsLeft > 0;
                Color color = action == 1 ? VUi.Blue : VUi.Quiet;
                var b = VUi.Panel(stage, enabled ? color : new Color(color.r * 0.5f, color.g * 0.5f, color.b * 0.5f, 0.7f), true, "Button");
                VUi.Place(b.rectTransform, x + i * (bw + gap), y, bw, 64f);
                string iconKey = action == 1 ? "guild:free_reroll" : action == 3 ? "skill:soul_seal" : action == 4 ? "ui:preserve" : null;
                float left = 0f;
                if (iconKey != null && icons != null)
                {
                    var ic = VUi.Icon(b.transform, icons.Icon(iconKey));
                    VUi.Place(ic.rectTransform, 14f, 12f, 40f, 40f);
                    left = 44f;
                }
                var t = VUi.Line(b.transform, buttons[i].Key, 22f, enabled ? Color.white : new Color(1f, 1f, 1f, 0.45f), TextAlignmentOptions.Center);
                VUi.Place(t.rectTransform, 10f + left, 0f, bw - 20f - left, 64f);
                if (enabled)
                {
                    var hit = UiHit.On(b);
                    hit.Click = () => pendingAction = action;
                }
            }
            var hint = VUi.Line(stage, "←→ 고르기 · Enter 확정 · 숫자 1~" + s.OfferCount + " 바로 고르기 · Backspace 건너뛰기", 18f, new Color(1f, 1f, 1f, 0.45f), TextAlignmentOptions.Center);
            VUi.Place(hint.rectTransform, 360f, y + 70f, 1200f, 24f);
        }
    }
}
