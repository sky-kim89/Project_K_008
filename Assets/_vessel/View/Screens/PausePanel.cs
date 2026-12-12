namespace Vessel.View
{
    using System.Collections.Generic;
    using UnityEngine;
    using Vessel.Bridge;
    using Vessel.Core.Growth;
    using Vessel.Core.Sim;
    using Vessel.Core.Skills;

    /// <summary>
    /// 일시정지 (기획서 12.3 S11). 왼쪽 = 지금 빌드(코어 BuildSummary): 스킬마다 아이콘·Lv·**단계 점(A 파랑/B 주황)·갈래 이름**·
    /// 지금 단계 한 줄·다음 단계 한 줄·준 피해 막대, 필살기, 재능·패시브·영혼, 가능한 합성 힌트.
    /// 오른쪽 = 계속 / 설정 / 포기하고 환생(확인 창). Esc·패드 B·Start = 계속(확인 창이면 닫기). 포커스를 잃으면 자동으로 열림(VesselGame).
    /// </summary>
    public sealed class PausePanel
    {
        List<BuildLine> skills, others;
        List<string> hints;
        float maxDamage;

        /// <summary>열 때 한 번(목록을 만들어 둠 — 프레임마다 할당 안 하게).</summary>
        public void Open(RunState s)
        {
            skills = BuildSummary.Skills(s);
            others = BuildSummary.Others(s);
            hints = BuildSummary.FusionHints(s);
            maxDamage = 1f;
            for (int i = 0; i < skills.Count; i++) maxDamage = Mathf.Max(maxDamage, skills[i].Damage);
        }

        public void Draw(VesselGame g, RunState s)
        {
            if (skills == null) Open(s);
            float sc = GuiKit.Scale;
            GuiKit.Dim(0.7f);
            GuiKit.Shadowed(new Rect(0, 30 * sc, Screen.width, 50 * sc), "일시정지", GuiKit.Big);

            // ---- 왼쪽: 빌드 ----
            var left = new Rect(Screen.width * 0.5f - 880 * sc, 90 * sc, 1180 * sc, 960 * sc);
            GuiKit.Rect(left, GuiKit.Panel);
            float x = left.x + 20 * sc, y = left.y + 16 * sc, w = left.width - 40 * sc;
            GUI.Label(new Rect(x, y, w, 30 * sc), s.Job.Name + " · Lv." + s.Level + " · " + Clock(s.TimeSeconds) + " · 처치 " + s.Kills, GuiKit.Label);
            y += 40 * sc;
            for (int i = 0; i < skills.Count; i++)
            {
                BuildLine b = skills[i];
                var row = new Rect(x, y, w, 80 * sc);
                GuiKit.Rect(row, new Color(1f, 1f, 1f, 0.04f));
                IconBridge.Draw(new Rect(x + 6 * sc, y + 4 * sc, 56 * sc, 56 * sc), g.Icons != null ? g.Icons.Icon(b.IconKey) : null, Color.white);
                if (b.Fusion) GuiKit.Frame(new Rect(x + 6 * sc, y + 4 * sc, 56 * sc, 56 * sc), SkillFxView.FusionBand, 3f * sc);
                if (b.Kind == "skill") CardPanel.DrawDots(new Rect(x + 6 * sc, y + 66 * sc, 64 * sc, 8 * sc), b.Level, b.Branch);
                string head = "<b>" + b.Name + "</b>  " + (b.Kind == "ultimate" ? "필살기" : "Lv." + b.Level)
                            + (string.IsNullOrEmpty(b.BranchName) ? "" : "  <color=" + (b.Branch == Branch.B ? "#ff9a33" : "#5a9cff") + ">" + b.BranchName + "</color>")
                            + (b.Level >= b.MaxLevel && b.Kind == "skill" ? "  <color=#ffffff>완성</color>" : "");
                GUI.Label(new Rect(x + 84 * sc, y + 2 * sc, w * 0.62f, 30 * sc), head, GuiKit.Label);
                GUI.Label(new Rect(x + 84 * sc, y + 30 * sc, w * 0.62f, 26 * sc), "지금: " + b.Now, GuiKit.Small);
                if (!string.IsNullOrEmpty(b.Next)) GUI.Label(new Rect(x + 84 * sc, y + 54 * sc, w * 0.62f, 26 * sc), "<color=#bbbbbb>다음: " + b.Next + "</color>", GuiKit.Small);
                // 준 피해 막대
                var bar = new Rect(x + w * 0.72f, y + 34 * sc, w * 0.26f, 16 * sc);
                GuiKit.Bar(bar, b.Damage / maxDamage, new Color(0f, 0f, 0f, 0.5f), SkillFxView.ColorOf(SkillIndex(s, b)));
                GUI.Label(new Rect(bar.x, y + 4 * sc, bar.width, 26 * sc), "피해 " + BuildSummary.Damage(b.Damage), GuiKit.Small);
                y += 84 * sc;
            }
            y += 6 * sc;
            float colW = w * 0.5f - 10 * sc;
            float oy = y;
            for (int i = 0; i < others.Count; i++)
            {
                BuildLine b = others[i];
                float cx = x + (i % 2) * (colW + 20 * sc);
                float cy = oy + (i / 2) * 54 * sc;
                IconBridge.Draw(new Rect(cx, cy, 44 * sc, 44 * sc), g.Icons != null ? g.Icons.Icon(b.IconKey) : null, Color.white);
                GUI.Label(new Rect(cx + 52 * sc, cy - 2 * sc, colW - 52 * sc, 26 * sc), b.Name + (b.MaxLevel > 0 ? "  " + b.Level + "/" + b.MaxLevel : "  Lv." + b.Level), GuiKit.Small);
                GUI.Label(new Rect(cx + 52 * sc, cy + 22 * sc, colW - 52 * sc, 40 * sc), "<color=#bbbbbb>" + b.Now + "</color>", GuiKit.Tiny);
            }
            y = oy + ((others.Count + 1) / 2) * 54 * sc + 8 * sc;
            if (hints.Count > 0)
            {
                GUI.Label(new Rect(x, y, w, 26 * sc), "<color=#ff9a33>합성 힌트</color>", GuiKit.Small);
                y += 26 * sc;
                for (int i = 0; i < hints.Count && y < left.yMax - 26 * sc; i++)
                {
                    GUI.Label(new Rect(x + 12 * sc, y, w, 26 * sc), "◎ " + hints[i], GuiKit.Small);
                    y += 26 * sc;
                }
            }

            // ---- 오른쪽: 버튼 ----
            float bx = left.xMax + 30 * sc, bw = 500 * sc, bh = 72 * sc;
            float by = 260 * sc;
            if (g.Flow.ConfirmGiveUp)
            {
                var box = new Rect(bx, by, bw, 300 * sc);
                GuiKit.Rect(box, GuiKit.PanelLight);
                GUI.Label(new Rect(box.x + 20 * sc, box.y + 20 * sc, bw - 40 * sc, 100 * sc), "포기하고 환생할까?\n지금까지 얻은 혼불은 그대로 받음.", GuiKit.Label);
                if (g.Nav.Item(new Rect(box.x + 20 * sc, box.y + 130 * sc, bw - 40 * sc, bh), "포기하고 환생", true, true)) { g.Click(); g.GiveUpRun(); return; }
                if (g.Nav.Item(new Rect(box.x + 20 * sc, box.y + 130 * sc + bh + 14 * sc, bw - 40 * sc, bh), "취소")) { g.Click(true); g.Flow.ConfirmGiveUp = false; }
                return;
            }
            if (g.Nav.Item(new Rect(bx, by, bw, bh), "계속 (Esc)", true, true)) { g.Click(); g.Flow.TogglePause(); return; }
            if (g.Nav.Item(new Rect(bx, by + (bh + 16 * sc), bw, bh), "설정")) { g.Click(); g.OpenSettings(); return; }
            if (g.Nav.Item(new Rect(bx, by + 2 * (bh + 16 * sc), bw, bh), "포기하고 환생")) { g.Click(); g.Flow.RequestGiveUp(); g.Nav.Reset(1); }
        }

        static int SkillIndex(RunState s, BuildLine b)
        {
            for (int i = 0; i < s.Slots.Length; i++) if (!s.Slots[i].IsEmpty && s.Slots[i].Def.Name == b.Name) return s.Slots[i].Def.Index;
            return s.Ultimate.IsEmpty ? -1 : s.Ultimate.Def.Index;
        }

        static string Clock(float t)
        {
            int sec = (int)t;
            return (sec / 60).ToString("00") + ":" + (sec % 60).ToString("00");
        }
    }
}
