namespace Vessel.View
{
    using System.Globalization;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Growth;
    using Vessel.Core.Sim;

    /// <summary>
    /// 영혼 흡수 선택 (기획서 12.3 S08, 임시 IMGUI — M5에서 원작 UI 도우미로).
    /// 영혼 이름·계통, 담으면 바뀌는 것 3줄(몸: 무게·키 / 스킬 변형 / 특징 스탯), 내 몸 "전 → 후" 크기.
    /// 입력: 1·Enter/패드 A 담는다 · 2·Backspace/패드 B 태운다 · 칸이 찼으면 1~3(또는 클릭)으로 교체할 칸.
    /// 로직은 코어(SoulRules)에만 — 여기는 그리기와 입력 전달만.
    /// </summary>
    public sealed class SoulChoicePanel
    {
        const float InputDelay = 0.4f;
        float openedAt;

        public void Open() { openedAt = Time.unscaledTime; }

        bool Ready { get { return Time.unscaledTime - openedAt >= InputDelay; } }

        public bool HandleInput(RunSim sim)
        {
            RunState s = sim.State;
            if (s.Phase != RunPhase.ChoosingSoul || !Ready) return false;
            bool replace = SoulRules.NeedsReplace(s);
            if (replace)
            {
                for (int k = 0; k < s.SoulCount && k < 5; k++)
                    if (Input.GetKeyDown(KeyCode.Alpha1 + k) || Input.GetKeyDown(KeyCode.Keypad1 + k)) return Done(sim, sim.ChooseSoul(SoulAction.Replace, k));
            }
            else if (Input.GetKeyDown(KeyCode.Alpha1) || Input.GetKeyDown(KeyCode.Return) || Input.GetKeyDown(KeyCode.JoystickButton0))
                return Done(sim, sim.ChooseSoul(SoulAction.Absorb));
            if (Input.GetKeyDown(KeyCode.Backspace) || Input.GetKeyDown(KeyCode.JoystickButton1) || (!replace && Input.GetKeyDown(KeyCode.Alpha2)))
                return Done(sim, sim.ChooseSoul(SoulAction.Burn));
            return false;
        }

        bool Done(RunSim sim, bool ok)
        {
            if (ok && sim.State.Phase == RunPhase.ChoosingSoul) Open(); // 다음 영혼
            return ok;
        }

        public bool Draw(RunSim sim, IconBridge icons)
        {
            RunState s = sim.State;
            if (s.Phase != RunPhase.ChoosingSoul) return false;
            SoulDef d = SoulRules.Current(s);
            if (d == null) return false;
            float sc = GuiKit.Scale;
            GuiKit.Rect(new Rect(0, 0, Screen.width, Screen.height), new Color(0.05f, 0f, 0.1f, 0.6f));
            var box = new Rect(Screen.width * 0.5f - 420 * sc, 140 * sc, 840 * sc, 620 * sc);
            GuiKit.Rect(box, new Color(0.14f, 0.11f, 0.2f, 0.97f));
            float x = box.x + 30 * sc, y = box.y + 24 * sc, w = box.width - 60 * sc;
            IconBridge.Draw(new Rect(x, y, 110 * sc, 110 * sc), icons != null ? icons.Icon(d.IconKey) : null, Color.white);
            GUI.Label(new Rect(x + 130 * sc, y, w, 44 * sc), d.Name, GuiKit.Big);
            int have = SoulRules.SlotOf(s, d);
            GUI.Label(new Rect(x + 130 * sc, y + 50 * sc, w, 30 * sc), "계통: " + d.Lineage + (have >= 0 ? "  ·  이미 담음 → 영혼 Lv." + s.Souls[have].Level + " → " + (s.Souls[have].Level + 1) : ""), GuiKit.Label);
            y += 130 * sc;
            GUI.Label(new Rect(x, y, w, 30 * sc), "담으면 바뀌는 것", GuiKit.Label); y += 36 * sc;
            GUI.Label(new Rect(x + 12 * sc, y, w, 30 * sc), "· 몸: 몸무게 " + Signed(d.WeightAdd) + ", 키 " + Signed(d.HeightAdd) + " (밀쳐 냄·몸 크기)", GuiKit.Label); y += 32 * sc;
            GUI.Label(new Rect(x + 12 * sc, y, w, 30 * sc), "· 변형: " + d.VariantText, GuiKit.Label); y += 32 * sc;
            GUI.Label(new Rect(x + 12 * sc, y, w, 30 * sc), "· 특징: " + d.FeatureText, GuiKit.Label); y += 44 * sc;

            // 내 몸 "전 → 후" (크기 막대 두 개)
            float before = s.BodyScale, after = Mathf.Clamp(before + d.HeightAdd, 0.7f, 1.8f);
            GUI.Label(new Rect(x, y, 200 * sc, 30 * sc), "내 몸", GuiKit.Small);
            GuiKit.Rect(new Rect(x + 90 * sc, y + 4 * sc, 160 * sc * before, 18 * sc), new Color(0.55f, 0.8f, 1f));
            GUI.Label(new Rect(x + 90 * sc + 160 * sc * before + 10 * sc, y, 40 * sc, 30 * sc), "→", GuiKit.Small);
            GuiKit.Rect(new Rect(x + 140 * sc + 160 * sc * before, y + 4 * sc, 160 * sc * after, 18 * sc), LookBridge.Tint(d.LookKey));
            y += 50 * sc;

            bool replace = SoulRules.NeedsReplace(s);
            bool picked = false;
            if (!replace)
            {
                if (GUI.Button(new Rect(x, y, w * 0.48f, 60 * sc), "[1] 담는다") && Ready) picked = Done(sim, sim.ChooseSoul(SoulAction.Absorb));
            }
            else
            {
                GUI.Label(new Rect(x, y - 4 * sc, w, 28 * sc), "영혼 칸이 찼어 — 바꿀 영혼을 골라", GuiKit.Small);
                y += 26 * sc;
                float bw = w / Mathf.Max(1, s.SoulCount) - 10 * sc;
                for (int k = 0; k < s.SoulCount; k++)
                {
                    OwnedSoul o = s.Souls[k];
                    if (GUI.Button(new Rect(x + k * (bw + 10 * sc), y, bw, 54 * sc), "[" + (k + 1) + "] " + o.Def.Name + " Lv." + o.Level) && Ready)
                        picked = Done(sim, sim.ChooseSoul(SoulAction.Replace, k));
                }
                y += 64 * sc;
            }
            if (!picked && GUI.Button(new Rect(replace ? x : x + w * 0.52f, y, w * 0.48f, 60 * sc), (replace ? "[Backspace]" : "[2]") + " 태운다 (경험치)") && Ready)
                picked = Done(sim, sim.ChooseSoul(SoulAction.Burn));
            return picked;
        }

        static string Signed(float v)
        {
            return (v >= 0f ? "+" : "") + v.ToString("0.##", CultureInfo.InvariantCulture);
        }
    }
}
