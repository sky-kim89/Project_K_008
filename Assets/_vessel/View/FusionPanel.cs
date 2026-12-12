namespace Vessel.View
{
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Growth;
    using Vessel.Core.Sim;
    using Vessel.Core.Skills;

    /// <summary>
    /// 합성 선택 (기획서 12.3 S09, 임시 IMGUI): 합성 카드 1~3장(재료 2개 → 결과, 이름, 보이는 변화 한 줄) + 넘기기.
    /// 맞는 합성이 없으면 "넘기기(스킬 강화 1 + HP 30%)"만. 입력: 1~3·Enter/패드 A 합성, Backspace/패드 B 넘기기.
    /// </summary>
    public sealed class FusionPanel
    {
        const float InputDelay = 0.4f;
        float openedAt;
        int selected;

        public void Open() { openedAt = Time.unscaledTime; selected = 0; }

        bool Ready { get { return Time.unscaledTime - openedAt >= InputDelay; } }

        public bool HandleInput(RunSim sim)
        {
            RunState s = sim.State;
            if (s.Phase != RunPhase.ChoosingFusion || !Ready) return false;
            for (int k = 0; k < s.FusionOfferCount; k++)
                if (Input.GetKeyDown(KeyCode.Alpha1 + k) || Input.GetKeyDown(KeyCode.Keypad1 + k)) return Done(sim, sim.ChooseFusion(k));
            if (s.FusionOfferCount > 0 && (Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0))) return Done(sim, sim.ChooseFusion(selected));
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton1) || (s.FusionOfferCount == 0 && Input.GetKeyDown(KeyCode.Return)))
                return Done(sim, sim.SkipFusion());
            return false;
        }

        bool Done(RunSim sim, bool ok)
        {
            if (ok && sim.State.Phase == RunPhase.ChoosingFusion) Open();
            return ok;
        }

        public bool Draw(RunSim sim, IconBridge icons)
        {
            RunState s = sim.State;
            if (s.Phase != RunPhase.ChoosingFusion) return false;
            float sc = GuiKit.Scale;
            GuiKit.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.08f, 0.02f, 0.02f, 0.6f));
            GUI.Label(new Rect(0, 70 * sc, Screen.width, 50 * sc), s.FusionOfferCount > 0 ? "영혼로 불씨 — 합성할 것을 골라" : "영혼로 불씨 — 지금 맞는 합성이 없어", GuiKit.Big);
            int n = s.FusionOfferCount;
            float w = 480 * sc, h = 380 * sc, gap = 40 * sc;
            float total = Mathf.Max(1, n) * w + Mathf.Max(0, n - 1) * gap;
            float x0 = (Screen.width - total) * 0.5f, y0 = 160 * sc;
            bool picked = false;
            for (int i = 0; i < n && !picked; i++)
            {
                FusionOption o = s.FusionOffer[i];
                var r = new Rect(x0 + i * (w + gap), y0, w, h);
                GuiKit.Rect(r, i == selected ? new Color(0.26f, 0.16f, 0.12f, 0.97f) : new Color(0.15f, 0.1f, 0.1f, 0.95f));
                GuiKit.Rect(new Rect(r.x, r.y, r.width, 36 * sc), new Color(1f, 0.55f, 0.25f)); // 합성 색 띠(주황 — 빨강은 적 전용)
                GUI.Label(new Rect(r.x + 12 * sc, r.y + 2 * sc, r.width, 34 * sc), "[" + (i + 1) + "] " + KindName(o.Def.Kind), GuiKit.Label);
                float y = r.y + 50 * sc;
                SkillRuntime a = s.Slots[o.SlotA];
                IconBridge.Draw(new Rect(r.x + 16 * sc, y, 80 * sc, 80 * sc), icons != null && o.Result.FusedFrom != null ? icons.Icon(o.Result.FusedFrom.IconKey) : null, Color.white);
                GUI.Label(new Rect(r.x + 100 * sc, y + 20 * sc, 60 * sc, 40 * sc), "+", GuiKit.Big);
                GUI.Label(new Rect(r.x + 150 * sc, y + 10 * sc, r.width - 160 * sc, 60 * sc), o.Def.MaterialB, GuiKit.Small);
                y += 92 * sc;
                GUI.Label(new Rect(r.x + 16 * sc, y, r.width - 32 * sc, 40 * sc), "→ " + o.Def.Name + " (" + (a.Branch == Branch.B ? "B" : "A") + " 갈래 모양 유지)", GuiKit.Label);
                y += 44 * sc;
                GUI.Label(new Rect(r.x + 16 * sc, y, r.width - 32 * sc, 120 * sc), o.Def.Text, GuiKit.Small);
                if (GUI.Button(r, GUIContent.none, GUIStyle.none) && Ready) { selected = i; picked = Done(sim, sim.ChooseFusion(i)); }
            }
            if (!picked && GUI.Button(new Rect(Screen.width * 0.5f - 250 * sc, y0 + h + 30 * sc, 500 * sc, 60 * sc), "넘기기 (Backspace) · 스킬 강화 1 + HP 30%") && Ready)
                picked = Done(sim, sim.SkipFusion());
            return picked;
        }

        static string KindName(FusionKind k)
        {
            switch (k)
            {
                case FusionKind.Awaken: return "각성 (스킬 + 패시브)";
                case FusionKind.Merge: return "융합 (스킬 + 스킬, 칸 1개 반환)";
                default: return "변이 (스킬 + 영혼)";
            }
        }
    }
}
