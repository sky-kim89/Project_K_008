namespace Vessel.View
{
    using System.Collections.Generic;
    using SoulMercenaries;
    using TMPro;
    using UnityEngine;
    using UnityEngine.UI;
    using Vessel.Core.Content;
    using Vessel.Core.Growth;
    using Vessel.Core.Sim;
    using Vessel.Core.Skills;

    /// <summary>
    /// S11 일시정지 (기획서 12.3) — M7b: 원작 판(PanelBg + 테두리) 두 개로(uGUI).
    /// 왼쪽 판 = 지금 빌드(코어 BuildSummary): 스킬마다 아이콘 칸·이름·Lv·**단계 점(A 파랑/B 주황)·갈래 이름**·지금 단계·다음 단계·준 피해 막대,
    /// 필살기, 재능·패시브·영혼(아이콘 + 단계), 가능한 합성 힌트. 오른쪽 판 = 계속 / 설정 / 포기하고 환생(확인 창).
    /// Esc·패드 B·Start = 계속(확인 창이면 닫기). 포커스를 잃으면 자동으로 열림(VesselGame). 열 때 한 번 짓고, 확인 창이 바뀔 때만 다시.
    /// </summary>
    public sealed class PausePanel
    {
        RectTransform layer, root;
        bool open, confirmShown;

        public void Attach(RectTransform panelLayer) { layer = panelLayer; }

        public bool IsOpen { get { return open; } }

        public void Open(VesselGame g, RunState s)
        {
            confirmShown = g.Flow.ConfirmGiveUp;
            Build(g, s);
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

        /// <summary>매 프레임(일시정지 중): 확인 창이 열리거나 닫히면 다시 지음.</summary>
        public void Update(VesselGame g, RunState s)
        {
            if (!open) { Open(g, s); return; }
            if (g.Flow.ConfirmGiveUp != confirmShown)
            {
                confirmShown = g.Flow.ConfirmGiveUp;
                g.Nav.Reset(confirmShown ? 0 : 2);
                Build(g, s);
            }
        }

        void Build(VesselGame g, RunState s)
        {
            if (layer == null) return;
            if (root == null)
            {
                root = VUi.Rect(layer, "Pause");
                VUi.Stretch(root);
            }
            SoulUi.Clear(root);
            root.gameObject.SetActive(true);
            open = true;
            g.Nav.Clear();

            VUi.Dim(root, 0.78f);
            var stage = VUi.Stage(root);
            VUi.Heading(stage, "일시정지", 960f, 52f);

            // ---- 왼쪽: 빌드 ----
            var left = VUi.Framed(stage, VUi.PanelBg, VUi.Border, 2f, "Build");
            VUi.Place(left, 60f, 100f, 1220f, 950f);
            float x = 24f, y = 18f, w = 1220f - 48f;
            var head = VUi.Line(left, s.Job.Name + "  ·  Lv." + s.Level + "  ·  " + VUi.Clock(s.TimeSeconds) + "  ·  처치 " + s.Kills, 26f, Color.white);
            head.fontStyle = FontStyles.Bold;
            VUi.Place(head.rectTransform, x, y, w, 34f);
            y += 46f;

            var skills = BuildSummary.Skills(s);
            float maxDamage = 1f;
            for (int i = 0; i < skills.Count; i++) maxDamage = Mathf.Max(maxDamage, skills[i].Damage);
            for (int i = 0; i < skills.Count && y < 640f; i++)
            {
                BuildLine b = skills[i];
                var row = VUi.Panel(left, VUi.Slot, true, "Skill");
                VUi.Place(row.rectTransform, x, y, w, 86f);
                VUi.Tile(row.transform, g.Icons != null ? g.Icons.Icon(b.IconKey) : null, 8f, 6f, 60f, b.Fusion ? SkillFxView.FusionBand : b.Kind == "ultimate" ? VUi.Gold : VUi.Border);
                if (b.Kind == "skill") VUi.Pips(row.transform, 8f, 70f, 9f, 3.75f, b.Level, b.MaxLevel, b.Branch);
                string title = "<b>" + b.Name + "</b>  " + VUi.Colored(b.Kind == "ultimate" ? "필살기" : "Lv." + b.Level, VUi.Gold)
                    + (string.IsNullOrEmpty(b.BranchName) ? "" : "  " + VUi.Colored(b.BranchName, b.Branch == Branch.B ? VUi.BranchB : VUi.BranchA))
                    + (b.Level >= b.MaxLevel && b.Kind == "skill" ? "  " + VUi.Colored("완성", Color.white) : "");
                var t = VUi.Line(row.transform, title, 23f, Color.white);
                VUi.Place(t.rectTransform, 82f, 4f, w * 0.62f, 30f);
                var now = VUi.Line(row.transform, "지금: " + b.Now, 19f, new Color(0.9f, 0.92f, 0.96f), TextAlignmentOptions.MidlineLeft, 12f);
                VUi.Place(now.rectTransform, 82f, 34f, w * 0.62f, 24f);
                if (!string.IsNullOrEmpty(b.Next))
                {
                    var next = VUi.Line(row.transform, "다음: " + b.Next, 18f, VUi.Sub, TextAlignmentOptions.MidlineLeft, 12f);
                    VUi.Place(next.rectTransform, 82f, 58f, w * 0.62f, 24f);
                }
                var dl = VUi.Line(row.transform, "피해 " + BuildSummary.Damage(b.Damage), 18f, VUi.Sub, TextAlignmentOptions.MidlineLeft);
                VUi.Place(dl.rectTransform, w * 0.7f, 10f, w * 0.28f, 24f);
                VUi.Bar(row.transform, w * 0.7f, 40f, w * 0.28f, 14f, SkillFxView.ColorOf(SkillIndex(s, b)), b.Damage / maxDamage);
                y += 92f;
            }

            // 재능 · 패시브 · 영혼 (두 줄로)
            var others = BuildSummary.Others(s);
            float colW = w * 0.5f - 10f, oy = y + 4f;
            for (int i = 0; i < others.Count; i++)
            {
                BuildLine b = others[i];
                float cx = x + (i % 2) * (colW + 20f), cy = oy + (i / 2) * 56f;
                if (cy > 950f - 120f) break;
                VUi.Tile(left, g.Icons != null ? g.Icons.Icon(b.IconKey) : null, cx, cy, 48f, b.Kind == "soul" ? VUi.Soul : VUi.Border);
                var n = VUi.Line(left, b.Name + "  " + VUi.Colored(b.MaxLevel > 0 ? b.Level + "/" + b.MaxLevel : "Lv." + b.Level, VUi.Gold), 19f, Color.white, TextAlignmentOptions.MidlineLeft, 12f);
                VUi.Place(n.rectTransform, cx + 56f, cy - 2f, colW - 56f, 26f);
                var d = VUi.Line(left, b.Now, 16f, VUi.Sub, TextAlignmentOptions.MidlineLeft, 11f);
                VUi.Place(d.rectTransform, cx + 56f, cy + 24f, colW - 56f, 22f);
            }
            y = oy + ((others.Count + 1) / 2) * 56f + 8f;
            var hints = BuildSummary.FusionHints(s);
            if (hints.Count > 0 && y < 950f - 40f)
            {
                var hh = VUi.Line(left, "합성 힌트", 19f, new Color(1f, 0.6f, 0.2f));
                VUi.Place(hh.rectTransform, x, y, 300f, 26f);
                y += 28f;
                for (int i = 0; i < hints.Count && y < 950f - 30f; i++)
                {
                    var hl = VUi.Line(left, hints[i], 18f, Color.white, TextAlignmentOptions.MidlineLeft, 12f);
                    VUi.Place(hl.rectTransform, x + 14f, y, w - 14f, 26f);
                    y += 26f;
                }
            }

            // ---- 오른쪽: 버튼 ----
            var right = VUi.Framed(stage, VUi.PanelBg, VUi.Border, 2f, "Menu");
            VUi.Place(right, 1310f, 240f, 550f, g.Flow.ConfirmGiveUp ? 400f : 330f);
            if (g.Flow.ConfirmGiveUp)
            {
                VUi.Paragraph(right, "포기하고 환생할까?\n지금까지 얻은 혼불은 그대로 받음.", 30f, 30f, 490f, 26f, Color.white);
                g.Nav.Button(right, "포기하고 환생", 30f, 150f, 490f, 80f, VUi.Bad, () => { g.Click(); g.GiveUpRun(); });
                g.Nav.Button(right, "취소", 30f, 250f, 490f, 80f, VUi.Quiet, () => { g.Click(true); g.Flow.ConfirmGiveUp = false; });
                return;
            }
            g.Nav.Button(right, "계속  (Esc)", 30f, 30f, 490f, 80f, VUi.Confirm, () => { g.Click(); g.Flow.TogglePause(); });
            g.Nav.Button(right, "설정", 30f, 126f, 490f, 80f, VUi.Quiet, () => { g.Click(); g.OpenSettings(); }, true, g.Icons != null ? g.Icons.Icon("ui:gear") : null);
            g.Nav.Button(right, "포기하고 환생", 30f, 222f, 490f, 80f, VUi.Quiet, () => { g.Click(); g.Flow.RequestGiveUp(); });
        }

        static int SkillIndex(RunState s, BuildLine b)
        {
            for (int i = 0; i < s.Slots.Length; i++) if (!s.Slots[i].IsEmpty && s.Slots[i].Def.Name == b.Name) return s.Slots[i].Def.Index;
            return s.Ultimate.IsEmpty ? -1 : s.Ultimate.Def.Index;
        }
    }
}
