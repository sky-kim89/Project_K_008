namespace Vessel.View
{
    using System.Collections.Generic;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Growth;
    using Vessel.Core.Sim;
    using Vessel.Core.Skills;

    /// <summary>
    /// 레벨업 카드 (기획서 12.3 S07, IMGUI — 화면 전체가 같은 방식).
    /// 카드: 종류 띠 · 아이콘 · 이름 · Lv.n → n+1 · 기획서 4.4 한 줄 · **"지금 → 다음" 한 컷(CardSketch: 값으로 그린 도식,
    /// 같은 축척)** · 바뀌는 값 숫자 비교 · 단계 점. 분기 카드(A·B)는 나란히 + 사이에 "택1".
    /// 입력(기획서 12.4): ←→ + Enter, 숫자 1~4, 마우스, 패드 스틱 + A · R/패드 X 다시 뽑기 · F/패드 Y 봉인 · H/패드 LB 보류
    /// (봉인·보류는 재능이 있을 때만 보임) · Backspace/패드 Back 건너뛰기(체력 15%). 뜬 직후 0.4초는 입력 무시.
    /// </summary>
    public sealed class CardPanel
    {
        const float InputDelay = 0.4f;
        int selected;
        float openedAt;
        bool axisHeld;
        readonly List<string>[] diffs = { new List<string>(), new List<string>(), new List<string>(), new List<string>() };

        /// <summary>카드가 새로 떴을 때(레벨업·다시 뽑기·연속 레벨업) 부름.</summary>
        public void Open(RunState s)
        {
            selected = 0;
            openedAt = Time.unscaledTime;
            for (int i = 0; i < s.OfferCount && i < diffs.Length; i++)
                diffs[i] = CardDiff.For(s.Offer[i]);
        }

        bool Ready { get { return Time.unscaledTime - openedAt >= InputDelay; } }

        /// <summary>키보드·패드. 고르거나 다시 뽑거나 건너뛰면 true.</summary>
        public bool HandleInput(RunSim sim)
        {
            RunState s = sim.State;
            if (s.Phase != RunPhase.ChoosingCard || !Ready) return false;
            int n = s.OfferCount;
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
            if (Input.GetKeyDown(KeyCode.R) || Input.GetKeyDown(KeyCode.JoystickButton2)) { if (sim.Reroll()) { Open(s); return true; } }
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton6)) { sim.Skip(); AfterPick(s); return true; }
            // 봉인 F/Y · 보류 H/LB (재능 "봉인의 인장"·"붙드는 손"이 있을 때만, 기획서 12.4)
            if ((Input.GetKeyDown(KeyCode.F) || Input.GetKeyDown(KeyCode.JoystickButton3)) && sim.Seal(selected)) { Open(s); return true; }
            if ((Input.GetKeyDown(KeyCode.H) || Input.GetKeyDown(KeyCode.JoystickButton4)) && sim.Hold(selected)) { Open(s); return true; }
            return false;
        }

        bool Choose(RunSim sim, int index)
        {
            if (!sim.Choose(index)) return false;
            AfterPick(sim.State);
            return true;
        }

        void AfterPick(RunState s)
        {
            if (s.Phase == RunPhase.ChoosingCard) Open(s); // 레벨업이 쌓였으면 연달아
        }

        /// <summary>OnGUI에서. 마우스로 고르면 true.</summary>
        public bool Draw(RunSim sim, IconBridge icons)
        {
            RunState s = sim.State;
            if (s.Phase != RunPhase.ChoosingCard) return false;
            float sc = GuiKit.Scale;
            GuiKit.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0f, 0f, 0f, 0.55f));
            GUI.Label(new Rect(0, 60 * sc, Screen.width, 50 * sc), "레벨 " + s.CardLevel + " — 하나를 골라", GuiKit.Big);

            int n = s.OfferCount;
            float w = 400 * sc, h = 610 * sc, gap = 40 * sc;
            float total = n * w + (n - 1) * gap;
            float x0 = (Screen.width - total) * 0.5f, y0 = 150 * sc;
            bool picked = false;
            for (int i = 0; i < n; i++)
            {
                var r = new Rect(x0 + i * (w + gap), y0, w, h);
                if (DrawCard(r, s, i, icons) && Ready) picked = Choose(sim, i);
                if (picked) return true;
                Card c = s.Offer[i];
                if (c.IsBranch && c.Branch == Branch.A && i + 1 < n)
                    GUI.Label(new Rect(r.xMax, y0 + h * 0.45f, gap, 40 * sc), "택1", GuiKit.Center);
            }

            float by = y0 + h + 30 * sc;
            if (GUI.Button(new Rect(Screen.width * 0.5f - 330 * sc, by, 300 * sc, 56 * sc), "다시 뽑기 (R) · 남은 " + s.RerollsLeft) && Ready)
            {
                if (sim.Reroll()) Open(s);
                return true;
            }
            if (GUI.Button(new Rect(Screen.width * 0.5f + 30 * sc, by, 300 * sc, 56 * sc), "건너뛰기 (Backspace) · 체력 15%") && Ready)
            {
                sim.Skip();
                AfterPick(s);
                return true;
            }
            // 봉인·보류 버튼은 재능이 있을 때만 보임 (기획서 12.3 S07)
            float by2 = by + 66 * sc;
            if (s.SealsLeft > 0 && GUI.Button(new Rect(Screen.width * 0.5f - 330 * sc, by2, 300 * sc, 50 * sc), "봉인 (F) · 남은 " + s.SealsLeft) && Ready && sim.Seal(selected)) { Open(s); return true; }
            if (s.HoldsLeft > 0 && GUI.Button(new Rect(Screen.width * 0.5f + 30 * sc, by2, 300 * sc, 50 * sc), "보류 (H) · 남은 " + s.HoldsLeft) && Ready && sim.Hold(selected)) { Open(s); return true; }
            return false;
        }

        bool DrawCard(Rect r, RunState s, int i, IconBridge icons)
        {
            Card c = s.Offer[i];
            float sc = GuiKit.Scale;
            bool sel = i == selected;
            GuiKit.Rect(r, sel ? new Color(0.22f, 0.2f, 0.32f, 0.97f) : new Color(0.12f, 0.12f, 0.16f, 0.95f));
            if (sel) GuiKit.Rect(new Rect(r.x, r.y, r.width, 4 * sc), new Color(1f, 0.85f, 0.4f));

            string band; Color bandColor;
            switch (c.Kind)
            {
                case CardKind.SkillUpgrade: band = c.IsBranch ? "분기 " + c.Branch : "스킬 강화"; bandColor = c.IsBranch ? (c.Branch == Branch.A ? new Color(0.3f, 0.55f, 1f) : new Color(1f, 0.6f, 0.2f)) : new Color(0.4f, 0.75f, 0.45f); break;
                case CardKind.NewSkill: band = "새 스킬"; bandColor = new Color(0.55f, 0.45f, 0.9f); break;
                case CardKind.Ultimate: band = "필살기"; bandColor = new Color(1f, 0.8f, 0.3f); break;
                case CardKind.Talent: band = c.Talent.Kind == TalentKind.Job ? "직업 재능" : "그릇 재능"; bandColor = new Color(0.3f, 0.8f, 0.8f); break;
                case CardKind.Passive: band = "패시브"; bandColor = new Color(0.55f, 0.6f, 0.75f); break;
                default: band = "스탯"; bandColor = new Color(0.5f, 0.5f, 0.5f); break;
            }
            if (c.FusionPair) band += "  ◎ 합성 짝";
            GuiKit.Rect(new Rect(r.x, r.y + 4 * sc, r.width, 36 * sc), bandColor);
            GUI.Label(new Rect(r.x + 12 * sc, r.y + 6 * sc, r.width, 34 * sc), "[" + (i + 1) + "] " + band, GuiKit.Label);

            float y = r.y + 52 * sc;
            if (c.Kind == CardKind.Talent || c.Kind == CardKind.Passive)
            {
                string icon = c.Talent != null ? c.Talent.IconKey : c.Passive.IconKey;
                IconBridge.Draw(new Rect(r.x + 12 * sc, y, 96 * sc, 96 * sc), icons != null ? icons.Icon(icon) : null, Color.white);
                GUI.Label(new Rect(r.x + 120 * sc, y, r.width - 130 * sc, 40 * sc), c.Name, GuiKit.Label);
                GUI.Label(new Rect(r.x + 120 * sc, y + 36 * sc, r.width - 130 * sc, 30 * sc), c.FromLevel == 0 ? "새로 얻음" : c.FromLevel + "단계 → " + c.ToLevel + "단계", GuiKit.Small);
            }
            else if (c.Skill != null)
            {
                IconBridge.Draw(new Rect(r.x + 12 * sc, y, 96 * sc, 96 * sc), icons != null ? icons.Icon(c.Skill.IconKey) : null, Color.white);
                string lv = c.Kind == CardKind.SkillUpgrade ? "Lv." + c.FromLevel + " → " + c.ToLevel : (c.Kind == CardKind.NewSkill ? "Lv.1" : "");
                GUI.Label(new Rect(r.x + 120 * sc, y, r.width - 130 * sc, 40 * sc), c.Skill.Name, GuiKit.Label);
                GUI.Label(new Rect(r.x + 120 * sc, y + 36 * sc, r.width - 130 * sc, 30 * sc), lv, GuiKit.Small);
                DrawDots(new Rect(r.x + 120 * sc, y + 68 * sc, 160 * sc, 20 * sc), c.Kind == CardKind.SkillUpgrade ? c.ToLevel : 1, c.Branch);
            }
            y += 110 * sc;
            GUI.Label(new Rect(r.x + 12 * sc, y, r.width - 24 * sc, 80 * sc), c.Text, GuiKit.Label);
            y += 84 * sc;
            if (c.Skill != null && c.After != null)
            {
                // "지금 → 다음" 한 컷 (기획서 4.2: 운석 1개 → 3개) — 같은 축척이라 커진 것이 실제로 크게 보임
                CardSketch.DrawPair(new Rect(r.x + 12 * sc, y, r.width - 24 * sc, 130 * sc), c.Kind == CardKind.NewSkill ? null : c.Before, c.After, SkillFxView.ColorOf(c.Skill.Index));
                y += 138 * sc;
            }
            GuiKit.Rect(new Rect(r.x + 12 * sc, y, r.width - 24 * sc, 2 * sc), new Color(1f, 1f, 1f, 0.2f));
            y += 8 * sc;
            GUI.Label(new Rect(r.x + 12 * sc, y, r.width, 26 * sc), "지금 → 다음", GuiKit.Small);
            y += 28 * sc;
            var lines = i < diffs.Length ? diffs[i] : null;
            if (lines != null)
                for (int k = 0; k < lines.Count && k < (c.Skill != null && c.After != null ? 4 : 7); k++)
                {
                    GUI.Label(new Rect(r.x + 20 * sc, y, r.width - 30 * sc, 26 * sc), "· " + lines[k], GuiKit.Small);
                    y += 26 * sc;
                }
            return GUI.Button(r, GUIContent.none, GUIStyle.none);
        }

        /// <summary>단계 점 5개: 찬 점, 갈래를 고른 단계부터 A 파랑 / B 주황 (기획서 12.3 S06).</summary>
        public static void DrawDots(Rect r, int level, Branch b)
        {
            float d = r.height, gap = d * 0.5f;
            for (int k = 1; k <= 5; k++)
            {
                Color c = new Color(1f, 1f, 1f, 0.2f);
                if (k <= level) c = k >= 3 && b == Branch.A ? new Color(0.35f, 0.6f, 1f) : k >= 3 && b == Branch.B ? new Color(1f, 0.6f, 0.2f) : new Color(1f, 0.9f, 0.5f);
                GuiKit.Rect(new Rect(r.x + (k - 1) * (d + gap), r.y, d, d), c);
            }
        }
    }
}
